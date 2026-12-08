using ApprovalSystem.Api.Security;
using ApprovalSystem.Application.DTOs.Notifications;
using ApprovalSystem.Application.Interfaces;
using ApprovalSystem.Core.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApprovalSystem.Api.Controllers;

/// <summary>In-app notifications. Users can read and change only their own; administrators can access all.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
public class NotificationController : ControllerBase
{
    private readonly INotificationService _service;
    private readonly ICallerAccessor _caller;

    public NotificationController(INotificationService service, ICallerAccessor caller)
    {
        _service = service;
        _caller = caller;
    }

    /// <summary>Send a manual notification (Admin).</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpPost]
    public async Task<IActionResult> Create(CreateNotificationDto dto) => Ok(await _service.CreateAsync(dto));

    /// <summary>List all notifications (Admin).</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetAllAsync());

    /// <summary>My notifications, newest first.</summary>
    [HttpGet("me")]
    public async Task<IActionResult> GetMine() => Ok(await _service.GetByUserIdAsync(_caller.Current.UserId));

    /// <summary>My unread notifications.</summary>
    [HttpGet("me/unread")]
    public async Task<IActionResult> GetMyUnread() => Ok(await _service.GetUnreadByUserIdAsync(_caller.Current.UserId));

    /// <summary>My unread notification count.</summary>
    [HttpGet("me/count")]
    public async Task<IActionResult> GetMyUnreadCount() => Ok(await _service.GetUnreadCountAsync(_caller.Current.UserId));

    /// <summary>Get one notification (owner or Admin).</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _service.GetByIdAsync(id);
        if (result == null)
            return NotFound();

        EnsureSelfOrAdmin(result.UserId);
        return Ok(result);
    }

    /// <summary>Notifications of a user (yourself, or anyone if Admin).</summary>
    [HttpGet("user/{userId:guid}")]
    public async Task<IActionResult> GetByUser(Guid userId)
    {
        EnsureSelfOrAdmin(userId);
        return Ok(await _service.GetByUserIdAsync(userId));
    }

    /// <summary>Unread notifications of a user (yourself, or anyone if Admin).</summary>
    [HttpGet("user/{userId:guid}/unread")]
    public async Task<IActionResult> GetUnread(Guid userId)
    {
        EnsureSelfOrAdmin(userId);
        return Ok(await _service.GetUnreadByUserIdAsync(userId));
    }

    /// <summary>Unread count of a user (yourself, or anyone if Admin).</summary>
    [HttpGet("user/{userId:guid}/count")]
    public async Task<IActionResult> GetUnreadCount(Guid userId)
    {
        EnsureSelfOrAdmin(userId);
        return Ok(await _service.GetUnreadCountAsync(userId));
    }

    /// <summary>Mark a notification as read (owner or Admin).</summary>
    [HttpPatch("{id:guid}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id)
    {
        await EnsureOwnsAsync(id);
        await _service.MarkAsReadAsync(id);
        return NoContent();
    }

    /// <summary>Delete a notification (owner or Admin).</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await EnsureOwnsAsync(id);
        await _service.DeleteAsync(id);
        return NoContent();
    }

    private void EnsureSelfOrAdmin(Guid userId)
    {
        var caller = _caller.Current;
        if (userId != caller.UserId && !caller.IsAdmin)
            throw new ForbiddenException("You can only access your own notifications.");
    }

    private async Task EnsureOwnsAsync(Guid notificationId)
    {
        var notification = await _service.GetByIdAsync(notificationId)
            ?? throw new NotFoundException("Notification not found.");
        EnsureSelfOrAdmin(notification.UserId);
    }
}
