using Microsoft.Extensions.DependencyInjection;
using PKB.Application.Interfaces;
using PKB.Application.Services;

namespace PKB.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IKnowledgeItemService, KnowledgeItemService>();
        services.AddScoped<IDigestService, DigestService>();
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
        return services;
    }
}
