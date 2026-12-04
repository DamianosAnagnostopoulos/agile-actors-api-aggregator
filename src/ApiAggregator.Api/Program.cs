using ApiAggregator.Api.Clients;
using ApiAggregator.Api.Services;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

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

builder.Services.AddScoped<IAggregationService, AggregationService>();

WebApplication app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
