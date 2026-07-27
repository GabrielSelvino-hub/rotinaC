using RotinaC.Data.Entities;
using RotinaC.Services;

namespace RotinaC.Endpoints;

public record CreateJobRequest(
    string Name,
    string EndpointUrl,
    string HttpMethod,
    AuthType AuthType,
    string? AuthCredentials,
    string ScheduleType,
    string ScheduleTime,
    int? ScheduleDayOfWeek,
    int? ScheduleIntervalDays,
    DateTime? ScheduleStartDate,
    bool IsActive = true);

public record UpdateJobRequest(
    string Name,
    string EndpointUrl,
    string HttpMethod,
    AuthType AuthType,
    string? AuthCredentials,
    string ScheduleType,
    string ScheduleTime,
    int? ScheduleDayOfWeek,
    int? ScheduleIntervalDays,
    DateTime? ScheduleStartDate,
    bool IsActive);

public record JobResponse(
    Guid Id,
    string Name,
    string EndpointUrl,
    string HttpMethod,
    AuthType AuthType,
    bool HasCredentials,
    string ScheduleType,
    string? ScheduleSummary,
    string ScheduleTime,
    int? ScheduleDayOfWeek,
    int? ScheduleIntervalDays,
    DateTime? ScheduleStartLocal,
    string TimeZoneId,
    string? CronExpression,
    DateTime? OneShotAt,
    DateTime? NextRunTime,
    string? NextRunLocal,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public record JobLogResponse(
    Guid Id,
    Guid JobId,
    DateTime StartedAt,
    DateTime FinishedAt,
    int? StatusCode,
    bool Success,
    string? ErrorMessage,
    string? ResponsePreview);

public static class JobMappings
{
    public static JobResponse ToResponse(this JobDefinition job) => new(
        job.Id,
        job.Name,
        job.EndpointUrl,
        job.HttpMethod,
        job.AuthType,
        !string.IsNullOrEmpty(job.AuthCredentials),
        job.ScheduleType,
        job.ScheduleSummary,
        ScheduleComposerFormat(job.ScheduleTime),
        job.ScheduleDayOfWeek,
        job.ScheduleIntervalDays,
        job.ScheduleStartLocal,
        job.TimeZoneId,
        job.CronExpression,
        job.OneShotAt,
        job.NextRunTime,
        Services.ScheduleComposer.FormatInTimeZone(job.NextRunTime, job.TimeZoneId),
        job.IsActive,
        job.CreatedAt,
        job.UpdatedAt);

    public static JobLogResponse ToResponse(this JobExecutionLog log) => new(
        log.Id,
        log.JobId,
        log.StartedAt,
        log.FinishedAt,
        log.StatusCode,
        log.Success,
        log.ErrorMessage,
        log.ResponsePreview);

    private static string ScheduleComposerFormat(TimeSpan time) =>
        ScheduleComposer.FormatTime(time);
}
