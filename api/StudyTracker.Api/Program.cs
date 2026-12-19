using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Npgsql;
using StudyTracker.Api.Application;
using StudyTracker.Api.Hosting;
using StudyTracker.Api.Infrastructure;
using Swashbuckle.AspNetCore.SwaggerGen;
using Swashbuckle.AspNetCore.SwaggerUI;

var builder = WebApplication.CreateBuilder(args);

// Строка подключения к базе данных берётся из настроек приложения.
// Её можно задать и переменной окружения ConnectionStrings__StudyTracker.
var connectionString = builder.Configuration.GetConnectionString("StudyTracker")
    ?? throw new InvalidOperationException("Не задана строка подключения к базе данных (ConnectionStrings:StudyTracker)");

builder.Services.AddControllers();
// Ответ на запрос, который не удалось разобрать, — тоже с перечнем полей.
builder.Services.Configure<ApiBehaviorOptions>(
    options => options.InvalidModelStateResponseFactory = InvalidModelResponse.Create);

// Ошибки приложения превращаются в ответы с описанием (RFC 9457).
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.AddSingleton(TimeProvider.System);

// Хранилища работают с PostgreSQL: занятия и записи плана — через Entity Framework Core,
// книги — запросами на чистом SQL.
builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));
builder.Services.AddDbContext<StudyTrackerDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<IStudySessionRepository, StudySessionRepository>();
builder.Services.AddScoped<IBookRepository, BookRepository>();
builder.Services.AddScoped<IPlanRepository, PlanRepository>();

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
