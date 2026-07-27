using Microsoft.EntityFrameworkCore;
using RotinaC.Data.Entities;

namespace RotinaC.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<JobDefinition> Jobs => Set<JobDefinition>();
    public DbSet<JobExecutionLog> ExecutionLogs => Set<JobExecutionLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<JobDefinition>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.EndpointUrl).HasMaxLength(2000).IsRequired();
            entity.Property(x => x.HttpMethod).HasMaxLength(16).IsRequired();
            entity.Property(x => x.AuthCredentials).HasMaxLength(4000);
            entity.Property(x => x.ScheduleType).HasMaxLength(20).IsRequired();
            entity.Property(x => x.TimeZoneId).HasMaxLength(80).IsRequired();
            entity.Property(x => x.ScheduleSummary).HasMaxLength(200);
            entity.Property(x => x.CronExpression).HasMaxLength(120);
            entity.HasIndex(x => x.Name);
        });

        modelBuilder.Entity<JobExecutionLog>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ErrorMessage).HasMaxLength(2000);
            entity.Property(x => x.ResponsePreview).HasMaxLength(1000);
            entity.HasOne(x => x.Job)
                .WithMany(x => x.ExecutionLogs)
                .HasForeignKey(x => x.JobId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.JobId, x.StartedAt });
        });
    }
}
