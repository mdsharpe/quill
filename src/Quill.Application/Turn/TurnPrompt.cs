namespace Quill.Application.Turn;

public static class TurnPrompt
{
    public const string SystemPrompt =
        "You are the narrator of a text adventure game. " +
        "Respond to the player's input with vivid, concise narration. " +
        "Do not decide game outcomes — describe only what the player perceives.";

    public static string BuildUserMessage(string input) =>
        $"The player says: \"{input}\"";
}
