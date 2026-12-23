using Microsoft.Extensions.AI;
using Quill.Domain.Rooms;

namespace Quill.Application.Turn;

public sealed class ProcessTurnHandler(
    IChatClient chatClient,
    IRoomRepository roomRepository)
{
    public async Task<TurnResult> HandleAsync(TurnRequest request, CancellationToken ct = default)
    {
        var currentRoom = await roomRepository.GetStartingRoomAsync(ct);

        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, TurnPrompt.SystemPrompt),
            new(ChatRole.User, TurnPrompt.BuildUserMessage(request.Input, currentRoom))
        };

        var response = await chatClient.GetResponseAsync(messages, cancellationToken: ct);

        return new TurnResult(response.Text);
    }
}
