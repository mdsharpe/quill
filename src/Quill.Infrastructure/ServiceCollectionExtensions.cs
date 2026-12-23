using Microsoft.Extensions.DependencyInjection;
using Quill.Application.Turn;

namespace Quill.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddQuillApplication(this IServiceCollection services)
    {
        services.AddSingleton<ProcessTurnHandler>();
        return services;
    }
}
