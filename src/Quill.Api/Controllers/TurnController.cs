using Microsoft.AspNetCore.Mvc;
using Quill.Application.Turn;

namespace Quill.Api.Controllers;

[ApiController]
[Route("api/turn")]
public class TurnController(
    ProcessTurnHandler handler,
    ILogger<TurnController> logger) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<TurnResult>> Post(
        [FromBody] TurnRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Input))
        {
            return BadRequest(new { error = "Input cannot be empty." });
        }

        if (request.Input.Length > 500)
        {
            return BadRequest(new { error = "Input too long (max 500 characters)." });
        }

        try
        {
            var result = await handler.HandleAsync(request, ct);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            logger.LogError(ex, "Game state error processing turn");
            return StatusCode(500, new { error = "Game state error. Please restart." });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error processing turn");
            return StatusCode(500, new { error = "An unexpected error occurred." });
        }
    }
}
