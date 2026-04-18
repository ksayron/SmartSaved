# PKM Telegram Bot — Architecture Overview

## System Overview

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                            TELEGRAM USER                                    │
│                         (sends links, notes, PDFs, commands)                │
└──────────────────────────────────┬──────────────────────────────────────────┘
                                   │ Telegram Bot API (long-polling)
                                   ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│  PKB.Bot  (Console App)                                                     │
│  ┌──────────────────┐  ┌────────────────────┐  ┌────────────────────────┐  │
│  │ BotHostedService │─▶│   UpdateHandler    │─▶│    PkbApiClient       │  │
│  │ (polling loop)   │  │ /start /queue /tag │  │ (HttpClient wrapper)  │  │
│  │                  │  │ /search /mark_read │  │ X-User-TelegramId hdr │  │
│  └──────────────────┘  └────────────────────┘  └───────────┬────────────┘  │
│  No project references — communicates via HTTP only         │               │
└─────────────────────────────────────────────────────────────┼───────────────┘
                                                              │ HTTP
                                                              ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│  PKB.Api  (ASP.NET Core Web API)                              :5170 (dev)  │
│  ┌──────────────────────────┐  ┌─────────────────────────────────────────┐ │
│  │ ExceptionHandlingMiddleware│  │ UserResolutionMiddleware              │ │
│  │ (400/404/500 responses)  │─▶│ (auto-creates User from TelegramId)   │ │
│  └──────────────────────────┘  └──────────────┬──────────────────────────┘ │
│                                                ▼                            │
│  ┌─────────────────────┐    ┌──────────────────────────────────────┐       │
│  │  ItemsController    │    │  KnowledgeItemService                │       │
│  │  DigestController   │───▶│  DigestService                      │       │
│  │                     │    │  (enqueues Hangfire jobs on create)  │       │
│  └─────────────────────┘    └──────────────────────────────────────┘       │
│  Hangfire Dashboard: /hangfire                                             │
└────────┬───────────────────────────────┬──────────────────┬────────────────┘
         │                               │                  │
         ▼                               ▼                  ▼
┌─────────────────┐            ┌──────────────────┐  ┌──────────────┐
│  PostgreSQL 16  │            │   Redis 7        │  │ Meilisearch  │
│  :5432          │            │   :6379          │  │ v1.11 :7700  │
│                 │            │                  │  │              │
│ Tables:         │            │ Caching &        │  │ Index:       │
│ • Users         │            │ session store    │  │ knowledge_   │
│ • KnowledgeItems│            │                  │  │ items        │
│ • Tags          │            └──────────────────┘  │              │
│ • ItemTags      │                                  │ Searchable:  │
│ • Hangfire.*    │◀─────────────────────┐           │ title, tags, │
└────────┬────────┘                      │           │ extractedText│
         │ poll jobs                     │           └───────┬──────┘
         ▼                               │                   ▲
┌─────────────────────────────────────────┴───────────────────┤──────────────┐
│  PKB.Workers  (Worker Service + Hangfire Server)            │              │
│  ┌──────────────────────────┐  ┌────────────────────────────┘─────┐       │
│  │ ExtractArticleTextJob    │  │ IndexItemForSearchJob            │       │
│  │ (AngleSharp HTML parser) │  │ (indexes in Meilisearch)         │       │
│  │ retries: 3x              │  │ retries: 3x                     │       │
│  └──────────────────────────┘  └──────────────────────────────────┘       │
│  ┌──────────────────────────┐  ┌──────────────────────────────────┐       │
│  │ GenerateTagsJob          │  │ GenerateWeeklyDigestJob          │       │
│  │ (keyword extraction)     │  │ (cron: Monday 9:00 AM)           │       │
│  │ retries: 2x              │  │ retries: 1x                     │       │
│  └──────────────────────────┘  └──────────────────────────────────┘       │
└───────────────────────────────────────────────────────────────────────────┘
```

## Project Dependencies (Clean Architecture)

```
                    ┌───────────┐
                    │ PKB.Bot   │ ◄── Isolated, HTTP-only communication
                    └─────┬─────┘
                          │ HTTP
                          ▼
     ┌──────────┐   ┌───────────┐   ┌─────────────┐
     │PKB.Workers│   │  PKB.Api  │   │             │
     └────┬──┬──┘   └──┬────┬───┘   │             │
          │  │         │    │       │             │
          │  │         │    └───────┤             │
          │  ▼         ▼            ▼             │
          │  ┌─────────────────────────────┐      │
          │  │     PKB.Infrastructure      │      │
          │  │ (EF Core, Redis, Meilisearch│      │
          │  │  AngleSharp, Repositories)  │      │
          │  └──────────┬──────────────────┘      │
          │             │                         │
          ▼             ▼                         │
     ┌─────────────────────────────┐              │
     │      PKB.Application        │              │
     │ (Services, DTOs, Job IFaces)│◄─────────────┘
     └──────────────┬──────────────┘
                    │
                    ▼
     ┌─────────────────────────────┐
     │        PKB.Domain           │
     │ (Entities, Enums, IFaces)   │
     └─────────────────────────────┘
```

## Request Flow: User Sends a Link

```
Telegram User          PKB.Bot              PKB.Api            PostgreSQL        Hangfire Worker      Meilisearch
     │                    │                    │                    │                    │                 │
     │── send URL ───────▶│                    │                    │                    │                 │
     │                    │── POST /api/items─▶│                    │                    │                 │
     │                    │                    │── find/create user▶│                    │                 │
     │                    │                    │── get max ItemNum─▶│                    │                 │
     │                    │                    │── INSERT item ────▶│                    │                 │
     │                    │                    │── enqueue jobs ───▶│                    │                 │
     │                    │◀── {id, #N, title}─│                    │                    │                 │
     │◀─ "Saved #N ─      │                    │                    │                    │                 │
     │   processing..." ──│                    │                    │                    │                 │
     │                    │                    │                    │                    │                 │
     │                    │              (background, ~5-8 seconds) │                    │                 │
     │                    │                    │                    │◀── poll job ───────│                 │
     │                    │                    │                    │                    │── fetch HTML    │
     │                    │                    │                    │◀── update title ───│                 │
     │                    │                    │                    │◀── update tags ────│                 │
     │                    │                    │                    │                    │── index ───────▶│
     │                    │                    │                    │                    │                 │
     │                    │── GET /api/items/{id}─▶│                │                    │                 │
     │                    │◀── updated item ──────│                │                    │                 │
     │◀─ "Processed #N:  │                    │                    │                    │                 │
     │   Title ~5min     │                    │                    │                    │                 │
     │   #tag1 #tag2" ──│                    │                    │                    │                 │
     │                    │                    │                    │                    │                 │
```

## Bot Commands & API Endpoints

| Command | API Endpoint | Description |
|---|---|---|
| `/start` | — | Welcome message |
| `/help` | — | List available commands |
| `/queue` | `GET /api/items?status=Unread` | Show unread reading queue |
| `/search <query>` | `GET /api/search?q=...` | Full-text search via Meilisearch |
| `/mark_read #N` | `GET /api/items/number/{n}` → `PATCH /api/items/{id}/status` | Mark item as read |
| `/mark_reading #N` | `GET /api/items/number/{n}` → `PATCH /api/items/{id}/status` | Mark item as currently reading |
| `/tag #N <name>` | `GET /api/items/number/{n}` → `POST /api/items/{id}/tags` | Add tag to item |
| `/digest` | `GET /api/digest` | Weekly reading summary |
| *Send URL* | `POST /api/items` (type: Link) | Save link + background processing |
| *Send text* | `POST /api/items` (type: Note) | Save text note |
| *Send PDF* | `POST /api/items` (type: Pdf) | Save PDF document |

## Background Jobs (Hangfire)

| Job | Trigger | What it does | Retries |
|---|---|---|---|
| `ExtractArticleTextJob` | On link creation | Fetches URL, parses HTML with AngleSharp, extracts title + text + reading time | 3x (60s, 300s, 900s) |
| `GenerateTagsJob` | After text extraction (chained), or on note creation | Keyword-frequency tag generation | 2x |
| `IndexItemForSearchJob` | On any item creation, after tagging | Indexes document in Meilisearch | 3x (30s, 60s, 120s) |
| `GenerateWeeklyDigestJob` | Cron: Monday 9:00 AM | Aggregates weekly reading stats | 1x |

## Infrastructure Services

| Service | Version | Port | Purpose |
|---|---|---|---|
| PostgreSQL | 16-alpine | 5432 | Primary database + Hangfire storage |
| Redis | 7-alpine | 6379 | Caching & session store |
| Meilisearch | v1.11 | 7700 | Full-text search with filtering |

## Database Schema

```
┌──────────────┐       ┌──────────────────────────┐       ┌──────────┐
│    Users     │       │    KnowledgeItems        │       │   Tags   │
├──────────────┤       ├──────────────────────────┤       ├──────────┤
│ Id (PK)      │◀──┐   │ Id (PK, Guid)            │   ┌──▶│ Id (PK)  │
│ TelegramId   │   │   │ UserId (FK) ─────────────┼───┘   │ Name     │
│ CreatedAt    │   │   │ ItemNumber (per-user seq) │       └────┬─────┘
└──────────────┘   │   │ TelegramChatId            │            │
                   │   │ Type (Link/Note/Pdf)      │       ┌────┴─────┐
                   │   │ Title                     │       │ ItemTags │
                   └───│ Content                   │       ├──────────┤
                       │ ExtractedText             │◀──────│ ItemId   │
                       │ SourceUrl                 │       │ TagId    │
                       │ ReadingTimeMinutes        │       └──────────┘
                       │ Status (Unread/Reading/Read)│
                       │ CreatedAt                 │
                       └──────────────────────────┘

Indexes:
  • (UserId, ItemNumber) — UNIQUE
  • (UserId, Status)
  • (CreatedAt)
```

## Technology Stack

| Layer | Technology |
|---|---|
| Bot | Telegram.Bot v22.2.0, DotNetEnv |
| API | ASP.NET Core 8, Swagger/OpenAPI |
| Application | Hangfire (job orchestration) |
| Infrastructure | EF Core + Npgsql, StackExchange.Redis, Meilisearch SDK, AngleSharp |
| Database | PostgreSQL 16 |
| Search | Meilisearch v1.11 |
| Cache | Redis 7 |
| Containers | Docker Compose |
