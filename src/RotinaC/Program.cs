using Microsoft.EntityFrameworkCore;
using Polly;
using Polly.Extensions.Http;
using Quartz;
using RotinaC.Data;
using RotinaC.Endpoints;
using RotinaC.Jobs;
using RotinaC.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' não configurada.");

var contentRoot = builder.Environment.ContentRootPath;
var quartzScript = Path.Combine(contentRoot, "Scripts", "tables_sqlServer.sql");
QuartzSchemaInitializer.EnsureCreated(connectionString, quartzScript);

builder.Services.AddDataProtection();
builder.Services.AddSingleton<CredentialProtector>();
builder.Services.AddSingleton<JobSchedulerService>();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddHttpClient(HttpTriggerJob.HttpClientName)
    .AddPolicyHandler(GetRetryPolicy())
    .AddPolicyHandler(Policy.TimeoutAsync<HttpResponseMessage>(TimeSpan.FromSeconds(30)));

builder.Services.AddQuartz(q =>
{
    q.SchedulerId = "AUTO";
    q.SchedulerName = "RotinaCScheduler";

    q.UsePersistentStore(s =>
    {
        s.PerformSchemaValidation = true;
        s.UseProperties = true;
        s.RetryInterval = TimeSpan.FromSeconds(15);
        s.UseSqlServer(sqlServer =>
        {
            sqlServer.ConnectionString = connectionString;
            sqlServer.TablePrefix = "QRTZ_";
        });
        s.UseNewtonsoftJsonSerializer();
    });
});

builder.Services.AddQuartzHostedService(options =>
{
    options.WaitForJobsToComplete = true;
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapJobsEndpoints();
app.MapFallbackToFile("index.html");

app.Run();

static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
{
    return HttpPolicyExtensions
        .HandleTransientHttpError()
        .WaitAndRetryAsync(3, attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)));
}
