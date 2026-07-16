using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AgentRequestTracker.Api.Data;
using AgentRequestTracker.Api.DTOs;
using AgentRequestTracker.Api.Models;

namespace AgentRequestTracker.Api.Controllers;

[ApiController]
[Route("api/requests")]
public class RequestsController : ControllerBase
{
    private readonly AppDbContext _db;

    public RequestsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<SupportRequestResponse>>> GetAll(
        [FromQuery] RequestStatus? status,
        [FromQuery] RequestCategory? category,
        [FromQuery] RequestPriority? priority,
        [FromQuery] string? search)
    {
        var query = _db.SupportRequests.AsQueryable();

        if (status.HasValue) query = query.Where(r => r.Status == status.Value);
        if (category.HasValue) query = query.Where(r => r.Category == category.Value);
        if (priority.HasValue) query = query.Where(r => r.Priority == priority.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(r =>
                EF.Functions.Like(r.Subject, $"%{term}%") ||
                EF.Functions.Like(r.AgentName, $"%{term}%") ||
                EF.Functions.Like(r.CountyOffice, $"%{term}%"));
        }

        var results = await query
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => SupportRequestResponse.FromEntity(r))
            .ToListAsync();

        return Ok(results);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SupportRequestResponse>> GetById(int id)
    {
        var entity = await _db.SupportRequests.FindAsync(id);
        if (entity is null) return NotFound();
        return Ok(SupportRequestResponse.FromEntity(entity));
    }

    [HttpGet("stats")]
    public async Task<ActionResult<StatsResponse>> GetStats()
    {
        var all = await _db.SupportRequests.ToListAsync();
        var stats = new StatsResponse
        {
            Total = all.Count,
            ByStatus = all.GroupBy(r => r.Status.ToString()).ToDictionary(g => g.Key, g => g.Count()),
            ByCategory = all.GroupBy(r => r.Category.ToString()).ToDictionary(g => g.Key, g => g.Count()),
            ByPriority = all.GroupBy(r => r.Priority.ToString()).ToDictionary(g => g.Key, g => g.Count())
        };
        return Ok(stats);
    }

    [HttpPost]
    public async Task<ActionResult<SupportRequestResponse>> Create(CreateSupportRequestDto dto)
    {
        var entity = new SupportRequest
        {
            AgentName = dto.AgentName,
            CountyOffice = dto.CountyOffice,
            Subject = dto.Subject,
            Description = dto.Description,
            Category = dto.Category,
            Priority = dto.Priority,
            Status = RequestStatus.New,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.SupportRequests.Add(entity);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, SupportRequestResponse.FromEntity(entity));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<SupportRequestResponse>> Update(int id, UpdateSupportRequestDto dto)
    {
        var entity = await _db.SupportRequests.FindAsync(id);
        if (entity is null) return NotFound();

        entity.AgentName = dto.AgentName;
        entity.CountyOffice = dto.CountyOffice;
        entity.Subject = dto.Subject;
        entity.Description = dto.Description;
        entity.Category = dto.Category;
        entity.Priority = dto.Priority;
        entity.Status = dto.Status;
        entity.AssignedTo = dto.AssignedTo;
        entity.ResolutionNotes = dto.ResolutionNotes;
        entity.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(SupportRequestResponse.FromEntity(entity));
    }

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<SupportRequestResponse>> UpdateStatus(int id, UpdateStatusDto dto)
    {
        var entity = await _db.SupportRequests.FindAsync(id);
        if (entity is null) return NotFound();

        entity.Status = dto.Status;
        if (dto.ResolutionNotes is not null) entity.ResolutionNotes = dto.ResolutionNotes;
        entity.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(SupportRequestResponse.FromEntity(entity));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await _db.SupportRequests.FindAsync(id);
        if (entity is null) return NotFound();

        _db.SupportRequests.Remove(entity);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
