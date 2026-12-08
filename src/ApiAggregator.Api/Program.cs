using ApiAggregator.Api.Auth;
using ApiAggregator.Api.Clients;
using ApiAggregator.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.IdentityModel.Tokens;
using Polly;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi(); //Only for Development, see below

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
// Scoped: one instance per request. It keeps no state of its own; the cache and the statistics it uses are singletons.
builder.Services.AddScoped<IAggregationService, AggregationService>();

// Singleton: one shared set of counters for the whole application.
builder.Services.AddSingleton<IStatisticsService, StatisticsService>();

// Checks the statistics every minute and logs a warning when an API slows down.
builder.Services.AddHostedService<AnomalyDetectionService>();

// JWT authentication, configured from the "Jwt" section of appsettings.json.
IConfigurationSection jwtSection = builder.Configuration.GetSection(JwtSettings.SectionName);
JwtSettings jwtSettings = jwtSection.Get<JwtSettings>()
    ?? throw new InvalidOperationException("The Jwt section is missing from the configuration.");

builder.Services.Configure<JwtSettings>(jwtSection);
builder.Services.AddSingleton<ITokenService, TokenService>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Every request's token must pass all of these checks.
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = jwtSettings.GetSigningKey(),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

WebApplication app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Kept for production. When running on HTTP only, it logs a harmless "Failed to determine the https port" warning.
app.UseHttpsRedirection();

// Order matters: first find out who the user is, then check what they may access.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
