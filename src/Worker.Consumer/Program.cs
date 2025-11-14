using AwsSqs.Client;
using Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Newtonsoft.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json");

builder.Services.AddInfrastructure(builder.Configuration, builder.Environment);
builder.Services.AddAwsSqsClient(builder.Environment);
builder.Services.AddApplication();
builder.Services.AddServicesHealthCheck();

builder.Services.AddHostedService<Worker.Consumer.Worker>();

var host = builder.Build();
host.MapHealthChecks("/healthz", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        
        var result = JsonConvert.SerializeObject(new
        {
            status = report.Status.ToString(),
            results = report.Entries.Select(e => new
            {
                key = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description,
                data = e.Value.Data
            })
        });

        await context.Response.WriteAsync(result);
    }
});

host.Run();