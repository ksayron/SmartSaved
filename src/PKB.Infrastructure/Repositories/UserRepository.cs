using Microsoft.EntityFrameworkCore;
using PKB.Domain.Entities;
using PKB.Domain.Interfaces;
using PKB.Infrastructure.Data;

namespace PKB.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly PkbDbContext _db;

    public UserRepository(PkbDbContext db) => _db = db;

    public async Task<User?> GetByTelegramIdAsync(long telegramId, CancellationToken ct = default)
        => await _db.Users.FirstOrDefaultAsync(u => u.TelegramId == telegramId, ct);

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _db.Users.FindAsync(new object[] { id }, ct);

    public async Task AddAsync(User user, CancellationToken ct = default)
        => await _db.Users.AddAsync(user, ct);
}
