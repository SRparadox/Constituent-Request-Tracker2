using AgentRequestTracker.Api.Models;

namespace AgentRequestTracker.Api.Data;

public static class SeedData
{
    public static void EnsureSeeded(AppDbContext db)
    {
        if (db.SupportRequests.Any()) return;

        var now = DateTime.UtcNow;

        db.SupportRequests.AddRange(
            new SupportRequest
            {
                AgentName = "Maria Alvarez",
                CountyOffice = "Wake County",
                Subject = "Cannot access Agent Salesforce dashboard",
                Description = "Login succeeds but the dashboard shows a blank screen after the last platform update.",
                Category = RequestCategory.SalesforceAccess,
                Priority = RequestPriority.High,
                Status = RequestStatus.InProgress,
                AssignedTo = "IT Help Desk",
                CreatedAt = now.AddDays(-4),
                UpdatedAt = now.AddDays(-1)
            },
            new SupportRequest
            {
                AgentName = "James Whitfield",
                CountyOffice = "Guilford County",
                Subject = "Policy exception request for storm-damage claim #48213",
                Description = "Requesting an underwriting exception to reopen a claim window for a policyholder affected by flooding.",
                Category = RequestCategory.PolicyException,
                Priority = RequestPriority.Urgent,
                Status = RequestStatus.New,
                CreatedAt = now.AddDays(-1),
                UpdatedAt = now.AddDays(-1)
            },
            new SupportRequest
            {
                AgentName = "Denise Coats",
                CountyOffice = "Buncombe County",
                Subject = "New laptop request for onboarding agent",
                Description = "New hire starting next Monday needs a provisioned laptop with the Agent Salesforce client installed.",
                Category = RequestCategory.ItHardware,
                Priority = RequestPriority.Medium,
                Status = RequestStatus.OnHold,
                AssignedTo = "IT Help Desk",
                CreatedAt = now.AddDays(-6),
                UpdatedAt = now.AddDays(-2)
            },
            new SupportRequest
            {
                AgentName = "Ronald Pate",
                CountyOffice = "Pitt County",
                Subject = "Refresher training on new claims workflow",
                Description = "Requesting a walkthrough session on the updated claims intake workflow rolled out this quarter.",
                Category = RequestCategory.TrainingRequest,
                Priority = RequestPriority.Low,
                Status = RequestStatus.Resolved,
                AssignedTo = "Training Team",
                ResolutionNotes = "Scheduled and completed a 1:1 walkthrough session.",
                CreatedAt = now.AddDays(-10),
                UpdatedAt = now.AddDays(-8)
            },
            new SupportRequest
            {
                AgentName = "Angela Ferris",
                CountyOffice = "Mecklenburg County",
                Subject = "Claims support: duplicate claim entries",
                Description = "Two duplicate claim records appear to have been created for the same incident; need help merging them.",
                Category = RequestCategory.ClaimsSupport,
                Priority = RequestPriority.Medium,
                Status = RequestStatus.Closed,
                AssignedTo = "Claims Systems Team",
                ResolutionNotes = "Duplicate record removed and claim history merged.",
                CreatedAt = now.AddDays(-15),
                UpdatedAt = now.AddDays(-12)
            },
            new SupportRequest
            {
                AgentName = "Trevor Boone",
                CountyOffice = "New Hanover County",
                Subject = "Salesforce mobile app crashes on photo upload",
                Description = "The mobile app crashes when attaching more than three photos to a claim inspection note.",
                Category = RequestCategory.SalesforceAccess,
                Priority = RequestPriority.High,
                Status = RequestStatus.New,
                CreatedAt = now.AddHours(-6),
                UpdatedAt = now.AddHours(-6)
            }
        );

        db.SaveChanges();
    }
}
