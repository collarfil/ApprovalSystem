using ApprovalSystem.Application.DTOs.FileUploads;
using ApprovalSystem.Application.Interfaces;
using ApprovalSystem.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApprovalSystem.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FileUploadController : ControllerBase
{
    private readonly IFileUploadService _service;
    private readonly ICallerAccessor _caller;

    public FileUploadController(
        IFileUploadService service,
        ICallerAccessor caller)
    {
        _service = service;
        _caller = caller;
    }

    /// <summary>Record file metadata. The uploader is the signed-in user; uploadedBy in the body is ignored.</summary>
    [HttpPost]
    public async Task<IActionResult> Create(
        CreateFileUploadDto dto)
    {
        dto.UploadedBy = _caller.Current.UserId;

        var result =
            await _service.CreateAsync(dto);

        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var result =
            await _service.GetAllAsync();

        return Ok(result);
    }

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

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(
        Guid id)
    {
        await _service.DeleteAsync(id);

        return NoContent();
    }
}