using System.Runtime.CompilerServices;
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

            if (resultText.Contains("unmapped", StringComparison.OrdinalIgnoreCase)
                && resultText.Contains("generate_room", StringComparison.OrdinalIgnoreCase))
            {
                var direction = ExtractDirection(resultText);
                return Task.FromResult(CreateToolCallResponse("generate_room", "call_gen_1",
                    new Dictionary<string, object?>
                    {
                        ["direction"] = direction,
                        ["name"] = $"Generated {direction}ern Passage",
                        ["description"] = $"A procedurally generated area to the {direction}. " +
                            "The air here is different — heavier, older. " +
                            "Strange symbols are carved into the surrounding stone."
                    }));
            }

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

        if (input.Contains("take ") || input.Contains("pick up") || input.Contains("grab "))
        {
            var itemName = ExtractItemName(input, ["take ", "pick up ", "grab "]);
            return Task.FromResult(CreateToolCallResponse("take_item", "call_take_1",
                new Dictionary<string, object?> { ["itemName"] = itemName }));
        }

        if (input.Contains("drop "))
        {
            var itemName = ExtractItemName(input, ["drop "]);
            return Task.FromResult(CreateToolCallResponse("drop_item", "call_drop_1",
                new Dictionary<string, object?> { ["itemName"] = itemName }));
        }

        if (input.Contains("attack ") || input.Contains("hit ") || input.Contains("strike ") || input.Contains("fight "))
        {
            var enemyName = ExtractItemName(input, ["attack ", "hit ", "strike ", "fight "]);
            return Task.FromResult(CreateToolCallResponse("attack", "call_attack_1",
                new Dictionary<string, object?> { ["enemyName"] = enemyName }));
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

    private static string ExtractDirection(string text)
    {
        foreach (var dir in new[] { "north", "south", "east", "west", "up", "down" })
        {
            if (text.Contains(dir, StringComparison.OrdinalIgnoreCase))
                return dir;
        }
        return "north";
    }

    private static string ExtractItemName(string input, string[] prefixes)
    {
        foreach (var prefix in prefixes)
        {
            var idx = input.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                var remainder = input[(idx + prefix.Length)..]
                    .Trim()
                    .TrimEnd('"', '\'', '.', ',', '!', '?')
                    .Trim();
                foreach (var article in new[] { "the ", "a ", "an " })
                {
                    if (remainder.StartsWith(article, StringComparison.OrdinalIgnoreCase))
                        remainder = remainder[article.Length..].TrimStart();
                }
                return remainder;
            }
        }
        return "item";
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
