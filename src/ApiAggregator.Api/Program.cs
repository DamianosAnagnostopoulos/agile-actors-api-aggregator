using ApiAggregator.Api.Clients;
using ApiAggregator.Api.Services;
using Microsoft.Extensions.Http.Resilience;
using Polly;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Retries and timeouts for every HttpClient, so all external API clients get them.
builder.Services.ConfigureHttpClientDefaults(http =>
{
    http.AddResilienceHandler("external-apis", pipeline =>
    {
        // Upper limit for the whole call, including all retries.
        pipeline.AddTimeout(TimeSpan.FromSeconds(10));

        // Retry transient failures (5xx, 408, 429, network errors, timeouts)
        // with growing delays: ~0.5s, ~1s, ~2s.
        pipeline.AddRetry(new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = 3,
            BackoffType = DelayBackoffType.Exponential,
            Delay = TimeSpan.FromMilliseconds(500),
            UseJitter = true
        });

        // Limit for a single attempt.
        pipeline.AddTimeout(TimeSpan.FromSeconds(3));
    });
});

// Each client gets its own HttpClient from IHttpClientFactory.
builder.Services.AddHttpClient<OpenMeteoClient>(client =>
{
    client.BaseAddress = new Uri(ApiUrls.OpenMeteo.BaseUrl);
});
builder.Services.AddHttpClient<HackerNewsClient>(client =>
{
    client.BaseAddress = new Uri(ApiUrls.HackerNews.BaseUrl);
});
builder.Services.AddHttpClient<GitHubClient>(client =>
{
    client.BaseAddress = new Uri(ApiUrls.GitHub.BaseUrl);
    // GitHub rejects requests without a User-Agent header (403).
    client.DefaultRequestHeaders.UserAgent.ParseAdd("ApiAggregator");
});

// Expose every client as IExternalApiClient, so the aggregation service can take them all as a list.
builder.Services.AddTransient<IExternalApiClient>(sp => sp.GetRequiredService<OpenMeteoClient>());
builder.Services.AddTransient<IExternalApiClient>(sp => sp.GetRequiredService<HackerNewsClient>());
builder.Services.AddTransient<IExternalApiClient>(sp => sp.GetRequiredService<GitHubClient>());

builder.Services.AddMemoryCache();
builder.Services.AddScoped<IAggregationService, AggregationService>();

// Singleton: one shared set of counters for the whole application.
builder.Services.AddSingleton<IStatisticsService, StatisticsService>();

// Checks the statistics every minute and logs a warning when an API slows down.
builder.Services.AddHostedService<AnomalyDetectionService>();

WebApplication app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
