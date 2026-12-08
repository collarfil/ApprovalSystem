using ApprovalSystem.Api.Security;
using ApprovalSystem.Application.DTOs.Workflow;
using ApprovalSystem.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApprovalSystem.Api.Controllers;

/// <summary>Workflow templates (e.g. "Capital Expenditure", "Annual Leave", "Medical Referral"). Writes require Admin.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
public class WorkflowDefinitionController : ControllerBase
{
    private readonly IWorkflowDefinitionService _service;

    public WorkflowDefinitionController(IWorkflowDefinitionService service) => _service = service;

    /// <summary>Create a workflow definition (Admin).</summary>
    [HttpPost]
    [Authorize(Policy = Policies.Admin)]
    [ProducesResponseType(typeof(WorkflowDefinitionResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Create(CreateWorkflowDefinitionDto dto) => Ok(await _service.CreateAsync(dto));

    /// <summary>List workflow definitions.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<WorkflowDefinitionResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetAllAsync());

    /// <summary>Get a workflow definition with its active levels and routing rules.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(WorkflowDefinitionResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _service.GetByIdAsync(id);
        return result == null ? NotFound() : Ok(result);
    }

    /// <summary>Update name, description, category or active flag (Admin).</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.Admin)]
    [ProducesResponseType(typeof(WorkflowDefinitionResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid id, UpdateWorkflowDefinitionDto dto) => Ok(await _service.UpdateAsync(id, dto));

    /// <summary>Deactivate a workflow definition (Admin). In-flight requests continue.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Policies.Admin)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _service.DeleteAsync(id);
        return Ok(new { message = "Workflow definition deleted" });
    }
}
