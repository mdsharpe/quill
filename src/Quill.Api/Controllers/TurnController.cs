using Microsoft.AspNetCore.Mvc;
using Quill.Application.Turn;

namespace Quill.Api.Controllers;

[ApiController]
[Route("api/turn")]
public class TurnController(ProcessTurnHandler handler) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<TurnResult>> Post(
        [FromBody] TurnRequest request,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(request, ct);
        return Ok(result);
    }
}
