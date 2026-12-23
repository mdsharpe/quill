using Quill.Domain.Players;
using Quill.Domain.Rooms;

namespace Quill.Application.Turn;

public static class TurnPrompt
{
    public static string BuildSystemPrompt(Room currentRoom, Player player)
    {
        var exits = currentRoom.Exits.Count > 0
            ? string.Join(", ", currentRoom.Exits.Keys)
            : "none";

        return $"""
            You are the narrator of a text adventure game.
            Respond to the player's input with vivid, concise narration.

            RULES:
            - You DO NOT decide game outcomes. The backend handles all game logic.
            - To describe the surroundings, call the 'look' tool.
            - To move the player, call the 'move_to' tool with a direction.
            - If a move reveals an unmapped exit, call 'generate_room' to create the new area.
            - Available exits: {exits}
            - After a tool returns a result, narrate it naturally to the player.
            - Never invent exits, items, or characters that the tools don't report.

            CURRENT STATE:
            Location: {currentRoom.Name}
            HP: {player.Hp}/{player.MaxHp}
            """;
    }

    public static string BuildUserMessage(string input) =>
        $"The player says: \"{input}\"";
}
