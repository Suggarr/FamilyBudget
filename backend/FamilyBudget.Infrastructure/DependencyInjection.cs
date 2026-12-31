using System.Threading.Channels;
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Core.Models;
using FamilyBudget.Infrastructure.Receipts;
using FamilyBudget.Core.Interfaces;
using FamilyBudget.Infrastructure.AI;
using FamilyBudget.Infrastructure.Authentication;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OllamaSharp;

namespace FamilyBudget.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IChatClient>(_ =>
        {
            var baseUrl = configuration["Ollama:BaseUrl"]
                ?? "http://localhost:11434/";

            var client = new HttpClient
            {
                BaseAddress = new Uri(baseUrl.EndsWith('/') ? baseUrl : $"{baseUrl}/"),
                Timeout = TimeSpan.FromMinutes(5)
            };

            var model = configuration["Ollama:Model"];
            if (string.IsNullOrWhiteSpace(model))
            {
                throw new InvalidOperationException(
                    "Required configuration \"Ollama:Model\" is missing or empty.");
            }

            return new OllamaApiClient(client, model, null);
        });

        var jobs = Channel.CreateBounded<Guid>(new BoundedChannelOptions(ReceiptJob.QueueCapacity)
        {
            SingleReader = true
        });
        services.AddSingleton(jobs.Writer);
        services.AddSingleton(jobs.Reader);
        services.AddSingleton<IReceiptImageStore, ReceiptImageStore>();
        services.AddHostedService<ReceiptProcessingWorker>();
        services.AddScoped<IReceiptParser, OllamaReceiptParser>();
        services.AddScoped<IPasswordHasher, IdentityPasswordHasher>();
        services.AddScoped<ITokenProvider, TokenProvider>();

        return services;
    }
}
