using ApprovalSystem.Application.DTOs.AuditLogs;
using ApprovalSystem.Application.Interfaces;
using ApprovalSystem.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApprovalSystem.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AuditLogController : ControllerBase
{
    private readonly IAuditLogService _service;

    public AuditLogController(
        IAuditLogService service)
    {
        _service = service;
    }

    /// <summary>Write a manual audit entry (Admin). The engine writes its own entries automatically.</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpPost]
    public async Task<IActionResult> Create(
        CreateAuditLogDto dto)
    {
        var result =
            await _service.CreateAsync(dto);

        return Ok(result);
    }

    /// <summary>List all audit entries (Admin). Request-level history is on GET /api/Request/{id}.</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var result =
            await _service.GetAllAsync();

        return Ok(result);
    }

    /// <summary>Get one audit entry (Admin).</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(
        Guid id)
    {
        var result =
            await _service.GetByIdAsync(id);

        if (result == null)
            return NotFound();

        return Ok(result);
    }
}