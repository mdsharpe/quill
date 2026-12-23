using Quill.Domain.Items;
using Quill.Domain.Players;
using Quill.Domain.Rooms;

namespace Quill.Application.Turn;

public sealed class GameToolExecutor(
    IRoomRepository roomRepository,
    IPlayerRepository playerRepository,
    IItemRepository itemRepository)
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

        var items = new List<string>();
        foreach (var itemId in room.ItemIds)
        {
            var item = await itemRepository.GetByIdAsync(itemId, ct);
            if (item is not null)
                items.Add(item.Name);
        }
        var itemsText = items.Count > 0
            ? string.Join(", ", items)
            : "none";

        return $"{room.Name}\n{room.Description}\nExits: {exits}\nItems: {itemsText}";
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

    public async Task<string> TakeItemAsync(string itemName, CancellationToken ct = default)
    {
        var player = await playerRepository.GetCurrentPlayerAsync(ct);
        var room = await roomRepository.GetByIdAsync(player.CurrentRoomId, ct);

        if (room is null)
            return "You are nowhere. There is nothing to take.";

        var item = await FindItemInRoomAsync(room, itemName, ct);
        if (item is null)
            return $"There is no '{itemName}' here to take.";

        room.ItemIds.Remove(item.Id);
        player.Inventory.Add(item.Id);
        await playerRepository.SaveAsync(player, ct);

        return $"You take the {item.Name}.";
    }

    public async Task<string> DropItemAsync(string itemName, CancellationToken ct = default)
    {
        var player = await playerRepository.GetCurrentPlayerAsync(ct);
        var room = await roomRepository.GetByIdAsync(player.CurrentRoomId, ct);

        if (room is null)
            return "You are nowhere. You cannot drop anything.";

        Item? item = null;
        foreach (var itemId in player.Inventory)
        {
            var candidate = await itemRepository.GetByIdAsync(itemId, ct);
            if (candidate is not null &&
                candidate.Name.Equals(itemName, StringComparison.OrdinalIgnoreCase))
            {
                item = candidate;
                break;
            }
        }

        if (item is null)
            return $"You are not carrying a '{itemName}'.";

        player.Inventory.Remove(item.Id);
        room.ItemIds.Add(item.Id);
        await playerRepository.SaveAsync(player, ct);

        return $"You drop the {item.Name}.";
    }

    private async Task<Item?> FindItemInRoomAsync(
        Room room, string itemName, CancellationToken ct)
    {
        foreach (var itemId in room.ItemIds)
        {
            var item = await itemRepository.GetByIdAsync(itemId, ct);
            if (item is not null &&
                item.Name.Equals(itemName, StringComparison.OrdinalIgnoreCase))
            {
                return item;
            }
        }
        return null;
    }
}
