using Microsoft.Extensions.AI;

namespace Quill.Application.Turn;

public sealed class ProcessTurnHandler(IChatClient chatClient)
{
    public async Task<TurnResult> HandleAsync(TurnRequest request, CancellationToken ct = default)
    {
        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, TurnPrompt.SystemPrompt),
            new(ChatRole.User, TurnPrompt.BuildUserMessage(request.Input))
        };

        var response = await chatClient.GetResponseAsync(messages, cancellationToken: ct);

        return new TurnResult(response.Text);
    }
}
