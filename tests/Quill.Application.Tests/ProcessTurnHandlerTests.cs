using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Quill.Application.Turn;
using Quill.Domain.Enemies;
using Quill.Domain.Items;
using Quill.Domain.Players;
using Quill.Domain.Rooms;

namespace Quill.Application.Tests;

public sealed class ProcessTurnHandlerTests
{
    private static Room CreateTestRoom() => new()
    {
        Id = "test-room",
        Name = "Test Chamber",
        Description = "A bare stone room with a single torch.",
        Exits = new Dictionary<string, string> { ["north"] = "other-room" }
    };

    private static Room CreateOtherRoom() => new()
    {
        Id = "other-room",
        Name = "Other Room",
        Description = "A dark corridor.",
        Exits = new Dictionary<string, string> { ["south"] = "test-room" }
    };

    private static Player CreatePlayer() => new()
    {
        Id = "player-1",
        CurrentRoomId = "test-room",
        Hp = 10,
        MaxHp = 10
    };

    [Fact]
    public async Task HandleAsync_PlainTextResponse_ReturnsNarration()
    {
        var mock = new MockChatClient(_ => TextResponse("You see nothing unusual."));
        var handler = CreateHandler(mock);

        var result = await handler.HandleAsync(new TurnRequest("hello"));

        Assert.Equal("You see nothing unusual.", result.Narration);
    }

    [Fact]
    public async Task HandleAsync_LookToolCall_ExecutesAndReturnsNarration()
    {
        var mock = new MockChatClient(callCount => callCount == 0
            ? ToolCallResponse("look", "call_1", new Dictionary<string, object?>())
            : TextResponse("You see a bare stone room."));
        var handler = CreateHandler(mock);

        var result = await handler.HandleAsync(new TurnRequest("look around"));

        Assert.Equal("You see a bare stone room.", result.Narration);
        Assert.Equal(2, mock.CallCount);
    }

    [Fact]
    public async Task HandleAsync_MoveToValidExit_UpdatesPlayerRoom()
    {
        var player = CreatePlayer();
        var mock = new MockChatClient(callCount => callCount == 0
            ? ToolCallResponse("move_to", "call_1",
                new Dictionary<string, object?> { ["direction"] = "north" })
            : TextResponse("You move north."));
        var handler = CreateHandler(mock, player);

        await handler.HandleAsync(new TurnRequest("go north"));

        Assert.Equal("other-room", player.CurrentRoomId);
    }

    [Fact]
    public async Task HandleAsync_MoveToInvalidExit_DoesNotUpdatePlayerRoom()
    {
        var player = CreatePlayer();
        var mock = new MockChatClient(callCount => callCount == 0
            ? ToolCallResponse("move_to", "call_1",
                new Dictionary<string, object?> { ["direction"] = "west" })
            : TextResponse("You can't go that way."));
        var handler = CreateHandler(mock, player);

        await handler.HandleAsync(new TurnRequest("go west"));

        Assert.Equal("test-room", player.CurrentRoomId);
    }

    [Fact]
    public async Task HandleAsync_TakeItem_AddsToInventory()
    {
        var player = CreatePlayer();
        var room = CreateTestRoom();
        room.ItemIds.Add("item-torch");
        var mock = new MockChatClient(callCount => callCount == 0
            ? ToolCallResponse("take_item", "call_1",
                new Dictionary<string, object?> { ["itemName"] = "torch" })
            : TextResponse("You take the torch."));
        var handler = CreateHandler(mock, player, room);

        await handler.HandleAsync(new TurnRequest("take the torch"));

        Assert.Contains("item-torch", player.Inventory);
        Assert.DoesNotContain("item-torch", room.ItemIds);
    }

    [Fact]
    public async Task HandleAsync_DropItem_RemovesFromInventory()
    {
        var player = CreatePlayer();
        player.Inventory.Add("item-torch");
        var room = CreateTestRoom();
        var mock = new MockChatClient(callCount => callCount == 0
            ? ToolCallResponse("drop_item", "call_1",
                new Dictionary<string, object?> { ["itemName"] = "torch" })
            : TextResponse("You drop the torch."));
        var handler = CreateHandler(mock, player, room);

        await handler.HandleAsync(new TurnRequest("drop the torch"));

        Assert.DoesNotContain("item-torch", player.Inventory);
        Assert.Contains("item-torch", room.ItemIds);
    }

    [Fact]
    public async Task HandleAsync_ReturnsGameState_WithLocationHpInventory()
    {
        var player = CreatePlayer();
        player.Inventory.Add("item-torch");
        var mock = new MockChatClient(_ => TextResponse("Ok."));
        var handler = CreateHandler(mock, player);

        var result = await handler.HandleAsync(new TurnRequest("status"));

        Assert.Equal("Test Chamber", result.State.Location);
        Assert.Equal(10, result.State.Hp);
        Assert.Equal(10, result.State.MaxHp);
        Assert.Contains("torch", result.State.Inventory);
    }

    [Fact]
    public async Task HandleAsync_AttackEnemy_DealsDamageDeterministically()
    {
        var player = CreatePlayer();
        var room = CreateTestRoom();
        room.EnemyIds.Add("enemy-rat");
        var enemy = new Enemy
        {
            Id = "enemy-rat",
            Name = "giant rat",
            Description = "A large rat.",
            Hp = 6,
            MaxHp = 6,
            DamagePerAttack = 2
        };
        var mock = new MockChatClient(callCount => callCount == 0
            ? ToolCallResponse("attack", "call_1",
                new Dictionary<string, object?> { ["enemyName"] = "giant rat" })
            : TextResponse("You strike the rat."));
        var handler = CreateHandler(mock, player, room, enemy);

        await handler.HandleAsync(new TurnRequest("attack the giant rat"));

        Assert.Equal(3, enemy.Hp);
        Assert.Equal(8, player.Hp);
    }

    [Fact]
    public async Task HandleAsync_AttackEnemy_ToDefeat_RemovesFromRoom()
    {
        var player = CreatePlayer();
        var room = CreateTestRoom();
        room.EnemyIds.Add("enemy-rat");
        var enemy = new Enemy
        {
            Id = "enemy-rat",
            Name = "giant rat",
            Description = "A large rat.",
            Hp = 3,
            MaxHp = 6,
            DamagePerAttack = 2
        };
        var mock = new MockChatClient(callCount => callCount == 0
            ? ToolCallResponse("attack", "call_1",
                new Dictionary<string, object?> { ["enemyName"] = "giant rat" })
            : TextResponse("The rat falls!"));
        var handler = CreateHandler(mock, player, room, enemy);

        await handler.HandleAsync(new TurnRequest("attack the giant rat"));

        Assert.True(enemy.IsDefeated);
        Assert.DoesNotContain("enemy-rat", room.EnemyIds);
        Assert.Equal(10, player.Hp);
    }

    [Fact]
    public async Task HandleAsync_GenerateRoom_CreatesRoomAndMovesPlayer()
    {
        var player = CreatePlayer();
        var roomWithUnmappedExit = new Room
        {
            Id = "test-room",
            Name = "Test Chamber",
            Description = "A bare stone room.",
            Exits = new Dictionary<string, string> { ["west"] = "room-new-west" }
        };
        var repo = new MockRoomRepository(roomWithUnmappedExit);
        var players = new MockPlayerRepository(player);
        var items = new MockItemRepository();
        var enemies = new MockEnemyRepository(null);

        var callCount = 0;
        var mock = new MockChatClient(_ =>
        {
            callCount++;
            return callCount switch
            {
                1 => ToolCallResponse("move_to", "call_1",
                    new Dictionary<string, object?> { ["direction"] = "west" }),
                2 => ToolCallResponse("generate_room", "call_2",
                    new Dictionary<string, object?>
                    {
                        ["direction"] = "west",
                        ["name"] = "Sunlit Meadow",
                        ["description"] = "A wide meadow bathed in golden light."
                    }),
                _ => TextResponse("You enter the meadow.")
            };
        });

        var handler = new ProcessTurnHandler(
            mock, repo, players, items, enemies,
            NullLogger<ProcessTurnHandler>.Instance);
        await handler.HandleAsync(new TurnRequest("go west"));

        Assert.Equal("room-new-west", player.CurrentRoomId);
        var newRoom = await repo.GetByIdAsync("room-new-west");
        Assert.NotNull(newRoom);
        Assert.Equal("Sunlit Meadow", newRoom.Name);
    }

    private static ProcessTurnHandler CreateHandler(
        MockChatClient mock,
        Player? player = null,
        Room? room = null,
        Enemy? enemy = null)
    {
        var testRoom = room ?? CreateTestRoom();
        var rooms = new MockRoomRepository(testRoom, CreateOtherRoom());
        var players = new MockPlayerRepository(player ?? CreatePlayer());
        var items = new MockItemRepository();
        var enemies = new MockEnemyRepository(enemy);
        return new ProcessTurnHandler(
            mock, rooms, players, items, enemies,
            NullLogger<ProcessTurnHandler>.Instance);
    }

    private static ChatResponse TextResponse(string text) =>
        new(new ChatMessage(ChatRole.Assistant, text));

    private static ChatResponse ToolCallResponse(
        string name,
        string callId,
        Dictionary<string, object?> args) =>
        new(new ChatMessage(ChatRole.Assistant,
        [
            new FunctionCallContent(callId, name, args)
        ]));

    private sealed class MockRoomRepository(params Room[] rooms) : IRoomRepository
    {
        private readonly Dictionary<string, Room> _rooms =
            rooms.ToDictionary(r => r.Id);

        public Task<Room> GetStartingRoomAsync(CancellationToken ct = default) =>
            Task.FromResult(_rooms.Values.First());

        public Task<Room?> GetByIdAsync(string id, CancellationToken ct = default) =>
            Task.FromResult(_rooms.GetValueOrDefault(id));

        public Task SaveAsync(Room room, CancellationToken ct = default)
        {
            _rooms[room.Id] = room;
            return Task.CompletedTask;
        }
    }

    private sealed class MockPlayerRepository(Player player) : IPlayerRepository
    {
        public Task<Player> GetCurrentPlayerAsync(CancellationToken ct = default) =>
            Task.FromResult(player);

        public Task SaveAsync(Player player, CancellationToken ct = default) =>
            Task.CompletedTask;
    }

    private sealed class MockItemRepository : IItemRepository
    {
        private readonly Dictionary<string, Item> _items = new()
        {
            ["item-torch"] = new Item("item-torch", "torch", "A wooden torch."),
            ["item-key"] = new Item("item-key", "rusty key", "An old key.")
        };

        public Task<Item?> GetByIdAsync(string id, CancellationToken ct = default) =>
            Task.FromResult(_items.GetValueOrDefault(id));

        public Task<Item?> FindByNameAsync(string name, CancellationToken ct = default) =>
            Task.FromResult(_items.Values.FirstOrDefault(
                i => i.Name.Equals(name, StringComparison.OrdinalIgnoreCase)));
    }

    private sealed class MockEnemyRepository(Enemy? enemy) : IEnemyRepository
    {
        private readonly Dictionary<string, Enemy> _enemies =
            enemy is not null
                ? new Dictionary<string, Enemy> { [enemy.Id] = enemy }
                : [];

        public Task<Enemy?> GetByIdAsync(string id, CancellationToken ct = default) =>
            Task.FromResult(_enemies.GetValueOrDefault(id));

        public Task SaveAsync(Enemy enemy, CancellationToken ct = default)
        {
            _enemies[enemy.Id] = enemy;
            return Task.CompletedTask;
        }
    }

    private sealed class MockChatClient(Func<int, ChatResponse> responder) : IChatClient
    {
        public int CallCount { get; private set; }

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            var response = responder(CallCount);
            CallCount++;
            return Task.FromResult(response);
        }

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            var response = await GetResponseAsync(messages, options, cancellationToken);
            yield return new ChatResponseUpdate(ChatRole.Assistant, response.Text);
        }

        public object? GetService(Type serviceType, object? serviceKey = null) =>
            serviceType.IsInstanceOfType(this) ? this : null;

        public void Dispose() { }
    }
}
