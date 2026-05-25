using DevAssist.Api.Ai;
using DevAssist.Api.Persistence;
using DevAssist.Api.Time;
using DevAssist.Application.Tasks;
using DevAssist.Application.Time;
using DevAssist.Domain.Ai;
using DevAssist.Domain.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// ---- Services ----
builder.Services
    .AddControllers()
    .AddJsonOptions(opts =>
        opts.JsonSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<DevAssistDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<ITaskRepository, EfTaskRepository>();
builder.Services.AddScoped<TaskService>();
builder.Services.AddScoped<TaskDecompositionService>();
builder.Services.AddSingleton<IClock, SystemClock>();

builder.Services.AddCors(options =>
    options.AddDefaultPolicy(p => p
        .WithOrigins("http://localhost:5173")
        .AllowAnyHeader()
        .AllowAnyMethod()));

builder.Services.Configure<GeminiOptions>(builder.Configuration.GetSection(GeminiOptions.SectionName));

var useStub = Environment.GetEnvironmentVariable("DEVASSIST_TEST_MODE") == "true";
if (useStub)
{
    builder.Services.AddSingleton<IAiAssistant, StubAiAssistant>();
}
else
{
    // Fail fast at startup if the API key is missing — otherwise the error only surfaces
    // when the user clicks "Decompose" and gets a cryptic 503.
    var geminiSection = builder.Configuration.GetSection(GeminiOptions.SectionName).Get<GeminiOptions>() ?? new GeminiOptions();
    if (string.IsNullOrWhiteSpace(geminiSection.ApiKey))
    {
        throw new InvalidOperationException(
            "Gemini API key is missing. Set it via: " +
            "dotnet user-secrets set \"Gemini:ApiKey\" \"<your-key>\" --project src/DevAssist.Api " +
            "(or set DEVASSIST_TEST_MODE=true to use the stub).");
    }

    builder.Services.AddHttpClient<IAiAssistant, GeminiAiAssistant>((sp, client) =>
    {
        var opts = sp.GetRequiredService<IOptions<GeminiOptions>>().Value;
        client.BaseAddress = new Uri(opts.ApiBaseUrl);
        client.Timeout = TimeSpan.FromSeconds(60);
    });
}

var app = builder.Build();

// ---- Pipeline ----
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapControllers();

app.Run();
