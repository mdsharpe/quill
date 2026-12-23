using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Quill.Application.Turn;
using Quill.Domain.Rooms;

namespace Quill.Application.Tests;

public sealed class ProcessTurnHandlerTests
{
    private static readonly Room TestRoom = new(
        "test-room",
        "Test Chamber",
        "A bare stone room with a single torch.");

    [Fact]
    public async Task HandleAsync_SendsSystemAndUserMessages_ToChatClient()
    {
        var mock = new MockChatClient("Hello, adventurer!");
        var handler = new ProcessTurnHandler(mock, new MockRoomRepository(TestRoom));

        await handler.HandleAsync(new TurnRequest("look around"));

        Assert.Equal(2, mock.ReceivedMessages.Count);
        Assert.Equal(ChatRole.System, mock.ReceivedMessages[0].Role);
        Assert.Equal(ChatRole.User, mock.ReceivedMessages[1].Role);
    }

    [Fact]
    public async Task HandleAsync_ReturnsNarration_FromChatClient()
    {
        var mock = new MockChatClient("You see a dark forest.");
        var handler = new ProcessTurnHandler(mock, new MockRoomRepository(TestRoom));

        var result = await handler.HandleAsync(new TurnRequest("look"));

        Assert.Equal("You see a dark forest.", result.Narration);
    }

    [Fact]
    public async Task HandleAsync_IncludesPlayerInput_InUserMessage()
    {
        var mock = new MockChatClient("ok");
        var handler = new ProcessTurnHandler(mock, new MockRoomRepository(TestRoom));

        await handler.HandleAsync(new TurnRequest("take the sword"));

        Assert.Contains("take the sword", mock.ReceivedMessages[1].Text);
    }

    [Fact]
    public async Task HandleAsync_IncludesRoomName_InUserMessage()
    {
        var mock = new MockChatClient("ok");
        var handler = new ProcessTurnHandler(mock, new MockRoomRepository(TestRoom));

        await handler.HandleAsync(new TurnRequest("look"));

        Assert.Contains("Test Chamber", mock.ReceivedMessages[1].Text);
    }

    [Fact]
    public async Task HandleAsync_IncludesRoomDescription_InUserMessage()
    {
        var mock = new MockChatClient("ok");
        var handler = new ProcessTurnHandler(mock, new MockRoomRepository(TestRoom));

        await handler.HandleAsync(new TurnRequest("look"));

        Assert.Contains("A bare stone room with a single torch.", mock.ReceivedMessages[1].Text);
    }

    private sealed class MockRoomRepository(Room room) : IRoomRepository
    {
        public Task<Room> GetStartingRoomAsync(CancellationToken ct = default) =>
            Task.FromResult(room);

        public Task<Room?> GetByIdAsync(string id, CancellationToken ct = default) =>
            Task.FromResult<Room?>(room.Id == id ? room : null);
    }

    private sealed class MockChatClient(string responseText) : IChatClient
    {
        public List<ChatMessage> ReceivedMessages { get; } = [];

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            ReceivedMessages.AddRange(messages);
            return Task.FromResult(
                new ChatResponse(new ChatMessage(ChatRole.Assistant, responseText)));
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
