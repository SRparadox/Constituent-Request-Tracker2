using System.ComponentModel.DataAnnotations;
using AgentRequestTracker.Api.Models;

namespace AgentRequestTracker.Api.DTOs;

public class SupportRequestResponse
{
    public int Id { get; set; }
    public string AgentName { get; set; } = string.Empty;
    public string CountyOffice { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public RequestCategory Category { get; set; }
    public RequestPriority Priority { get; set; }
    public RequestStatus Status { get; set; }
    public string? AssignedTo { get; set; }
    public string? ResolutionNotes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public static SupportRequestResponse FromEntity(SupportRequest r) => new()
    {
        Id = r.Id,
        AgentName = r.AgentName,
        CountyOffice = r.CountyOffice,
        Subject = r.Subject,
        Description = r.Description,
        Category = r.Category,
        Priority = r.Priority,
        Status = r.Status,
        AssignedTo = r.AssignedTo,
        ResolutionNotes = r.ResolutionNotes,
        CreatedAt = r.CreatedAt,
        UpdatedAt = r.UpdatedAt
    };
}

public class CreateSupportRequestDto
{
    [Required, MaxLength(120)]
    public string AgentName { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string CountyOffice { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Subject { get; set; } = string.Empty;

    [Required, MaxLength(4000)]
    public string Description { get; set; } = string.Empty;

    public RequestCategory Category { get; set; }

    public RequestPriority Priority { get; set; } = RequestPriority.Medium;
}

public class UpdateSupportRequestDto
{
    [Required, MaxLength(120)]
    public string AgentName { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string CountyOffice { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Subject { get; set; } = string.Empty;

    [Required, MaxLength(4000)]
    public string Description { get; set; } = string.Empty;

    public RequestCategory Category { get; set; }

    public RequestPriority Priority { get; set; }

    public RequestStatus Status { get; set; }

    [MaxLength(120)]
    public string? AssignedTo { get; set; }

    [MaxLength(4000)]
    public string? ResolutionNotes { get; set; }
}

public class UpdateStatusDto
{
    [Required]
    public RequestStatus Status { get; set; }

    [MaxLength(4000)]
    public string? ResolutionNotes { get; set; }
}

public class StatsResponse
{
    public int Total { get; set; }
    public Dictionary<string, int> ByStatus { get; set; } = new();
    public Dictionary<string, int> ByCategory { get; set; } = new();
    public Dictionary<string, int> ByPriority { get; set; } = new();
}
