using Quartz;
using RotinaC.Data.Entities;
using RotinaC.Jobs;

namespace RotinaC.Services;

public class JobSchedulerService(ISchedulerFactory schedulerFactory)
{
    public static readonly JobKey Group = new("http-triggers");

    public static JobKey GetJobKey(Guid jobId) => new($"job-{jobId}", Group.Name);
    public static TriggerKey GetTriggerKey(Guid jobId) => new($"trigger-{jobId}", Group.Name);

    public async Task ScheduleAsync(JobDefinition job, CancellationToken ct = default)
    {
        var scheduler = await schedulerFactory.GetScheduler(ct);
        var jobKey = GetJobKey(job.Id);
        var triggerKey = GetTriggerKey(job.Id);

        var quartzJob = JobBuilder.Create<HttpTriggerJob>()
            .WithIdentity(jobKey)
            .UsingJobData(HttpTriggerJob.JobIdKey, job.Id.ToString())
            .StoreDurably()
            .Build();

        ITrigger trigger = BuildTrigger(job, triggerKey);

        if (await scheduler.CheckExists(jobKey, ct))
        {
            await scheduler.DeleteJob(jobKey, ct);
        }

        await scheduler.ScheduleJob(quartzJob, trigger, ct);

        if (!job.IsActive)
            await scheduler.PauseJob(jobKey, ct);

        job.NextRunTime = trigger.GetNextFireTimeUtc()?.UtcDateTime;
    }

    public async Task RescheduleAsync(JobDefinition job, CancellationToken ct = default)
    {
        await ScheduleAsync(job, ct);
    }

    public async Task DeleteAsync(Guid jobId, CancellationToken ct = default)
    {
        var scheduler = await schedulerFactory.GetScheduler(ct);
        await scheduler.DeleteJob(GetJobKey(jobId), ct);
    }

    public async Task PauseAsync(Guid jobId, CancellationToken ct = default)
    {
        var scheduler = await schedulerFactory.GetScheduler(ct);
        await scheduler.PauseJob(GetJobKey(jobId), ct);
    }

    public async Task ResumeAsync(Guid jobId, CancellationToken ct = default)
    {
        var scheduler = await schedulerFactory.GetScheduler(ct);
        await scheduler.ResumeJob(GetJobKey(jobId), ct);
    }

    public async Task<DateTime?> GetNextRunTimeAsync(Guid jobId, CancellationToken ct = default)
    {
        var scheduler = await schedulerFactory.GetScheduler(ct);
        var trigger = await scheduler.GetTrigger(GetTriggerKey(jobId), ct);
        return trigger?.GetNextFireTimeUtc()?.UtcDateTime;
    }

    public async Task TriggerNowAsync(Guid jobId, CancellationToken ct = default)
    {
        var scheduler = await schedulerFactory.GetScheduler(ct);
        await scheduler.TriggerJob(GetJobKey(jobId), ct);
    }

    private static ITrigger BuildTrigger(JobDefinition job, TriggerKey triggerKey)
    {
        var builder = TriggerBuilder.Create()
            .WithIdentity(triggerKey)
            .ForJob(GetJobKey(job.Id));

        var tz = ScheduleComposer.ResolveTimeZone(job.TimeZoneId);

        switch (job.ScheduleType)
        {
            case ScheduleTypes.Weekly:
            case ScheduleTypes.Daily:
            {
                if (string.IsNullOrWhiteSpace(job.CronExpression))
                    throw new InvalidOperationException("CronExpression ausente para agenda semanal/diária.");

                return builder
                    .WithCronSchedule(job.CronExpression, x => x
                        .InTimeZone(tz)
                        .WithMisfireHandlingInstructionDoNothing())
                    .Build();
            }
            case ScheduleTypes.EveryDays:
            {
                var interval = job.ScheduleIntervalDays ?? 1;
                var localStart = job.ScheduleStartLocal
                    ?? DateTime.SpecifyKind(
                        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz).Date.Add(job.ScheduleTime),
                        DateTimeKind.Unspecified);

                return builder
                    .StartAt(new DateTimeOffset(localStart, tz.GetUtcOffset(localStart)))
                    .WithCalendarIntervalSchedule(x => x
                        .WithIntervalInDays(interval)
                        .InTimeZone(tz)
                        .WithMisfireHandlingInstructionDoNothing())
                    .Build();
            }
            case ScheduleTypes.Once:
            {
                var startUtc = job.OneShotAt
                    ?? throw new InvalidOperationException("OneShotAt ausente.");
                var start = startUtc.Kind == DateTimeKind.Unspecified
                    ? DateTime.SpecifyKind(startUtc, DateTimeKind.Utc)
                    : startUtc.ToUniversalTime();

                return builder
                    .StartAt(start)
                    .WithSimpleSchedule(x => x.WithRepeatCount(0))
                    .Build();
            }
        }

        // Legado: cron / one-shot puro
        if (!string.IsNullOrWhiteSpace(job.CronExpression))
        {
            return builder
                .WithCronSchedule(job.CronExpression, x => x
                    .InTimeZone(tz)
                    .WithMisfireHandlingInstructionDoNothing())
                .Build();
        }

        if (job.OneShotAt.HasValue)
        {
            var start = job.OneShotAt.Value.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(job.OneShotAt.Value, DateTimeKind.Utc)
                : job.OneShotAt.Value.ToUniversalTime();

            return builder
                .StartAt(start)
                .WithSimpleSchedule(x => x.WithRepeatCount(0))
                .Build();
        }

        throw new InvalidOperationException("Agenda inválida.");
    }
}
