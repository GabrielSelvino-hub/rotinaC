using System.Net.Http.Headers;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Quartz;
using RotinaC.Data;
using RotinaC.Data.Entities;
using RotinaC.Services;

namespace RotinaC.Jobs;

[DisallowConcurrentExecution]
public class HttpTriggerJob(
    IHttpClientFactory httpClientFactory,
    AppDbContext db,
    CredentialProtector credentialProtector,
    ISchedulerFactory schedulerFactory,
    ILogger<HttpTriggerJob> logger) : IJob
{
    public const string JobIdKey = "jobId";
    public const string HttpClientName = "TriggerClient";
    private const int PreviewMaxLength = 500;

    public async Task Execute(IJobExecutionContext context)
    {
        var jobIdValue = context.MergedJobDataMap.GetString(JobIdKey);
        if (!Guid.TryParse(jobIdValue, out var jobId))
        {
            logger.LogError("HttpTriggerJob sem jobId válido no JobDataMap.");
            return;
        }

        var definition = await db.Jobs.FirstOrDefaultAsync(j => j.Id == jobId, context.CancellationToken);
        if (definition is null)
        {
            logger.LogWarning("Job {JobId} não encontrado no banco.", jobId);
            return;
        }

        if (!definition.IsActive)
        {
            logger.LogInformation("Job {JobId} está inativo; disparo ignorado.", jobId);
            return;
        }

        var startedAt = DateTime.UtcNow;
        var log = new JobExecutionLog
        {
            Id = Guid.NewGuid(),
            JobId = jobId,
            StartedAt = startedAt
        };

        try
        {
            using var request = BuildRequest(definition);
            var client = httpClientFactory.CreateClient(HttpClientName);
            using var response = await client.SendAsync(request, context.CancellationToken);

            var body = await response.Content.ReadAsStringAsync(context.CancellationToken);
            log.StatusCode = (int)response.StatusCode;
            log.Success = response.IsSuccessStatusCode;
            log.ResponsePreview = Truncate(body, PreviewMaxLength);
            if (!response.IsSuccessStatusCode)
                log.ErrorMessage = Truncate($"HTTP {(int)response.StatusCode} {response.ReasonPhrase}", 2000);

            logger.LogInformation(
                "Job {JobId} ({Name}) => {StatusCode}",
                jobId, definition.Name, log.StatusCode);
        }
        catch (Exception ex)
        {
            log.Success = false;
            log.ErrorMessage = Truncate(ex.Message, 2000);
            logger.LogError(ex, "Falha ao disparar job {JobId} ({Name})", jobId, definition.Name);
        }
        finally
        {
            log.FinishedAt = DateTime.UtcNow;
            db.ExecutionLogs.Add(log);

            try
            {
                var scheduler = await schedulerFactory.GetScheduler(context.CancellationToken);
                var trigger = context.Trigger;
                definition.NextRunTime = trigger.GetNextFireTimeUtc()?.UtcDateTime;
                definition.UpdatedAt = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Não foi possível atualizar NextRunTime do job {JobId}", jobId);
            }

            await db.SaveChangesAsync(context.CancellationToken);
        }
    }

    private HttpRequestMessage BuildRequest(JobDefinition definition)
    {
        if (!Uri.TryCreate(definition.EndpointUrl, UriKind.Absolute, out var uri))
            throw new InvalidOperationException($"URL inválida: {definition.EndpointUrl}");

        var method = new HttpMethod(definition.HttpMethod.ToUpperInvariant());
        var request = new HttpRequestMessage(method, uri);

        var credentials = credentialProtector.Unprotect(definition.AuthCredentials);
        switch (definition.AuthType)
        {
            case AuthType.Bearer when !string.IsNullOrWhiteSpace(credentials):
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credentials);
                break;
            case AuthType.Basic when !string.IsNullOrWhiteSpace(credentials):
            {
                var token = Convert.ToBase64String(Encoding.UTF8.GetBytes(credentials));
                request.Headers.Authorization = new AuthenticationHeaderValue("Basic", token);
                break;
            }
        }

        return request;
    }

    private static string? Truncate(string? value, int max)
    {
        if (string.IsNullOrEmpty(value))
            return value;
        return value.Length <= max ? value : value[..max];
    }
}
