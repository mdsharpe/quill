using Quill.Domain.Players;

namespace Quill.Infrastructure.Persistence;

public sealed class InMemoryPlayerRepository : IPlayerRepository
{
    private readonly Player _player = new()
    {
        Id = "player-1",
        CurrentRoomId = "room-forest-clearing",
        Hp = 10,
        MaxHp = 10
    };

    public Task<Player> GetCurrentPlayerAsync(CancellationToken ct = default) =>
        Task.FromResult(_player);

    public Task SaveAsync(Player player, CancellationToken ct = default) =>
        Task.CompletedTask;
}
