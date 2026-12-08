# API Aggregator

An ASP.NET Core Web API that calls several external APIs **in parallel** and returns their data
through a single endpoint, with filtering, sorting, caching, resilience and request statistics.

External sources (all public, no API keys needed):

| Source | Data | Category |
|---|---|---|
| [Open-Meteo](https://open-meteo.com/) | Current weather in Athens | `weather` |
| [Hacker News](https://hn.algolia.com/api) (Algolia search API) | Front page stories | `news` |
| [GitHub](https://docs.github.com/en/rest/search) | Most starred C# repositories | `code` |

## Requirements

- [.NET SDK 11](https://dotnet.microsoft.com/download)

## Run

```bash
dotnet run --project src/ApiAggregator.Api --launch-profile http
```

The API listens on `http://localhost:5159`. The OpenAPI document is at
`http://localhost:5159/openapi/v1.json` (Development environment).

## Test

```bash
dotnet test
```

## Authentication

`/api/aggregate` and `/api/stats` require a JWT. Get one from the login endpoint with the demo user:

```bash
curl -X POST http://localhost:5159/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"demo","password":"demo123"}'
```

```json
{ "accessToken": "eyJhbGciOiJIUzI1NiIs...", "tokenType": "Bearer", "expiresAt": "2026-12-04T10:15:00+00:00" }
```

Send it with every request:

```bash
curl http://localhost:5159/api/aggregate -H "Authorization: Bearer <accessToken>"
```

Without a valid token the API returns `401 Unauthorized`. Tokens expire after 60 minutes.

The file `src/ApiAggregator.Api/ApiAggregator.Api.http` has ready-made requests (login, then the
other endpoints with the token) for VS Code's REST Client or Visual Studio.

> **Development only.** The signing key and the demo user are in `appsettings.json` so the
> project runs with no setup. In production the key would come from user secrets, environment
> variables or a key vault, and users from a user store with hashed passwords or an identity provider.

## Endpoints

### `POST /api/auth/login`

Body: `{ "username": "...", "password": "..." }`. Returns `200 OK` with a token, `401 Unauthorized`
for wrong credentials, or `400 Bad Request` if a field is missing.

### `GET /api/aggregate`

Returns the items of all sources in one list, plus the status of each source.

| Query parameter | Values | Default | Description |
|---|---|---|---|
| `category` | `weather`, `news`, `code` | all | Keep only items of this category (case-insensitive) |
| `sortBy` | `date`, `relevance` | `date` | `relevance` sorts by score: points on Hacker News, stars on GitHub |
| `order` | `asc`, `desc` | `desc` | Sort direction. Items without a date or score always come last |

An invalid `sortBy` or `order` returns `400 Bad Request`.

Examples:

```
GET /api/aggregate
GET /api/aggregate?category=news&sortBy=relevance
GET /api/aggregate?sortBy=date&order=asc
```

Response:

```json
{
  "generatedAt": "2026-12-04T09:15:00+00:00",
  "sources": [
    { "source": "OpenMeteo", "isAvailable": true, "error": null, "itemCount": 1 },
    { "source": "HackerNews", "isAvailable": true, "error": null, "itemCount": 20 },
    { "source": "GitHub", "isAvailable": false, "error": "Response status code does not indicate success: 403 (Forbidden).", "itemCount": 0 }
  ],
  "items": [
    {
      "source": "HackerNews",
      "category": "news",
      "title": "A new .NET release",
      "url": "https://example.com/dotnet",
      "date": "2026-12-03T17:32:51+00:00",
      "score": 250
    }
  ]
}
```

If a source fails, the response is still `200 OK`: the source is marked as unavailable and
the other sources return their data as usual.

### `GET /api/stats`

Request statistics per external API: total requests, average response time, and how many
requests fell into each performance bucket.

| Bucket | Response time |
|---|---|
| `fast` | under 100 ms |
| `average` | 100 to 200 ms |
| `slow` | over 200 ms |

```json
[
  {
    "api": "GitHub",
    "totalRequests": 12,
    "averageResponseTimeMs": 184.5,
    "buckets": { "fast": 3, "average": 6, "slow": 3 }
  }
]
```

Only real calls to the external APIs are counted. Responses served from the cache are not.

## Design

```
src/ApiAggregator.Api/
  Auth/          JwtSettings, TokenService
  Clients/       One client per external API, plus the JSON DTOs and ApiUrls
  Controllers/   AggregationController, StatsController, AuthController
  Models/        AggregatedItem, AggregatedResponse, AggregationQuery, ApiStatistics, ...
  Services/      AggregationService, StatisticsService
tests/ApiAggregator.Tests/
```

- **One client per source.** Every client implements `IExternalApiClient` and maps the
  source's own JSON into the common `AggregatedItem` model.
- **Parallel calls.** `AggregationService` starts all client calls and waits for them with
  `Task.WhenAll`, so the total time is about the time of the slowest source.
- **Fallback.** Each source call is wrapped in its own `try/catch`. A failing source becomes
  `isAvailable: false` with an error message, instead of failing the whole response.
- **Resilience.** Every `HttpClient` gets a Polly pipeline (`Microsoft.Extensions.Http.Resilience`):
  a 10 s total timeout, up to 3 retries with exponential backoff and jitter for transient
  errors (5xx, 408, 429, network errors), and a 3 s timeout per attempt.
- **Caching.** Successful results are cached per source with `IMemoryCache` for 5 minutes.
  Filtering and sorting run on the cached data. Failures are not cached.
  The cache lives in the memory of the process, so it is lost on restart and each instance
  has its own copy. When running several instances, `IDistributedCache` with Redis would share it.
- **Statistics.** `StatisticsService` is a singleton shared by all requests. It is thread-safe:
  a `ConcurrentDictionary` holds one set of counters per API, updated with `Interlocked`.
- **Authentication.** JWT bearer tokens signed with HMAC-SHA256. `TokenService` issues them,
  and the JWT middleware validates issuer, audience, signature and expiry on every request.
- **Anomaly detection.** `AnomalyDetectionService` is a background service that runs every
  minute. If an API's average response time over the last 5 minutes is more than 50% slower
  than its overall average, it logs a warning.

## Adding a new API

1. Add its URLs to `Clients/ApiUrls.cs`.
2. Add the DTOs for its JSON response and a client class that implements `IExternalApiClient`.
3. Register it in `Program.cs`:

```csharp
builder.Services.AddHttpClient<MyNewClient>(client =>
{
    client.BaseAddress = new Uri(ApiUrls.MyNew.BaseUrl);
});
builder.Services.AddTransient<IExternalApiClient>(sp => sp.GetRequiredService<MyNewClient>());
```

The new source is then called, cached, retried and counted in the statistics automatically.
