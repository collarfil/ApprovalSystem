using System.ComponentModel.DataAnnotations;
using ApprovalSystem.Api.Security;
using ApprovalSystem.Application.DTOs.Workflow;
using ApprovalSystem.Application.DTOs.WorkflowRules;
using ApprovalSystem.Application.DTOs.WorkflowStepDefinitions;
using ApprovalSystem.Application.Interfaces;
using ApprovalSystem.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApprovalSystem.Api.Controllers;

/// <summary>One-call workflow setup: definition, levels and routing rules in a single transaction (Admin).</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = Policies.Admin)]
[Produces("application/json")]
public class WorkflowSetupController : ControllerBase
{
    private readonly IWorkflowDefinitionService _definitions;
    private readonly IWorkflowStepDefinitionService _steps;
    private readonly IWorkflowRuleService _rules;
    private readonly IUnitOfWork _unitOfWork;

    public WorkflowSetupController(
        IWorkflowDefinitionService definitions,
        IWorkflowStepDefinitionService steps,
        IWorkflowRuleService rules,
        IUnitOfWork unitOfWork)
    {
        _definitions = definitions;
        _steps = steps;
        _rules = rules;
        _unitOfWork = unitOfWork;
    }

    /// <summary>Create a complete workflow template (Admin).</summary>
    /// <remarks>Every level and rule is validated; if any is invalid nothing is created.</remarks>
    [HttpPost("create-template")]
    [ProducesResponseType(typeof(WorkflowDefinitionResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CreateWorkflowTemplate([FromBody] CreateWorkflowTemplateDto dto)
    {
        var workflowId = await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var definition = await _definitions.CreateAsync(new CreateWorkflowDefinitionDto
            {
                Name = dto.Name,
                Description = dto.Description,
                Category = dto.Category
            });

            foreach (var step in dto.Steps.OrderBy(s => s.StepOrder))
            {
                await _steps.CreateAsync(new CreateWorkflowStepDefinitionDto
                {
                    WorkflowDefinitionId = definition.Id,
                    StepOrder = step.StepOrder,
                    StepName = step.StepName,
                    RoleId = step.RoleId,
                    EscalationRoleId = step.EscalationRoleId,
                    RequireSameDepartment = step.RequireSameDepartment
                });
            }

            foreach (var rule in dto.Rules)
            {
                await _rules.CreateAsync(new CreateWorkflowRuleDto
                {
                    WorkflowDefinitionId = definition.Id,
                    FieldName = rule.FieldName,
                    Operator = rule.Operator,
                    Value = rule.Value,
                    StepOrder = rule.StepOrder,
                    TargetRoleId = rule.TargetRoleId
                });
            }

            return definition.Id;
        });

        var result = await _definitions.GetByIdAsync(workflowId);
        return Ok(new
        {
            message = "Workflow template created successfully.",
            workflowDefinitionId = workflowId,
            workflow = result
        });
    }
}

public class CreateWorkflowTemplateDto
{
    /// <example>Purchase Requisition</example>
    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    /// <example>Purchase</example>
    [MaxLength(50)]
    public string Category { get; set; } = "General";

    [Required, MinLength(1)]
    public List<WorkflowStepDto> Steps { get; set; } = new();

    public List<WorkflowTemplateRuleDto> Rules { get; set; } = new();
}

public class WorkflowStepDto
{
    [Range(1, 100)]
    public int StepOrder { get; set; }

    [Required, MaxLength(100)]
    public string StepName { get; set; } = string.Empty;

    [Required]
    public Guid RoleId { get; set; }

    public Guid? EscalationRoleId { get; set; }

    public bool RequireSameDepartment { get; set; }
}

public class WorkflowTemplateRuleDto
{
    public string FieldName { get; set; } = "Amount";

    [Required]
    public string Operator { get; set; } = string.Empty;

    [Required]
    public string Value { get; set; } = string.Empty;

    public int? StepOrder { get; set; }

    [Required]
    public Guid TargetRoleId { get; set; }
}
