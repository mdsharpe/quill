using Microsoft.Extensions.AI;
using Quill.Domain.Players;
using Quill.Domain.Rooms;

namespace Quill.Application.Turn;

public sealed class ProcessTurnHandler(
    IChatClient chatClient,
    IRoomRepository roomRepository,
    IPlayerRepository playerRepository)
{
    private const int MaxToolRoundTrips = 5;

    public async Task<TurnResult> HandleAsync(TurnRequest request, CancellationToken ct = default)
    {
        var player = await playerRepository.GetCurrentPlayerAsync(ct);
        var room = await roomRepository.GetByIdAsync(player.CurrentRoomId, ct)
            ?? throw new InvalidOperationException($"Room '{player.CurrentRoomId}' not found.");

        var executor = new GameToolExecutor(roomRepository, playerRepository);

        var tools = new List<AITool>
        {
            AIFunctionFactory.Create(executor.LookAsync, "look"),
            AIFunctionFactory.Create(executor.MoveToAsync, "move_to"),
        };

        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, TurnPrompt.BuildSystemPrompt(room, player)),
            new(ChatRole.User, TurnPrompt.BuildUserMessage(request.Input))
        };

        var options = new ChatOptions { Tools = tools };

        for (var round = 0; round < MaxToolRoundTrips; round++)
        {
            var response = await chatClient.GetResponseAsync(messages, options, ct);

            foreach (var msg in response.Messages)
                messages.Add(msg);

            var toolCalls = response.Messages
                .SelectMany(m => m.Contents)
                .OfType<FunctionCallContent>()
                .ToList();

            if (toolCalls.Count == 0)
                return new TurnResult(response.Text);

            foreach (var toolCall in toolCalls)
            {
                var result = await ExecuteToolAsync(executor, toolCall, ct);
                messages.Add(new ChatMessage(ChatRole.Tool,
                [
                    new FunctionResultContent(toolCall.CallId, result)
                ]));
            }
        }

        return new TurnResult("The narrator is at a loss for words.");
    }

    private static async Task<string> ExecuteToolAsync(
        GameToolExecutor executor,
        FunctionCallContent toolCall,
        CancellationToken ct)
    {
        try
        {
            return toolCall.Name switch
            {
                "look" => await executor.LookAsync(ct),
                "move_to" => await executor.MoveToAsync(
                    GetStringArg(toolCall, "direction"), ct),
                _ => $"Unknown tool: {toolCall.Name}"
            };
        }
        catch (Exception ex)
        {
            return $"Tool error: {ex.Message}";
        }
    }

    private static string GetStringArg(FunctionCallContent toolCall, string name)
    {
        if (toolCall.Arguments is not null
            && toolCall.Arguments.TryGetValue(name, out var value)
            && value is not null)
        {
            return value.ToString() ?? string.Empty;
        }
        return string.Empty;
    }
}
