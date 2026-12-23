namespace Quill.Domain.Players;

public sealed class Player
{
    public required string Id { get; init; }
    public required string CurrentRoomId { get; set; }
    public int Hp { get; set; } = 10;
    public int MaxHp { get; init; } = 10;
    public List<string> Inventory { get; } = [];
    public bool IsDead => Hp <= 0;
}
