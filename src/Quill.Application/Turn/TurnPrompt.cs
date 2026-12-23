using Quill.Domain.Rooms;

namespace Quill.Application.Turn;

public static class TurnPrompt
{
    public const string SystemPrompt =
        "You are the narrator of a text adventure game. " +
        "Respond to the player's input with vivid, concise narration. " +
        "Do not decide game outcomes — describe only what the player perceives. " +
        "The player's current location is described below. " +
        "When the player looks around, describe the room using the provided description.";

    public static string BuildUserMessage(string input, Room currentRoom) =>
        $"Current location: {currentRoom.Name}\n" +
        $"Room description: {currentRoom.Description}\n\n" +
        $"The player says: \"{input}\"";
}
