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
builder.Services.AddControllers();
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

builder.Services.Configure<ClaudeOptions>(builder.Configuration.GetSection(ClaudeOptions.SectionName));

var useStub = Environment.GetEnvironmentVariable("DEVASSIST_TEST_MODE") == "true";
if (useStub)
{
    builder.Services.AddSingleton<IAiAssistant, StubAiAssistant>();
}
else
{
    builder.Services.AddHttpClient<IAiAssistant, ClaudeAiAssistant>((sp, client) =>
    {
        var opts = sp.GetRequiredService<IOptions<ClaudeOptions>>().Value;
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
