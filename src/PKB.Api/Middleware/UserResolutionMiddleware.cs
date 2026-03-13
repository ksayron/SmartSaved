using PKB.Domain.Entities;
using PKB.Domain.Interfaces;

namespace PKB.Api.Middleware;

public class UserResolutionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<UserResolutionMiddleware> _logger;

    public UserResolutionMiddleware(RequestDelegate next, ILogger<UserResolutionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IUserRepository userRepo, IUnitOfWork unitOfWork)
    {
        if (context.Request.Headers.TryGetValue("X-User-TelegramId", out var telegramIdHeader)
            && long.TryParse(telegramIdHeader.FirstOrDefault(), out var telegramId))
        {
            var user = await userRepo.GetByTelegramIdAsync(telegramId);
            if (user is null)
            {
                user = new User(telegramId);
                await userRepo.AddAsync(user);
                await unitOfWork.SaveChangesAsync();
                _logger.LogInformation("Created new user for TelegramId {TelegramId}", telegramId);
            }

            context.Items["UserId"] = user.Id;
            context.Items["User"] = user;
        }

        await _next(context);
    }
}
