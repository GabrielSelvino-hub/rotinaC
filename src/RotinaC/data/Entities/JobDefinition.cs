namespace RotinaC.Data.Entities;

public class JobDefinition
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string EndpointUrl { get; set; } = string.Empty;
    public string HttpMethod { get; set; } = "GET";
    public AuthType AuthType { get; set; } = AuthType.None;
    public string? AuthCredentials { get; set; }

    /// <summary>weekly | daily | everyDays | once</summary>
    public string ScheduleType { get; set; } = ScheduleTypes.Weekly;
    /// <summary>ISO: 1=segunda … 7=domingo</summary>
    public int? ScheduleDayOfWeek { get; set; }
    public int? ScheduleIntervalDays { get; set; }
    public TimeSpan ScheduleTime { get; set; } = new(9, 0, 0);
    public DateTime? ScheduleStartLocal { get; set; }
    public string TimeZoneId { get; set; } = "America/Sao_Paulo";
    public string? ScheduleSummary { get; set; }

    public string? CronExpression { get; set; }
    public DateTime? OneShotAt { get; set; }
    public DateTime? NextRunTime { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<JobExecutionLog> ExecutionLogs { get; set; } = new List<JobExecutionLog>();
}
