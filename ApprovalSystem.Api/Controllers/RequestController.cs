using ApprovalSystem.Api.Security;
using ApprovalSystem.Application.DTOs.Requests;
using ApprovalSystem.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApprovalSystem.Api.Controllers;

/// <summary>Requests: create, edit, submit, withdraw and track.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class RequestController : ControllerBase
{
    private readonly IRequestService _requestService;
    private readonly ICallerAccessor _caller;

    public RequestController(IRequestService requestService, ICallerAccessor caller)
    {
        _requestService = requestService;
        _caller = caller;
    }

    /// <summary>Create a request (and by default submit it for approval).</summary>
    /// <remarks>
    /// The requester is the signed-in user. With <c>submitImmediately</c> = true (default) level 1 is assigned in the
    /// same transaction; if no eligible approver exists the call returns 422 and nothing is saved.
    /// With false, a Draft is saved for later submission.
    /// </remarks>
    [HttpPost]
    [ProducesResponseType(typeof(RequestResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<RequestResponseDto>> Create([FromBody] CreateRequestDto dto)
    {
        var result = await _requestService.CreateAsync(dto, _caller.Current);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    /// <summary>List requests visible to me.</summary>
    /// <remarks>Administrators see every request. Other users see requests they raised or hold an approval step on.</remarks>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<RequestResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<RequestResponseDto>>> GetAll() =>
        Ok(await _requestService.GetAllAsync(_caller.Current));

    /// <summary>List requests I raised.</summary>
    [HttpGet("mine")]
    [ProducesResponseType(typeof(IEnumerable<RequestResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<RequestResponseDto>>> GetMine() =>
        Ok(await _requestService.GetMineAsync(_caller.Current));

    /// <summary>Get a request with its current level, rowVersion and full approval history.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(RequestResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RequestResponseDto>> GetById(Guid id)
    {
        var result = await _requestService.GetByIdAsync(id, _caller.Current);
        if (result == null)
            return NotFound(new ProblemDetails { Status = 404, Title = "Not Found", Detail = $"Request with ID {id} was not found." });

        return Ok(result);
    }

    /// <summary>Edit a Draft or ReturnedForRevision request (requester only).</summary>
    /// <remarks>Requests under review or finished cannot be edited, so amounts cannot change after an approver has seen them.</remarks>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(RequestResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<RequestResponseDto>> Update(Guid id, [FromBody] UpdateRequestDto dto) =>
        Ok(await _requestService.UpdateAsync(id, dto, _caller.Current));

    /// <summary>Submit a Draft, or resubmit a returned request (restarts from level 1).</summary>
    [HttpPost("{id:guid}/submit")]
    [ProducesResponseType(typeof(RequestResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<RequestResponseDto>> Submit(Guid id, [FromBody] SubmitRequestDto? dto) =>
        Ok(await _requestService.SubmitAsync(id, dto ?? new SubmitRequestDto(), _caller.Current));

    /// <summary>Withdraw (requester) or cancel (administrator) a request that is not final.</summary>
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(typeof(RequestResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<RequestResponseDto>> Cancel(Guid id, [FromBody] CancelRequestDto? dto) =>
        Ok(await _requestService.CancelAsync(id, dto ?? new CancelRequestDto(), _caller.Current));

    /// <summary>Same as POST /{id}/cancel (kept for older clients).</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _requestService.CancelAsync(id, new CancelRequestDto(), _caller.Current);
        return Ok(new { message = "Request successfully marked as Cancelled." });
    }
}
