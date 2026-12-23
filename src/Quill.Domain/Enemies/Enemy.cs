namespace Quill.Domain.Enemies;

public sealed class Enemy
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public int Hp { get; set; }
    public required int MaxHp { get; init; }
    public required int DamagePerAttack { get; init; }
    public bool IsDefeated => Hp <= 0;
}
