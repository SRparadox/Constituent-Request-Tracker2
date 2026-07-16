using Microsoft.EntityFrameworkCore;
using AgentRequestTracker.Api.Models;

namespace AgentRequestTracker.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<SupportRequest> SupportRequests => Set<SupportRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SupportRequest>(entity =>
        {
            entity.Property(r => r.AgentName).HasMaxLength(120).IsRequired();
            entity.Property(r => r.CountyOffice).HasMaxLength(120).IsRequired();
            entity.Property(r => r.Subject).HasMaxLength(200).IsRequired();
            entity.Property(r => r.Description).HasMaxLength(4000).IsRequired();
            entity.Property(r => r.AssignedTo).HasMaxLength(120);
            entity.Property(r => r.ResolutionNotes).HasMaxLength(4000);
            entity.HasIndex(r => r.Status);
            entity.HasIndex(r => r.Category);
        });
    }
}
