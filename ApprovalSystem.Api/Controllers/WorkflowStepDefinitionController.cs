using ApprovalSystem.Api.Security;
using ApprovalSystem.Application.DTOs.WorkflowStepDefinitions;
using ApprovalSystem.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApprovalSystem.Api.Controllers;

/// <summary>Approval levels of a workflow. Levels run strictly in ascending StepOrder. Writes require Admin.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
public class WorkflowStepDefinitionController : ControllerBase
{
    private readonly IWorkflowStepDefinitionService _service;

    public WorkflowStepDefinitionController(IWorkflowStepDefinitionService service) => _service = service;

    /// <summary>Add an approval level (Admin).</summary>
    /// <remarks>StepOrder must be unique among the workflow's active levels; role and escalation role must exist.</remarks>
    [HttpPost]
    [Authorize(Policy = Policies.Admin)]
    [ProducesResponseType(typeof(WorkflowStepDefinitionResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(CreateWorkflowStepDefinitionDto dto) => Ok(await _service.CreateAsync(dto));

    /// <summary>List all levels of all workflows.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<WorkflowStepDefinitionResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetAllAsync());

    /// <summary>Get one level.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(WorkflowStepDefinitionResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _service.GetByIdAsync(id);
        return result == null ? NotFound() : Ok(result);
    }

    /// <summary>Update a level (Admin). Affects levels assigned after the change; existing assignments stay.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.Admin)]
    [ProducesResponseType(typeof(WorkflowStepDefinitionResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(Guid id, UpdateWorkflowStepDefinitionDto dto) => Ok(await _service.UpdateAsync(id, dto));

    /// <summary>Deactivate a level (Admin).</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Policies.Admin)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _service.DeleteAsync(id);
        return Ok(new { message = "Workflow step deleted" });
    }
}
