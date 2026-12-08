using ApprovalSystem.Api.Security;
using ApprovalSystem.Application.DTOs.Approvals;
using ApprovalSystem.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApprovalSystem.Api.Controllers;

/// <summary>
/// Approver actions on the current level of a request. The acting approver is always the authenticated user.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class ApprovalController : ControllerBase
{
    private readonly IApprovalService _approvalService;
    private readonly ICallerAccessor _caller;

    public ApprovalController(IApprovalService approvalService, ICallerAccessor caller)
    {
        _approvalService = approvalService;
        _caller = caller;
    }

    /// <summary>Approve the current level.</summary>
    /// <remarks>
    /// Moves the request to the next level (assigning an eligible approver) or, at the last level, marks it Approved.
    /// Fails with 403 if you are the requester or not the assignee of the current level, 422 if the request is not
    /// awaiting approval or the next level has no eligible approver (nothing is saved), and 409 if
    /// <c>rowVersion</c> is stale or another approver acted at the same moment.
    /// </remarks>
    [HttpPost("approve")]
    [ProducesResponseType(typeof(ApprovalActionResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApprovalActionResultDto>> Approve(ApproveRequestDto dto) =>
        Ok(await _approvalService.ApproveAsync(dto, _caller.Current));

    /// <summary>Reject the request at the current level (final).</summary>
    /// <remarks>A reason is required and is sent to the requester.</remarks>
    [HttpPost("reject")]
    [ProducesResponseType(typeof(ApprovalActionResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApprovalActionResultDto>> Reject(RejectRequestDto dto) =>
        Ok(await _approvalService.RejectAsync(dto, _caller.Current));

    /// <summary>Escalate the current level to a higher authority.</summary>
    /// <remarks>
    /// The level is handed to a holder of the level's escalation role or, if none is configured, the next level's role.
    /// You are excluded from the new assignment. The request status becomes Escalated until that authority acts.
    /// </remarks>
    [HttpPost("escalate")]
    [ProducesResponseType(typeof(ApprovalActionResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApprovalActionResultDto>> Escalate(EscalateRequestDto dto) =>
        Ok(await _approvalService.EscalateAsync(dto, _caller.Current));

    /// <summary>Return the request to the requester for revision.</summary>
    /// <remarks>
    /// Status becomes ReturnedForRevision. The requester edits it with PUT /api/Request/{id} and resubmits with
    /// POST /api/Request/{id}/submit, which restarts approval from level 1 in a new cycle.
    /// </remarks>
    [HttpPost("return")]
    [ProducesResponseType(typeof(ApprovalActionResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApprovalActionResultDto>> Return(ReturnRequestDto dto) =>
        Ok(await _approvalService.ReturnAsync(dto, _caller.Current));

    /// <summary>Administrator: reassign the current level to another eligible approver.</summary>
    /// <remarks>
    /// Used for leave, absence or role changes. The new approver must hold the level's role, be active, and not be the
    /// requester or an earlier approver of this request. Administrators cannot reassign to themselves.
    /// </remarks>
    [HttpPost("reassign")]
    [Authorize(Policy = Policies.Admin)]
    [ProducesResponseType(typeof(ApprovalActionResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApprovalActionResultDto>> Reassign(ReassignStepDto dto) =>
        Ok(await _approvalService.ReassignAsync(dto, _caller.Current));

    /// <summary>My approval queue: steps assigned to the signed-in user and waiting for action.</summary>
    [HttpGet("pending")]
    [ProducesResponseType(typeof(List<PendingApprovalDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<PendingApprovalDto>>> GetMyPending()
    {
        var caller = _caller.Current;
        return Ok(await _approvalService.GetPendingApprovalsAsync(caller.UserId, caller));
    }

    /// <summary>Approval queue of a specific user (yourself, or anyone if you are an administrator).</summary>
    [HttpGet("pending/{approverId:guid}")]
    [ProducesResponseType(typeof(List<PendingApprovalDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<PendingApprovalDto>>> GetPending(Guid approverId) =>
        Ok(await _approvalService.GetPendingApprovalsAsync(approverId, _caller.Current));
}
