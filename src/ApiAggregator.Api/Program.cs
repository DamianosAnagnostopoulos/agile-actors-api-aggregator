using ApiAggregator.Api.Clients;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Each client gets its own HttpClient from IHttpClientFactory.
builder.Services.AddHttpClient<OpenMeteoClient>(client =>
{
    client.BaseAddress = new Uri(ApiUrls.OpenMeteo.BaseUrl);
});

// Expose every client as IExternalApiClient, so the aggregation service can take them all as a list.
builder.Services.AddTransient<IExternalApiClient>(sp => sp.GetRequiredService<OpenMeteoClient>());

WebApplication app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
