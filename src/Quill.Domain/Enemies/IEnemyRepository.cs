namespace Quill.Domain.Enemies;

public interface IEnemyRepository
{
    Task<Enemy?> GetByIdAsync(string id, CancellationToken ct = default);
    Task SaveAsync(Enemy enemy, CancellationToken ct = default);
}
