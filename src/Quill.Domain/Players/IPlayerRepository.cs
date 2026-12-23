namespace Quill.Domain.Players;

public interface IPlayerRepository
{
    Task<Player> GetCurrentPlayerAsync(CancellationToken ct = default);
    Task SaveAsync(Player player, CancellationToken ct = default);
}
