using Quill.Domain.Enemies;

namespace Quill.Infrastructure.Persistence;

public sealed class InMemoryEnemyRepository : IEnemyRepository
{
    private readonly Dictionary<string, Enemy> _enemies = new()
    {
        ["enemy-giant-rat"] = new Enemy
        {
            Id = "enemy-giant-rat",
            Name = "giant rat",
            Description = "A rat the size of a small dog, with yellow teeth and a mean squeak.",
            Hp = 6,
            MaxHp = 6,
            DamagePerAttack = 2
        },
        ["enemy-cave-spider"] = new Enemy
        {
            Id = "enemy-cave-spider",
            Name = "cave spider",
            Description = "A pale, eyeless spider the size of a dinner plate. It clicks mandibles together.",
            Hp = 9,
            MaxHp = 9,
            DamagePerAttack = 3
        }
    };

    public Task<Enemy?> GetByIdAsync(string id, CancellationToken ct = default) =>
        Task.FromResult(_enemies.GetValueOrDefault(id));

    public Task SaveAsync(Enemy enemy, CancellationToken ct = default)
    {
        _enemies[enemy.Id] = enemy;
        return Task.CompletedTask;
    }
}
