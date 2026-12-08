using ApprovalSystem.Api.Security;
using ApprovalSystem.Application.DTOs.Approvals;
using ApprovalSystem.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApprovalSystem.Api.Controllers;

/// <summary>
/// Legacy aliases of /api/Approval/approve|reject|escalate, kept for older clients.
/// They run the same rules as /api/Approval. New clients should use /api/Approval.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
public class WorkflowController : ControllerBase
{
    private readonly IApprovalService _approvalService;
    private readonly ICallerAccessor _caller;

    public WorkflowController(IApprovalService approvalService, ICallerAccessor caller)
    {
        _approvalService = approvalService;
        _caller = caller;
    }

    /// <summary>Deprecated alias of POST /api/Approval/approve.</summary>
    [HttpPost("approve")]
    [Obsolete("Use POST /api/Approval/approve")]
    public async Task<ActionResult<ApprovalActionResultDto>> Approve(ApproveRequestDto dto) =>
        Ok(await _approvalService.ApproveAsync(dto, _caller.Current));

    /// <summary>Deprecated alias of POST /api/Approval/reject.</summary>
    [HttpPost("reject")]
    [Obsolete("Use POST /api/Approval/reject")]
    public async Task<ActionResult<ApprovalActionResultDto>> Reject(RejectRequestDto dto) =>
        Ok(await _approvalService.RejectAsync(dto, _caller.Current));

    /// <summary>Deprecated alias of POST /api/Approval/escalate.</summary>
    [HttpPost("escalate")]
    [Obsolete("Use POST /api/Approval/escalate")]
    public async Task<ActionResult<ApprovalActionResultDto>> Escalate(EscalateRequestDto dto) =>
        Ok(await _approvalService.EscalateAsync(dto, _caller.Current));
}
