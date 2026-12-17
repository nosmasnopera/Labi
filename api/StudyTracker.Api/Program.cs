using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Options;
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

// Ключ подписи токенов входа берётся из раздела Jwt. Его можно задать переменной окружения Jwt__Key.
var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
if (jwt.Key.Length < 32)
    throw new InvalidOperationException("Не задан ключ для токенов входа (Jwt:Key): нужно не меньше 32 символов");

builder.Services.AddControllers();
// Ответ на запрос, который не удалось разобрать, — тоже с перечнем полей.
builder.Services.Configure<ApiBehaviorOptions>(
    options => options.InvalidModelStateResponseFactory = InvalidModelResponse.Create);

// Ошибки приложения превращаются в ответы с описанием (RFC 9457).
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.AddSingleton(TimeProvider.System);

// Хранилища работают с PostgreSQL: занятия, записи плана и пользователи — через Entity Framework Core,
// книги — запросами на чистом SQL.
builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));
builder.Services.AddDbContext<StudyTrackerDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<IStudySessionRepository, StudySessionRepository>();
builder.Services.AddScoped<IBookRepository, BookRepository>();
builder.Services.AddScoped<IPlanRepository, PlanRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();

builder.Services.AddScoped<StudySessionService>();
builder.Services.AddScoped<BookService>();
builder.Services.AddScoped<PlanService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<AdminService>();

// Вход в приложение: после входа или регистрации клиент получает токен и передаёт его в каждом запросе.
// Сервис токенов получает те же настройки, которые проверены при запуске.
builder.Services.AddSingleton(Options.Create(jwt));
builder.Services.AddSingleton<ITokenService, TokenService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Дневник учёбы API", Version = "v1" });
    // Кнопка Authorize в Swagger: в неё вставляется токен, полученный после входа или регистрации.
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Вставьте токен, полученный после входа или регистрации"
    });
    // Токен требуется только у методов с атрибутом [Authorize] — в описании они отмечены значком замка.
    options.OperationFilter<AuthorizeOperationFilter>();
});

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Открытый доступ к классу Program из проекта тестов.
public partial class Program { }
