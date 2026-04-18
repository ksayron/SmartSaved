# PKM Telegram Bot — Architecture & API Reference

## Overview

Personal Knowledge Management system built as a Telegram bot backed by a REST API. Users save links, notes, and PDFs via Telegram; the system extracts metadata, auto-generates tags, indexes for search, and provides a reading queue.

The system consists of three runtime processes and three infrastructure services, all orchestrated via Docker Compose.

## Runtime Processes

### PKB.Bot (Console App)

Telegram bot using long-polling (`Telegram.Bot` v22.2.0). No project references to other assemblies — communicates with the API exclusively via HTTP using `PkbApiClient`.

- Loads config from `.env.dev` via DotNetEnv
- Registers `ITelegramBotClient` as singleton
- `PkbApiClient` configured with `HttpClient` (base URL defaults to `http://localhost:5000`, 30s timeout)
- `UpdateHandler` registered as singleton — dispatches all Telegram updates
- `BotHostedService` runs the polling loop as a `BackgroundService`

Every HTTP request includes the `X-User-TelegramId` header for user identification.

### PKB.Api (ASP.NET Core Web API)

REST API running on port 5170 (dev) / 5000 (Docker). Hosts the Hangfire dashboard at `/hangfire`.

**Startup sequence:**
1. Register Application + Infrastructure DI
2. Register Hangfire job implementations (scoped)
3. Apply EF Core migrations (`db.Database.MigrateAsync()`)
4. Configure Meilisearch index

**Middleware pipeline (in order):**
1. Swagger (dev only)
2. `ExceptionHandlingMiddleware` — catches exceptions and returns RFC 7807 Problem JSON:
   - `ArgumentException` → 400
   - `KeyNotFoundException` → 404
   - Everything else → 500
3. `UserResolutionMiddleware` — reads `X-User-TelegramId` header, auto-creates user if new, stores `UserId` in `HttpContext.Items`
4. Hangfire Dashboard
5. Controller routing

### PKB.Workers (Worker Service)

Hangfire job runner. Shares the same PostgreSQL-backed Hangfire storage as the API, so jobs enqueued by the API are picked up here.

**Background jobs:**

| Job | Trigger | Description | Retries |
|---|---|---|---|
| `ExtractArticleTextJob` | On link creation | Fetches URL, parses HTML (AngleSharp), extracts title + text + reading time | 3 (60s, 300s, 900s) |
| `GenerateTagsJob` | Chained after extraction; or on note creation | Keyword-frequency tag extraction | 2 |
| `IndexItemForSearchJob` | On any item creation; after tagging | Indexes document in Meilisearch | 3 (30s, 60s, 120s) |
| `GenerateWeeklyDigestJob` | Cron: Monday 9:00 AM | Aggregates weekly stats (currently logs only) | 1 |

## Infrastructure Services (Docker)

| Service | Version | Port | Purpose |
|---|---|---|---|
| PostgreSQL | 16-alpine | 5432 | Primary database + Hangfire job storage |
| Redis | 7-alpine | 6379 | Caching & session store |
| Meilisearch | v1.11 | 7700 | Full-text search (index: `knowledge_items`) |

## Project Structure & Dependencies

```
PKB.Domain           — Entities, enums, repository interfaces. No dependencies.
PKB.Application      — Services, DTOs, job interfaces. Depends on: Domain.
PKB.Infrastructure   — EF Core, Redis, Meilisearch, AngleSharp, repositories. Depends on: Domain, Application.
PKB.Api              — Controllers, middleware. Depends on: Application, Infrastructure, Workers.
PKB.Workers          — Hangfire job implementations. Depends on: Application, Infrastructure.
PKB.Bot              — Telegram bot. No project references (HTTP only to API).
```

## Database Schema

**Tables:** `Users`, `KnowledgeItems`, `Tags`, `ItemTags`

**KnowledgeItems columns:**
- `Id` (PK, Guid), `UserId` (FK), `ItemNumber` (per-user sequential int), `TelegramChatId` (nullable)
- `Type` (Link/Note/Pdf), `Title`, `Content`, `ExtractedText`, `SourceUrl`
- `ReadingTimeMinutes`, `Status` (Unread/Reading/Completed), `CreatedAt`

**Indexes:**
- `(UserId, ItemNumber)` — unique
- `(UserId, Status)` — queue queries
- `(CreatedAt)` — sorting

## Bot Commands

| Command | Usage | Description |
|---|---|---|
| `/start` | `/start` | Welcome message with command list |
| `/help` | `/help` | Show available commands |
| `/queue` | `/queue` | List unread items (up to 10). Shows `#N Title (~Xmin)` |
| `/search` | `/search <query>` | Full-text search via Meilisearch. Shows up to 10 results |
| `/mark_read` | `/mark_read #3` | Mark item as Completed |
| `/mark_reading` | `/mark_reading #3` | Mark item as Reading |
| `/tag` | `/tag #3 backend` | Add a tag to an item |
| `/digest` | `/digest` | Weekly summary: item counts, top tags, unread backlog |

**Implicit message handling (no command prefix):**

| Input | Behavior |
|---|---|
| URL in text | Saves as Link. Sends `Saved link #N — processing metadata...`, then a follow-up ~8s later with extracted title, reading time, and auto-tags |
| Plain text | Saves as Note. Sends `Saved note #N: <title>` (title = first 80 chars) |
| PDF file | Saves as Pdf. Sends `Saved PDF #N: <filename>` |

Items are referenced by `#N` (per-user sequential number) in all commands and display.

## API Endpoints

All endpoints require the `X-User-TelegramId` header. The `UserResolutionMiddleware` resolves this to an internal `UserId` (auto-creates user on first request).

### Items

| Method | Route | Request | Response | Description |
|---|---|---|---|---|
| `POST` | `/api/items` | `CreateItemRequest` body | `201 Created` + `ItemResponse` | Create a new item. Enqueues background jobs for metadata extraction, tagging, and search indexing |
| `GET` | `/api/items` | Query: `status?`, `page?` (default 1), `pageSize?` (default 20) | `200 OK` + `ItemResponse[]` | List items, optionally filtered by status |
| `GET` | `/api/items/number/{number}` | Route: `number` (int) | `200 OK` or `404` | Get item by per-user sequential number |
| `GET` | `/api/items/{id}` | Route: `id` (Guid) | `200 OK` or `404` | Get item by internal ID |
| `PATCH` | `/api/items/{id}/status` | `UpdateStatusRequest` body (`Status` field) | `200 OK` or `404` | Update reading status |
| `POST` | `/api/items/{id}/tags` | `AddTagRequest` body (`TagName` field) | `200 OK` or `404` | Add tag to item. Re-indexes for search |

### Search

| Method | Route | Request | Response | Description |
|---|---|---|---|---|
| `GET` | `/api/search` | Query: `q` (required) | `200 OK` + `SearchResultResponse[]` or `400` if empty | Full-text search. Filtered by user. Searchable fields: title, tags, extractedText, content |

### Analytics

| Method | Route | Request | Response | Description |
|---|---|---|---|---|
| `GET` | `/api/analytics/digest` | — | `200 OK` + `DigestResponse` | Weekly digest: item counts by type, top tags, unread count, estimated reading backlog |

### Hangfire

| Route | Description |
|---|---|
| `/hangfire` | Hangfire Dashboard (job monitoring UI) |

## DTOs

**CreateItemRequest:**
```
Type: KnowledgeItemType (Link/Note/Pdf)
SourceUrl: string? (required for Link)
Content: string? (required for Note)
Title: string? (optional override)
TelegramChatId: long? (for follow-up notifications)
```

**ItemResponse:**
```
Id: Guid
ItemNumber: int
Type: KnowledgeItemType
Title: string
Content: string?
SourceUrl: string?
ReadingTimeMinutes: int?
Status: ReadingStatus (Unread/Reading/Completed)
CreatedAt: DateTime
Tags: string[]
```

**DigestResponse:**
```
TotalItems: int
ArticleCount, NoteCount, PdfCount: int
UnreadCount: int
EstimatedReadingTimeMinutes: int
TopTags: [{Name: string, Count: int}]
```

## Configuration

**PKB.Bot (.env.dev):**
- `Telegram__BotToken` — required
- `PkbApi__BaseUrl` — defaults to `http://localhost:5000`

**PKB.Api (appsettings / environment):**
- `ConnectionStrings__DefaultConnection` — PostgreSQL
- `ConnectionStrings__Redis` — Redis (defaults to `localhost:6379`)
- `Meilisearch__Url` — defaults to `http://localhost:7700`
- `Meilisearch__ApiKey` — Meilisearch master key
