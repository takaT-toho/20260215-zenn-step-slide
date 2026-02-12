using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Prometheus;
using Stepwise.API.Data;
using Stepwise.API.Hubs;
using Stepwise.LlmAdapter;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Stepwise.API.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
var signalRBuilder = builder.Services.AddSignalR()
    .AddJsonProtocol(options =>
    {
        options.PayloadSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });

var redisConnectionString = builder.Configuration.GetConnectionString("Redis");
if (!string.IsNullOrEmpty(redisConnectionString))
{
    signalRBuilder.AddStackExchangeRedis(redisConnectionString, options =>
    {
        options.Configuration.ChannelPrefix = StackExchange.Redis.RedisChannel.Literal("Stepwise");
    });
    Console.WriteLine("--> SignalR Redis backplane enabled");
}
else
{
    Console.WriteLine("--> SignalR using in-memory (no Redis backplane)");
}

// DbContext
builder.Services.AddDbContext<StepwiseDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"))
           .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning)));

// Services
builder.Services.AddScoped<IPinService, PinService>();
builder.Services.AddScoped<IMatchingService, MatchingService>();
builder.Services.AddScoped<IHighFiveService, HighFiveService>();
builder.Services.AddScoped<IQuestionService, QuestionService>();
builder.Services.AddScoped<ISlideConversionService, SlideConversionService>();
builder.Services.AddScoped<ISpeakerNoteService, SpeakerNoteService>();

// Slide Storage
var storageProvider = builder.Configuration["Storage:Provider"] ?? "Local";
if (storageProvider.Equals("GCS", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddSingleton<ISlideStorageService, GcsSlideStorageService>();
    Console.WriteLine("--> Using GCS slide storage");
}
else
{
    builder.Services.AddSingleton<ISlideStorageService, LocalSlideStorageService>();
    Console.WriteLine("--> Using local slide storage");
}

// Background Services
builder.Services.AddHostedService<SessionTimeoutService>();
builder.Services.AddHostedService<HighFiveExpirationService>();

// Health Checks
builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("DefaultConnection")!);

// Metrics
builder.Services.UseHttpClientMetrics(); 

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? new[] { "http://localhost:3000", "http://localhost:5173", "http://localhost:5174" };
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// DI for LLM Provider
var llmProvider = builder.Configuration["Llm:Provider"] ?? "NoLlm";

switch (llmProvider)
{
    case "GoogleGemini":
    {
        var apiKey = builder.Configuration["Llm:GoogleGemini:ApiKey"];
        if (string.IsNullOrEmpty(apiKey))
        {
            Console.WriteLine("--> WARNING: GoogleGemini selected but ApiKey is empty. Falling back to NoLlm.");
            builder.Services.AddSingleton<ILlmProvider, NoLlmProvider>();
            Console.WriteLine("--> Using No-LLM Fallback Provider");
        }
        else
        {
            var model = builder.Configuration["Llm:GoogleGemini:Model"] ?? "gemini-pro";
            var useVertexAi = builder.Configuration["Llm:GoogleGemini:UseVertexAI"]?.ToLower() == "true";
            builder.Services.AddHttpClient<GoogleGeminiProvider>();
            builder.Services.AddSingleton<ILlmProvider>(sp =>
            {
                var logger = sp.GetRequiredService<ILogger<GoogleGeminiProvider>>();
                var httpClient = sp.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(GoogleGeminiProvider));
                return new GoogleGeminiProvider(apiKey, model, useVertexAi, httpClient, logger);
            });
            var endpoint = useVertexAi ? "Vertex AI" : "AI Studio";
            Console.WriteLine($"--> Using Google Gemini Provider (model: {model}, endpoint: {endpoint})");
        }
        break;
    }
    case "OpenAI":
    {
        var apiKey = builder.Configuration["Llm:OpenAI:ApiKey"];
        if (string.IsNullOrEmpty(apiKey))
        {
            Console.WriteLine("--> WARNING: OpenAI selected but ApiKey is empty. Falling back to NoLlm.");
            builder.Services.AddSingleton<ILlmProvider, NoLlmProvider>();
            Console.WriteLine("--> Using No-LLM Fallback Provider");
        }
        else
        {
            var model = builder.Configuration["Llm:OpenAI:Model"] ?? "gpt-4o";
            builder.Services.AddHttpClient<OpenAiProvider>();
            builder.Services.AddSingleton<ILlmProvider>(sp =>
            {
                var logger = sp.GetRequiredService<ILogger<OpenAiProvider>>();
                var httpClient = sp.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(OpenAiProvider));
                return new OpenAiProvider(apiKey, model, httpClient, logger);
            });
            Console.WriteLine($"--> Using OpenAI Provider (model: {model})");
        }
        break;
    }
    case "AzureOpenAI":
    {
        var apiKey = builder.Configuration["Llm:AzureOpenAI:ApiKey"];
        var endpoint = builder.Configuration["Llm:AzureOpenAI:Endpoint"];
        if (string.IsNullOrEmpty(apiKey) || string.IsNullOrEmpty(endpoint))
        {
            Console.WriteLine("--> WARNING: AzureOpenAI selected but ApiKey/Endpoint is empty. Falling back to NoLlm.");
            builder.Services.AddSingleton<ILlmProvider, NoLlmProvider>();
            Console.WriteLine("--> Using No-LLM Fallback Provider");
        }
        else
        {
            var deploymentName = builder.Configuration["Llm:AzureOpenAI:DeploymentName"] ?? "gpt-4o";
            var apiVersion = builder.Configuration["Llm:AzureOpenAI:ApiVersion"] ?? "2024-08-01-preview";
            builder.Services.AddHttpClient<AzureOpenAiProvider>();
            builder.Services.AddSingleton<ILlmProvider>(sp =>
            {
                var logger = sp.GetRequiredService<ILogger<AzureOpenAiProvider>>();
                var httpClient = sp.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(AzureOpenAiProvider));
                return new AzureOpenAiProvider(apiKey, endpoint, deploymentName, apiVersion, httpClient, logger);
            });
            Console.WriteLine($"--> Using Azure OpenAI Provider (deployment: {deploymentName})");
        }
        break;
    }
    default:
        builder.Services.AddSingleton<ILlmProvider, NoLlmProvider>();
        Console.WriteLine("--> Using No-LLM Fallback Provider");
        break;
}

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMetricServer(); // /metrics
app.UseHttpMetrics();

app.UseCors();
app.UseAuthorization();

app.MapControllers();
app.MapHub<InteractionHub>("/hub");

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var result = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                duration = e.Value.Duration.TotalMilliseconds
            })
        };
        await context.Response.WriteAsJsonAsync(result);
    }
});

// Apply pending migrations automatically on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<StepwiseDbContext>();
    db.Database.Migrate();
}

app.Run();
