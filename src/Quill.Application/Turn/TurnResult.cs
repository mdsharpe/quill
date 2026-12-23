namespace Quill.Application.Turn;

public sealed record GameState(
    string Location,
    int Hp,
    int MaxHp,
    IReadOnlyList<string> Inventory);

public sealed record TurnResult(string Narration, GameState State);
