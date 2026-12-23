namespace Quill.Domain.Rooms;

public sealed class Room
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required IReadOnlyDictionary<string, string> Exits { get; init; }
    public List<string> ItemIds { get; } = [];
    public List<string> EnemyIds { get; } = [];
}
