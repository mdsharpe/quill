using Quill.Domain.Players;
using Quill.Domain.Rooms;

namespace Quill.Application.Turn;

public sealed class GameToolExecutor(
    IRoomRepository roomRepository,
    IPlayerRepository playerRepository)
{
    public async Task<string> LookAsync(CancellationToken ct = default)
    {
        var player = await playerRepository.GetCurrentPlayerAsync(ct);
        var room = await roomRepository.GetByIdAsync(player.CurrentRoomId, ct);
        if (room is null)
            return "You are nowhere. Something has gone wrong.";

        var exits = room.Exits.Count > 0
            ? string.Join(", ", room.Exits.Keys)
            : "none";

        return $"{room.Name}\n{room.Description}\nExits: {exits}";
    }

    public async Task<string> MoveToAsync(string direction, CancellationToken ct = default)
    {
        var player = await playerRepository.GetCurrentPlayerAsync(ct);
        var currentRoom = await roomRepository.GetByIdAsync(player.CurrentRoomId, ct);

        if (currentRoom is null)
            return "You are nowhere. You cannot move.";

        var dir = direction.Trim().ToLowerInvariant();

        if (!currentRoom.Exits.TryGetValue(dir, out var targetRoomId))
        {
            var available = currentRoom.Exits.Count > 0
                ? string.Join(", ", currentRoom.Exits.Keys)
                : "none";
            return $"You cannot go {dir} from here. Available exits: {available}.";
        }

        var targetRoom = await roomRepository.GetByIdAsync(targetRoomId, ct);
        if (targetRoom is null)
            return $"The path {dir} leads nowhere. (Unmapped exit.)";

        player.CurrentRoomId = targetRoomId;
        await playerRepository.SaveAsync(player, ct);

        return $"You move {dir} to {targetRoom.Name}.\n{targetRoom.Description}";
    }
}
