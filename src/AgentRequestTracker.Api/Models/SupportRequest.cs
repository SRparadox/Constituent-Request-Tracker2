namespace AgentRequestTracker.Api.Models;

public enum RequestCategory
{
    SalesforceAccess,
    PolicyException,
    ClaimsSupport,
    ItHardware,
    TrainingRequest,
    Other
}

public enum RequestPriority
{
    Low,
    Medium,
    High,
    Urgent
}

public enum RequestStatus
{
    New,
    InProgress,
    OnHold,
    Resolved,
    Closed
}

public class SupportRequest
{
    public int Id { get; set; }

    public string AgentName { get; set; } = string.Empty;

    public string CountyOffice { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public RequestCategory Category { get; set; }

    public RequestPriority Priority { get; set; }

    public RequestStatus Status { get; set; } = RequestStatus.New;

    public string? AssignedTo { get; set; }

    public string? ResolutionNotes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
