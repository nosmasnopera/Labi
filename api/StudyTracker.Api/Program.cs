using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;
using StudyTracker.Api.Application;
using StudyTracker.Api.Hosting;
using StudyTracker.Api.Infrastructure;
using Swashbuckle.AspNetCore.SwaggerGen;
using Swashbuckle.AspNetCore.SwaggerUI;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
// Ответ на запрос, который не удалось разобрать, — тоже с перечнем полей.
builder.Services.Configure<ApiBehaviorOptions>(
    options => options.InvalidModelStateResponseFactory = InvalidModelResponse.Create);

// Ошибки приложения превращаются в ответы с описанием (RFC 9457).
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.AddSingleton(TimeProvider.System);

// Заглушки хранилища: данные держатся в памяти приложения и пропадают при перезапуске.
builder.Services.AddSingleton(InMemoryStore.WithDemoData(TimeProvider.System.GetUtcNow().UtcDateTime));
builder.Services.AddSingleton<IStudySessionRepository, InMemoryStudySessionRepository>();
builder.Services.AddSingleton<IBookRepository, InMemoryBookRepository>();
builder.Services.AddSingleton<IPlanRepository, InMemoryPlanRepository>();

builder.Services.AddScoped<StudySessionService>();
builder.Services.AddScoped<BookService>();
builder.Services.AddScoped<PlanService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Дневник учёбы API", Version = "v1" }));

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();

// Открытый доступ к классу Program из проекта тестов.
public partial class Program { }
