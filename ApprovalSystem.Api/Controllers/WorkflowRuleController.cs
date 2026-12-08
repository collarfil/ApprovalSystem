using ApprovalSystem.Api.Security;
using ApprovalSystem.Application.DTOs.WorkflowRules;
using ApprovalSystem.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApprovalSystem.Api.Controllers;

/// <summary>
/// Amount-based routing rules. A matching rule assigns a level to its target role instead of the level's default role.
/// Level-specific rules win over workflow-wide rules; the highest threshold is tested first. Writes require Admin.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
public class WorkflowRuleController : ControllerBase
{
    private readonly IWorkflowRuleService _service;

    public WorkflowRuleController(IWorkflowRuleService service) => _service = service;

    /// <summary>Create a routing rule (Admin).</summary>
    [HttpPost]
    [Authorize(Policy = Policies.Admin)]
    [ProducesResponseType(typeof(WorkflowRuleResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(CreateWorkflowRuleDto dto) => Ok(await _service.CreateAsync(dto));

    /// <summary>List routing rules.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<WorkflowRuleResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetAllAsync());

    /// <summary>Get one routing rule.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(WorkflowRuleResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _service.GetByIdAsync(id);
        return result == null ? NotFound() : Ok(result);
    }

    /// <summary>Update a routing rule (Admin).</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.Admin)]
    [ProducesResponseType(typeof(WorkflowRuleResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(Guid id, UpdateWorkflowRuleDto dto) => Ok(await _service.UpdateAsync(id, dto));

    /// <summary>Deactivate a routing rule (Admin).</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Policies.Admin)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _service.DeleteAsync(id);
        return Ok(new { message = "Workflow rule deleted" });
    }
}
