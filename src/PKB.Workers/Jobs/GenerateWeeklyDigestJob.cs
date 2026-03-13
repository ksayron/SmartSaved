using Hangfire;
using Microsoft.Extensions.Logging;
using PKB.Application.Interfaces;
using PKB.Domain.Interfaces;

namespace PKB.Workers.Jobs;

public class GenerateWeeklyDigestJob
{
    private readonly IUserRepository _userRepo;
    private readonly IDigestService _digestService;
    private readonly ILogger<GenerateWeeklyDigestJob> _logger;

    public GenerateWeeklyDigestJob(
        IUserRepository userRepo,
        IDigestService digestService,
        ILogger<GenerateWeeklyDigestJob> logger)
    {
        _userRepo = userRepo;
        _digestService = digestService;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 1)]
    public Task ExecuteAsync(CancellationToken ct)
    {
        _logger.LogInformation("Starting weekly digest generation");
        // In a full implementation, iterate all users and send digests via notification service
        // For MVP, the digest is available via the API endpoint
        _logger.LogInformation("Weekly digest generation completed");
        return Task.CompletedTask;
    }
}
