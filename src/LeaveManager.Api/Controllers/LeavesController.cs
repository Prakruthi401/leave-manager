using System.Security.Claims;
using LeaveManager.Dtos;
using LeaveManager.Models;
using LeaveManager.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LeaveManager.Controllers;

[ApiController]
[Authorize]
[Route("api/leaves")]
public class LeavesController : ControllerBase
{
    private readonly LeaveService _service;

    public LeavesController(LeaveService service) => _service = service;

    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Leave balance and request counts for the signed in user.</summary>
    [HttpGet("summary")]
    public async Task<ActionResult<SummaryDto>> Summary()
    {
        var s = await _service.SummaryAsync(UserId);
        return s == null ? NotFound() : Ok(s);
    }

    /// <summary>Requests made by the signed in user.</summary>
    [HttpGet("mine")]
    public async Task<ActionResult<List<LeaveDto>>> Mine() => Ok(await _service.ForUserAsync(UserId));

    /// <summary>Apply for leave.</summary>
    [HttpPost]
    public async Task<ActionResult<LeaveDto>> Create(CreateLeaveRequest req)
    {
        var (leave, error) = await _service.CreateAsync(UserId, req);
        if (error != null) return Problem(statusCode: 400, title: "Leave request rejected", detail: error);
        return Created($"/api/leaves/{leave!.Id}", leave);
    }

    /// <summary>Cancel one of your own requests.</summary>
    [HttpPost("{id:int}/cancel")]
    public async Task<ActionResult<LeaveDto>> Cancel(int id)
    {
        var (leave, error) = await _service.CancelAsync(id, UserId);
        if (error == "not_found") return NotFound();
        if (error != null) return Problem(statusCode: 409, title: "Cannot cancel", detail: error);
        return Ok(leave);
    }

    /// <summary>All requests, optionally filtered by status. Managers only.</summary>
    [HttpGet]
    [Authorize(Roles = nameof(Role.Manager))]
    public async Task<ActionResult<List<LeaveDto>>> All([FromQuery] LeaveStatus? status)
        => Ok(await _service.AllAsync(status));

    /// <summary>Approve or reject a pending request. Managers only.</summary>
    [HttpPost("{id:int}/review")]
    [Authorize(Roles = nameof(Role.Manager))]
    public async Task<ActionResult<LeaveDto>> Review(int id, ReviewLeaveRequest req)
    {
        var (leave, error) = await _service.ReviewAsync(id, UserId, req);
        if (error == "not_found") return NotFound();
        if (error != null) return Problem(statusCode: 409, title: "Cannot review", detail: error);
        return Ok(leave);
    }
}
