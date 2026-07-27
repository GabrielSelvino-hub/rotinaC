namespace RotinaC.Data.Entities;

public class JobExecutionLog
{
    public Guid Id { get; set; }
    public Guid JobId { get; set; }
    public JobDefinition? Job { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime FinishedAt { get; set; }
    public int? StatusCode { get; set; }
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ResponsePreview { get; set; }
}
