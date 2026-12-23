using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Quill.Application.Turn;
using Quill.Domain.Players;
using Quill.Domain.Rooms;

namespace Quill.Application.Tests;

public sealed class ProcessTurnHandlerTests
{
    private static readonly Room TestRoom = new(
        "test-room",
        "Test Chamber",
        "A bare stone room with a single torch.",
        new Dictionary<string, string> { ["north"] = "other-room" });

    private static readonly Room OtherRoom = new(
        "other-room",
        "Other Room",
        "A dark corridor.",
        new Dictionary<string, string> { ["south"] = "test-room" });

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
    public async Task HandleAsync_ToolResult_IsPassedBackToChatClient()
    {
        string? capturedToolResult = null;
        var mock = new MockChatClient(callCount =>
        {
            if (callCount == 0)
                return ToolCallResponse("look", "call_1", new Dictionary<string, object?>());
            return TextResponse("Done.");
        });
        mock.OnMessagesReceived = msgs =>
        {
            var toolMsg = msgs.LastOrDefault(m => m.Role == ChatRole.Tool);
            if (toolMsg is not null)
                capturedToolResult = toolMsg.Contents
                    .OfType<FunctionResultContent>()
                    .FirstOrDefault()?.Result?.ToString();
        };
        var handler = CreateHandler(mock);

        await handler.HandleAsync(new TurnRequest("look"));

        Assert.NotNull(capturedToolResult);
        Assert.Contains("Test Chamber", capturedToolResult);
    }

    private static ProcessTurnHandler CreateHandler(
        MockChatClient mock,
        Player? player = null)
    {
        var rooms = new MockRoomRepository(TestRoom, OtherRoom);
        var players = new MockPlayerRepository(player ?? CreatePlayer());
        return new ProcessTurnHandler(mock, rooms, players);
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
    }

    private sealed class MockPlayerRepository(Player player) : IPlayerRepository
    {
        public Task<Player> GetCurrentPlayerAsync(CancellationToken ct = default) =>
            Task.FromResult(player);

        public Task SaveAsync(Player player, CancellationToken ct = default) =>
            Task.CompletedTask;
    }

    private sealed class MockChatClient(Func<int, ChatResponse> responder) : IChatClient
    {
        public int CallCount { get; private set; }
        public Action<List<ChatMessage>>? OnMessagesReceived { get; set; }

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            var msgList = messages.ToList();
            OnMessagesReceived?.Invoke(msgList);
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
