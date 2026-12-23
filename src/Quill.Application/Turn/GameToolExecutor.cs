using Quill.Domain.Enemies;
using Quill.Domain.Items;
using Quill.Domain.Players;
using Quill.Domain.Rooms;

namespace Quill.Application.Turn;

public sealed class GameToolExecutor(
    IRoomRepository roomRepository,
    IPlayerRepository playerRepository,
    IItemRepository itemRepository,
    IEnemyRepository enemyRepository)
{
    private const int PlayerDamagePerAttack = 3;

    public const string UnmappedExitPrefix = "UNMAPPED_EXIT:";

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

        var enemies = new List<string>();
        foreach (var enemyId in room.EnemyIds)
        {
            var enemy = await enemyRepository.GetByIdAsync(enemyId, ct);
            if (enemy is not null && !enemy.IsDefeated)
                enemies.Add($"{enemy.Name} (HP: {enemy.Hp}/{enemy.MaxHp})");
        }
        var enemiesText = enemies.Count > 0
            ? string.Join(", ", enemies)
            : "none";

        return $"{room.Name}\n{room.Description}\nExits: {exits}\nItems: {itemsText}\nEnemies: {enemiesText}";
    }

    public async Task<string> MoveToAsync(string direction, CancellationToken ct = default)
    {
        var player = await playerRepository.GetCurrentPlayerAsync(ct);
        if (player.IsDead)
            return "You are dead. You cannot move.";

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
            return $"{UnmappedExitPrefix}{dir}";

        player.CurrentRoomId = targetRoomId;
        await playerRepository.SaveAsync(player, ct);

        return $"You move {dir} to {targetRoom.Name}.\n{targetRoom.Description}";
    }

    public async Task<string> GenerateRoomAsync(
        string direction,
        string name,
        string description,
        CancellationToken ct = default)
    {
        var player = await playerRepository.GetCurrentPlayerAsync(ct);
        var currentRoom = await roomRepository.GetByIdAsync(player.CurrentRoomId, ct);

        if (currentRoom is null)
            return "You are nowhere. Cannot generate a room.";

        var dir = direction.Trim().ToLowerInvariant();

        if (!currentRoom.Exits.TryGetValue(dir, out var targetRoomId))
            return $"No exit '{dir}' exists from {currentRoom.Name}.";

        var existing = await roomRepository.GetByIdAsync(targetRoomId, ct);
        if (existing is not null)
            return $"The exit {dir} is already mapped to {existing.Name}.";

        var newRoom = new Room
        {
            Id = targetRoomId,
            Name = name,
            Description = description,
            Exits = new Dictionary<string, string>
            {
                [ReverseDirection(dir)] = currentRoom.Id
            }
        };

        await roomRepository.SaveAsync(newRoom, ct);

        player.CurrentRoomId = newRoom.Id;
        await playerRepository.SaveAsync(player, ct);

        return $"You move {dir} to {newRoom.Name}.\n{newRoom.Description}";
    }

    public async Task<string> TakeItemAsync(string itemName, CancellationToken ct = default)
    {
        var player = await playerRepository.GetCurrentPlayerAsync(ct);
        if (player.IsDead)
            return "You are dead. You cannot take anything.";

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
        if (player.IsDead)
            return "You are dead. You cannot drop anything.";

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

    public async Task<string> AttackAsync(string enemyName, CancellationToken ct = default)
    {
        var player = await playerRepository.GetCurrentPlayerAsync(ct);
        if (player.IsDead)
            return "You are dead. You cannot attack.";

        var room = await roomRepository.GetByIdAsync(player.CurrentRoomId, ct);
        if (room is null)
            return "You are nowhere. There is nothing to attack.";

        Enemy? enemy = null;
        foreach (var enemyId in room.EnemyIds)
        {
            var candidate = await enemyRepository.GetByIdAsync(enemyId, ct);
            if (candidate is not null && !candidate.IsDefeated &&
                candidate.Name.Equals(enemyName, StringComparison.OrdinalIgnoreCase))
            {
                enemy = candidate;
                break;
            }
        }

        if (enemy is null)
            return $"There is no '{enemyName}' here to attack.";

        enemy.Hp -= PlayerDamagePerAttack;
        var result = $"You strike the {enemy.Name} for {PlayerDamagePerAttack} damage.";

        if (enemy.IsDefeated)
        {
            room.EnemyIds.Remove(enemy.Id);
            await enemyRepository.SaveAsync(enemy, ct);
            await playerRepository.SaveAsync(player, ct);
            return $"{result} The {enemy.Name} falls, defeated!";
        }

        player.Hp -= enemy.DamagePerAttack;
        result += $" The {enemy.Name} retaliates for {enemy.DamagePerAttack} damage.";

        if (player.IsDead)
        {
            result += " You collapse. Your adventure is over.";
        }
        else
        {
            result += $" (Enemy HP: {enemy.Hp}/{enemy.MaxHp}, Your HP: {player.Hp}/{player.MaxHp})";
        }

        await enemyRepository.SaveAsync(enemy, ct);
        await playerRepository.SaveAsync(player, ct);

        return result;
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

    private static string ReverseDirection(string direction) => direction switch
    {
        "north" => "south",
        "south" => "north",
        "east" => "west",
        "west" => "east",
        "up" => "down",
        "down" => "up",
        _ => "back"
    };
}
