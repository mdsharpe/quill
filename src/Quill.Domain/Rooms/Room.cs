namespace Quill.Domain.Rooms;

public sealed record Room(
    string Id,
    string Name,
    string Description,
    IReadOnlyDictionary<string, string> Exits);
