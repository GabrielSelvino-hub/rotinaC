using Microsoft.EntityFrameworkCore;
using RotinaC.Data;
using RotinaC.Data.Entities;
using RotinaC.Services;

namespace RotinaC.Endpoints;

public static class JobsEndpoints
{
    private static readonly HashSet<string> AllowedMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        "GET", "POST", "PUT", "PATCH", "DELETE", "HEAD", "OPTIONS"
    };

    public static RouteGroupBuilder MapJobsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/jobs");

        group.MapGet("/", ListJobs);
        group.MapGet("/{id:guid}", GetJob);
        group.MapPost("/", CreateJob);
        group.MapPut("/{id:guid}", UpdateJob);
        group.MapDelete("/{id:guid}", DeleteJob);
        group.MapPost("/{id:guid}/run", RunJob);
        group.MapPatch("/{id:guid}/toggle", ToggleJob);
        group.MapGet("/{id:guid}/logs", GetLogs);

        return group;
    }

    private static async Task<IResult> ListJobs(AppDbContext db)
    {
        var jobs = await db.Jobs
            .AsNoTracking()
            .OrderByDescending(j => j.CreatedAt)
            .ToListAsync();

        return Results.Ok(jobs.Select(j => j.ToResponse()));
    }

    private static async Task<IResult> GetJob(Guid id, AppDbContext db)
    {
        var job = await db.Jobs.AsNoTracking().FirstOrDefaultAsync(j => j.Id == id);
        return job is null ? Results.NotFound() : Results.Ok(job.ToResponse());
    }

    private static async Task<IResult> CreateJob(
        CreateJobRequest request,
        AppDbContext db,
        JobSchedulerService scheduler,
        CredentialProtector protector)
    {
        var basicError = ValidateBasics(request.Name, request.EndpointUrl, request.HttpMethod);
        if (basicError is not null)
            return Results.BadRequest(new { error = basicError });

        ResolvedSchedule schedule;
        try
        {
            schedule = ScheduleComposer.Compose(new SimpleScheduleInput(
                request.ScheduleType,
                request.ScheduleTime,
                request.ScheduleDayOfWeek,
                request.ScheduleIntervalDays,
                request.ScheduleStartDate));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }

        var now = DateTime.UtcNow;
        var job = new JobDefinition
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            EndpointUrl = request.EndpointUrl.Trim(),
            HttpMethod = request.HttpMethod.Trim().ToUpperInvariant(),
            AuthType = request.AuthType,
            AuthCredentials = protector.Protect(request.AuthCredentials),
            ScheduleType = schedule.Type,
            ScheduleDayOfWeek = schedule.DayOfWeek,
            ScheduleIntervalDays = schedule.IntervalDays,
            ScheduleTime = schedule.TimeOfDay,
            ScheduleStartLocal = schedule.StartLocal,
            TimeZoneId = schedule.TimeZoneId,
            ScheduleSummary = schedule.Summary,
            CronExpression = schedule.CronExpression,
            OneShotAt = schedule.OneShotUtc,
            IsActive = request.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        };

        db.Jobs.Add(job);
        await scheduler.ScheduleAsync(job);
        await db.SaveChangesAsync();

        return Results.Created($"/api/jobs/{job.Id}", job.ToResponse());
    }

    private static async Task<IResult> UpdateJob(
        Guid id,
        UpdateJobRequest request,
        AppDbContext db,
        JobSchedulerService scheduler,
        CredentialProtector protector)
    {
        var basicError = ValidateBasics(request.Name, request.EndpointUrl, request.HttpMethod);
        if (basicError is not null)
            return Results.BadRequest(new { error = basicError });

        ResolvedSchedule schedule;
        try
        {
            schedule = ScheduleComposer.Compose(new SimpleScheduleInput(
                request.ScheduleType,
                request.ScheduleTime,
                request.ScheduleDayOfWeek,
                request.ScheduleIntervalDays,
                request.ScheduleStartDate));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }

        var job = await db.Jobs.FirstOrDefaultAsync(j => j.Id == id);
        if (job is null)
            return Results.NotFound();

        job.Name = request.Name.Trim();
        job.EndpointUrl = request.EndpointUrl.Trim();
        job.HttpMethod = request.HttpMethod.Trim().ToUpperInvariant();
        job.AuthType = request.AuthType;
        job.ScheduleType = schedule.Type;
        job.ScheduleDayOfWeek = schedule.DayOfWeek;
        job.ScheduleIntervalDays = schedule.IntervalDays;
        job.ScheduleTime = schedule.TimeOfDay;
        job.ScheduleStartLocal = schedule.StartLocal;
        job.TimeZoneId = schedule.TimeZoneId;
        job.ScheduleSummary = schedule.Summary;
        job.CronExpression = schedule.CronExpression;
        job.OneShotAt = schedule.OneShotUtc;
        job.IsActive = request.IsActive;
        job.UpdatedAt = DateTime.UtcNow;

        if (!string.IsNullOrWhiteSpace(request.AuthCredentials))
            job.AuthCredentials = protector.Protect(request.AuthCredentials);
        else if (request.AuthType == AuthType.None)
            job.AuthCredentials = null;

        await scheduler.RescheduleAsync(job);
        await db.SaveChangesAsync();

        return Results.Ok(job.ToResponse());
    }

    private static async Task<IResult> DeleteJob(Guid id, AppDbContext db, JobSchedulerService scheduler)
    {
        var job = await db.Jobs.FirstOrDefaultAsync(j => j.Id == id);
        if (job is null)
            return Results.NotFound();

        await scheduler.DeleteAsync(id);
        db.Jobs.Remove(job);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> RunJob(Guid id, AppDbContext db, JobSchedulerService scheduler)
    {
        var exists = await db.Jobs.AnyAsync(j => j.Id == id);
        if (!exists)
            return Results.NotFound();

        await scheduler.TriggerNowAsync(id);
        return Results.Accepted($"/api/jobs/{id}/logs");
    }

    private static async Task<IResult> ToggleJob(Guid id, AppDbContext db, JobSchedulerService scheduler)
    {
        var job = await db.Jobs.FirstOrDefaultAsync(j => j.Id == id);
        if (job is null)
            return Results.NotFound();

        job.IsActive = !job.IsActive;
        job.UpdatedAt = DateTime.UtcNow;

        if (job.IsActive)
        {
            await scheduler.ResumeAsync(id);
            job.NextRunTime = await scheduler.GetNextRunTimeAsync(id);
        }
        else
        {
            await scheduler.PauseAsync(id);
        }

        await db.SaveChangesAsync();
        return Results.Ok(job.ToResponse());
    }

    private static async Task<IResult> GetLogs(Guid id, AppDbContext db, int take = 50)
    {
        take = Math.Clamp(take, 1, 200);
        var exists = await db.Jobs.AnyAsync(j => j.Id == id);
        if (!exists)
            return Results.NotFound();

        var logs = await db.ExecutionLogs
            .AsNoTracking()
            .Where(l => l.JobId == id)
            .OrderByDescending(l => l.StartedAt)
            .Take(take)
            .ToListAsync();

        return Results.Ok(logs.Select(l => l.ToResponse()));
    }

    private static string? ValidateBasics(string name, string url, string method)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "Name é obrigatório.";

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            return "EndpointUrl deve ser uma URL HTTP/HTTPS absoluta.";

        if (string.IsNullOrWhiteSpace(method) || !AllowedMethods.Contains(method))
            return $"HttpMethod inválido. Use: {string.Join(", ", AllowedMethods)}.";

        return null;
    }
}
