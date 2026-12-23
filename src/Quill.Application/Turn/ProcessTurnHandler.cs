using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Quill.Domain.Enemies;
using Quill.Domain.Items;
using Quill.Domain.Players;
using Quill.Domain.Rooms;

namespace Quill.Application.Turn;

public sealed class ProcessTurnHandler(
    IChatClient chatClient,
    IRoomRepository roomRepository,
    IPlayerRepository playerRepository,
    IItemRepository itemRepository,
    IEnemyRepository enemyRepository,
    ILogger<ProcessTurnHandler> logger)
{
    private const int MaxToolRoundTrips = 8;

    public async Task<TurnResult> HandleAsync(TurnRequest request, CancellationToken ct = default)
    {
        logger.LogInformation("Processing turn: {Input}", request.Input);

        var player = await playerRepository.GetCurrentPlayerAsync(ct);
        var room = await roomRepository.GetByIdAsync(player.CurrentRoomId, ct)
            ?? throw new InvalidOperationException($"Room '{player.CurrentRoomId}' not found.");

        var executor = new GameToolExecutor(
            roomRepository, playerRepository, itemRepository, enemyRepository);

        var tools = new List<AITool>
        {
            AIFunctionFactory.Create(executor.LookAsync, "look"),
            AIFunctionFactory.Create(executor.MoveToAsync, "move_to"),
            AIFunctionFactory.Create(executor.TakeItemAsync, "take_item"),
            AIFunctionFactory.Create(executor.DropItemAsync, "drop_item"),
            AIFunctionFactory.Create(executor.AttackAsync, "attack"),
            AIFunctionFactory.Create(executor.GenerateRoomAsync, "generate_room"),
        };

        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, TurnPrompt.BuildSystemPrompt(room, player)),
            new(ChatRole.User, TurnPrompt.BuildUserMessage(request.Input))
        };

        var options = new ChatOptions { Tools = tools };
        string narration = "The narrator is at a loss for words.";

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
            {
                narration = response.Text;
                break;
            }

            foreach (var toolCall in toolCalls)
            {
                logger.LogDebug("Executing tool: {ToolName}", toolCall.Name);
                var result = await ExecuteToolAsync(executor, toolCall, ct);

                if (result.StartsWith(GameToolExecutor.UnmappedExitPrefix))
                {
                    var direction = result[GameToolExecutor.UnmappedExitPrefix.Length..];
                    logger.LogInformation("Unmapped exit detected: {Direction}", direction);
                    messages.Add(new ChatMessage(ChatRole.Tool,
                    [
                        new FunctionResultContent(toolCall.CallId,
                            $"The path {direction} is unmapped. " +
                            $"Call the 'generate_room' tool to create what lies {direction}. " +
                            $"Provide a name and description fitting the tone of the adventure.")
                    ]));
                    continue;
                }

                messages.Add(new ChatMessage(ChatRole.Tool,
                [
                    new FunctionResultContent(toolCall.CallId, result)
                ]));
            }
        }

        logger.LogInformation("Turn complete. Narration length: {Length}", narration.Length);

        var updatedPlayer = await playerRepository.GetCurrentPlayerAsync(ct);
        var updatedRoom = await roomRepository.GetByIdAsync(updatedPlayer.CurrentRoomId, ct);
        var inventoryNames = new List<string>();
        foreach (var itemId in updatedPlayer.Inventory)
        {
            var item = await itemRepository.GetByIdAsync(itemId, ct);
            if (item is not null)
                inventoryNames.Add(item.Name);
        }

        return new TurnResult(
            narration,
            new GameState(
                updatedRoom?.Name ?? "Unknown",
                updatedPlayer.Hp,
                updatedPlayer.MaxHp,
                inventoryNames));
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
                "take_item" => await executor.TakeItemAsync(
                    GetStringArg(toolCall, "itemName"), ct),
                "drop_item" => await executor.DropItemAsync(
                    GetStringArg(toolCall, "itemName"), ct),
                "attack" => await executor.AttackAsync(
                    GetStringArg(toolCall, "enemyName"), ct),
                "generate_room" => await executor.GenerateRoomAsync(
                    GetStringArg(toolCall, "direction"),
                    GetStringArg(toolCall, "name"),
                    GetStringArg(toolCall, "description"), ct),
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
