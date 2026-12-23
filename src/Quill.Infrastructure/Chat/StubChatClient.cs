using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Quill.Infrastructure.Chat;

public sealed class StubChatClient : IChatClient
{
    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var messageList = messages.ToList();
        var lastMessage = messageList.LastOrDefault();

        if (lastMessage?.Role == ChatRole.Tool)
        {
            var toolResult = lastMessage.Contents
                .OfType<FunctionResultContent>()
                .FirstOrDefault();
            var resultText = toolResult?.Result?.ToString() ?? "...";
            return Task.FromResult(new ChatResponse(
                new ChatMessage(ChatRole.Assistant, $"[stub narration] {resultText}")));
        }

        var userText = messageList
            .LastOrDefault(m => m.Role == ChatRole.User)?.Text ?? string.Empty;
        var input = userText.ToLowerInvariant();

        if (input.Contains("look") || input.Contains("examine") || input.Contains("where"))
        {
            return Task.FromResult(CreateToolCallResponse("look", "call_look_1",
                new Dictionary<string, object?>()));
        }

        var directions = new[] { "north", "south", "east", "west" };
        var matchedDir = directions.FirstOrDefault(d => input.Contains(d));
        if (matchedDir is not null || input.Contains("go ") || input.Contains("move"))
        {
            var dir = matchedDir ?? "north";
            return Task.FromResult(CreateToolCallResponse("move_to", "call_move_1",
                new Dictionary<string, object?> { ["direction"] = dir }));
        }

        return Task.FromResult(new ChatResponse(
            new ChatMessage(ChatRole.Assistant,
                $"[stub] The narrator considers: \"{userText}\"")));
    }

    private static ChatResponse CreateToolCallResponse(
        string toolName,
        string callId,
        Dictionary<string, object?> arguments)
    {
        var callContent = new FunctionCallContent(callId, toolName, arguments);
        return new ChatResponse(new ChatMessage(ChatRole.Assistant, [callContent]));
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
