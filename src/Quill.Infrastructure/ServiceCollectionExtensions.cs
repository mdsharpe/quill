using Microsoft.Extensions.DependencyInjection;
using Quill.Application.Turn;
using Quill.Domain.Players;
using Quill.Domain.Rooms;
using Quill.Infrastructure.Persistence;

namespace Quill.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddQuillApplication(this IServiceCollection services)
    {
        services.AddSingleton<IRoomRepository, InMemoryRoomRepository>();
        services.AddSingleton<IPlayerRepository, InMemoryPlayerRepository>();
        services.AddSingleton<ProcessTurnHandler>();
        return services;
    }
}
