using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StudyTracker.Api.Application;
using StudyTracker.Api.Domain;
using StudyTracker.Api.Tests.Fakes;

namespace StudyTracker.Api.Tests;

/// <summary>Проверка API через настоящий HTTP-запрос: код ответа и его содержимое.</summary>
public class ApiTests : IDisposable
{
    // Для каждого теста поднимается своё приложение с демонстрационными данными в памяти.
    // Хранилища заменены памятью, поэтому для тестов не нужна база данных.
    private readonly WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>()
        .WithWebHostBuilder(builder =>
        {
            // Строка подключения и ключ токенов нужны приложению при запуске,
            // но в тестах база данных не используется.
            builder.UseSetting("ConnectionStrings:StudyTracker", "Host=localhost");
            builder.UseSetting("Jwt:Key", "Ключ для подписи токенов в тестах: не короче 32 символов");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IStudySessionRepository>();
                services.RemoveAll<IBookRepository>();
                services.RemoveAll<IPlanRepository>();
                services.RemoveAll<IUserRepository>();
                services.AddSingleton(InMemoryStore.WithDemoData(DateTime.UtcNow));
                services.AddSingleton<IStudySessionRepository, InMemoryStudySessionRepository>();
                services.AddSingleton<IBookRepository, InMemoryBookRepository>();
                services.AddSingleton<IPlanRepository, InMemoryPlanRepository>();
                services.AddSingleton<IUserRepository, InMemoryUserRepository>();
            });
        });
    private readonly HttpClient client;

    public ApiTests()
    {
        client = factory.CreateClient();
        // Запросы выполняются от имени пользователя demo — так же, как после входа в приложении.
        var demo = factory.Services.GetRequiredService<InMemoryStore>().Users[0];
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", factory.Services.GetRequiredService<ITokenService>().Create(demo));
    }

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task Sessions_StartAndFinish()
    {
        var started = await client.PostAsJsonAsync("/api/sessions", new { note = "Математика" });
        var session = await ReadJsonAsync(started);
        var id = session.GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.Created, started.StatusCode);
        Assert.EndsWith($"/api/sessions/{id}", started.Headers.Location?.ToString());
        Assert.Equal("Математика", session.GetProperty("note").GetString());
        Assert.Equal(JsonValueKind.Null, session.GetProperty("endedAt").ValueKind);

        var finished = await client.PutAsync($"/api/sessions/{id}", null);
        Assert.Equal(HttpStatusCode.OK, finished.StatusCode);
        Assert.NotEqual(JsonValueKind.Null, (await ReadJsonAsync(finished)).GetProperty("endedAt").ValueKind);

        var active = await client.GetAsync("/api/sessions/active");
        Assert.Equal(HttpStatusCode.NoContent, active.StatusCode);
    }

    [Fact]
    public async Task Sessions_SecondStart_ReturnsConflict()
    {
        await client.PostAsJsonAsync("/api/sessions", new { note = "Математика" });

        var second = await client.PostAsJsonAsync("/api/sessions", new { });

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Sessions_ActiveSession_IsSeparateForEachUser()
    {
        var started = await client.PostAsJsonAsync("/api/sessions", new { note = "Математика" });
        Assert.Equal(HttpStatusCode.Created, started.StatusCode);
        var other = await RegisterClientAsync("oleg");

        // У другого пользователя нет незавершённого занятия — он может начать своё.
        var alsoStarted = await other.PostAsJsonAsync("/api/sessions", new { note = "Физика" });

        Assert.Equal(HttpStatusCode.Created, alsoStarted.StatusCode);
    }

    [Fact]
    public async Task Sessions_UnknownSession_ReturnsNotFound()
    {
        var response = await client.PutAsync("/api/sessions/42", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Sessions_TooLongNote_ReturnsFieldErrors()
    {
        var response = await client.PostAsJsonAsync("/api/sessions", new { note = new string('x', 101) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal("Проверка данных не пройдена", body.GetProperty("title").GetString());
        Assert.Equal("Максимум 100 символов", body.GetProperty("errors").GetProperty("note")[0].GetString());
    }

    [Fact]
    public async Task Sessions_List_IsPaged()
    {
        var first = await ReadJsonAsync(await client.GetAsync("/api/sessions?pageSize=2"));
        Assert.Equal(1, first.GetProperty("page").GetInt32());
        Assert.Equal(2, first.GetProperty("pageSize").GetInt32());
        Assert.Equal(2, first.GetProperty("items").GetArrayLength());

        var invalid = await client.GetAsync("/api/sessions?page=0");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    [Fact]
    public async Task Sessions_Stats_RequireStartOfPeriod()
    {
        var ok = await client.GetAsync("/api/sessions/stats?from=2026-12-16T21:00:00.000Z");
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);

        var missing = await client.GetAsync("/api/sessions/stats");
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
    }

    [Fact]
    public async Task Books_UploadAndDownload()
    {
        var uploaded = await UploadAsync("Учебник", "Иванов", [1, 2, 3, 4]);
        var id = (await ReadJsonAsync(uploaded)).GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.Created, uploaded.StatusCode);
        var file = await client.GetAsync($"/api/books/{id}/file");
        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        Assert.Equal("application/pdf", file.Content.Headers.ContentType?.MediaType);
        Assert.Equal([1, 2, 3, 4], await file.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Books_UploadWithoutFile_ReturnsFieldErrors()
    {
        var response = await UploadAsync("Учебник", "Иванов", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal("Выберите файл книги", body.GetProperty("errors").GetProperty("file")[0].GetString());
    }

    [Fact]
    public async Task Books_UploadWithWrongExtension_ReturnsFieldErrors()
    {
        var response = await UploadAsync("Учебник", "Иванов", [1, 2, 3, 4], "book.exe");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Plan_CreateListAndDelete()
    {
        var created = await client.PostAsJsonAsync("/api/plan", new { date = "2026-12-17", text = "Глава 3" });
        var id = (await ReadJsonAsync(created)).GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var list = await client.GetAsync("/api/plan?from=2026-12-01&to=2026-12-31");
        Assert.Contains((await ReadJsonAsync(list)).GetProperty("items").EnumerateArray(),
            item => item.GetProperty("id").GetInt32() == id);

        var deleted = await client.DeleteAsync($"/api/plan/{id}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        var missing = await client.GetAsync($"/api/plan/{id}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Plan_DateInWrongFormat_ReturnsFieldErrors()
    {
        var response = await client.PostAsJsonAsync("/api/plan", new { date = "17.12.2026", text = "Глава 3" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal("Значение указано неверно или отсутствует", body.GetProperty("errors").GetProperty("date")[0].GetString());
    }

    [Fact]
    public async Task Plan_InvalidPeriod_ReturnsFieldErrors()
    {
        var response = await client.GetAsync("/api/plan?from=2026-12-31&to=2026-12-01");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Protected_WithoutToken_Returns401()
    {
        using var anonymous = factory.CreateClient();

        var response = await anonymous.GetAsync("/api/sessions/active");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Protected_WithInvalidToken_Returns401()
    {
        using var anonymous = factory.CreateClient();
        anonymous.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "не-токен");

        var response = await anonymous.GetAsync("/api/books");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_ReturnsTokenAndUser()
    {
        using var anonymous = factory.CreateClient();

        var response = await anonymous.PostAsJsonAsync("/api/auth/login", new { login = "Demo", password = "demo123" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.False(string.IsNullOrEmpty(body.GetProperty("token").GetString()));
        Assert.Equal("demo", body.GetProperty("user").GetProperty("login").GetString());
        Assert.Equal("user", body.GetProperty("user").GetProperty("role").GetString());
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        using var anonymous = factory.CreateClient();

        var response = await anonymous.PostAsJsonAsync("/api/auth/login", new { login = "demo", password = "неверный" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Неверный логин или пароль", (await ReadJsonAsync(response)).GetProperty("title").GetString());
    }

    [Fact]
    public async Task Login_WithUnknownLogin_Returns401()
    {
        using var anonymous = factory.CreateClient();

        var response = await anonymous.PostAsJsonAsync("/api/auth/login", new { login = "никто", password = "demo123" });

        // Ответ такой же, как при неверном пароле: по ответу нельзя узнать, какие логины существуют.
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Неверный логин или пароль", (await ReadJsonAsync(response)).GetProperty("title").GetString());
    }

    [Fact]
    public async Task Register_ReturnsTokenAndStoresOnlyPasswordHash()
    {
        var store = factory.Services.GetRequiredService<InMemoryStore>();

        var registered = await RegisterClientAsync("oleg");

        var me = await ReadJsonAsync(await registered.GetAsync("/api/auth/me"));
        Assert.Equal("oleg", me.GetProperty("login").GetString());
        Assert.Equal("user", me.GetProperty("role").GetString());

        var user = Assert.Single(store.Users, user => user.Login == "oleg");
        Assert.True(PasswordHasher.Verify("parol-123", user.PasswordHash));
        Assert.DoesNotContain("parol-123", user.PasswordHash);
    }

    [Fact]
    public async Task Register_WithTakenLogin_Returns409()
    {
        using var anonymous = factory.CreateClient();

        var response = await anonymous.PostAsJsonAsync("/api/auth/register", new { login = "DEMO", password = "parol-123" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Register_WithShortPassword_ReturnsFieldErrors()
    {
        using var anonymous = factory.CreateClient();

        var response = await anonymous.PostAsJsonAsync("/api/auth/register", new { login = "oleg", password = "123" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal("Пароль — не меньше 6 символов", body.GetProperty("errors").GetProperty("password")[0].GetString());
    }

    [Fact]
    public async Task Records_OfAnotherUser_AreInvisible()
    {
        // Демонстрационные записи принадлежат пользователю demo.
        var other = await RegisterClientAsync("oleg");

        var books = await ReadJsonAsync(await other.GetAsync("/api/books"));
        Assert.Equal(0, books.GetProperty("totalCount").GetInt32());

        // Чужая запись для другого пользователя не существует.
        var session = await other.PutAsync("/api/sessions/1", null);
        Assert.Equal(HttpStatusCode.NotFound, session.StatusCode);
    }

    [Fact]
    public async Task Admin_Users_RequiresAdminRole()
    {
        var forbidden = await client.GetAsync("/api/admin/users");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var admin = await LoginClientAsync("admin", "admin123");

        var users = await ReadJsonAsync(await admin.GetAsync("/api/admin/users"));
        Assert.Equal(2, users.GetArrayLength());
        Assert.Equal("demo", users[0].GetProperty("login").GetString());
        Assert.Equal(6, users[0].GetProperty("finishedCount").GetInt32());
    }

    // Выполняет вход и возвращает клиент, который отправляет запросы с токеном пользователя.
    private async Task<HttpClient> LoginClientAsync(string login, string password)
    {
        using var anonymous = factory.CreateClient();
        var response = await anonymous.PostAsJsonAsync("/api/auth/login", new { login, password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return ClientWithToken((await ReadJsonAsync(response)).GetProperty("token").GetString()!);
    }

    // Регистрирует нового пользователя и возвращает клиент с его токеном.
    private async Task<HttpClient> RegisterClientAsync(string login)
    {
        using var anonymous = factory.CreateClient();
        var response = await anonymous.PostAsJsonAsync("/api/auth/register", new { login, password = "parol-123" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return ClientWithToken((await ReadJsonAsync(response)).GetProperty("token").GetString()!);
    }

    private HttpClient ClientWithToken(string token)
    {
        var clientWithToken = factory.CreateClient();
        clientWithToken.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return clientWithToken;
    }

    private async Task<HttpResponseMessage> UploadAsync(string title, string author, byte[]? content, string fileName = "book.pdf")
    {
        using var form = new MultipartFormDataContent
        {
            { new StringContent(title), "title" },
            { new StringContent(author), "author" },
        };
        if (content is not null)
        {
            var file = new ByteArrayContent(content);
            file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            form.Add(file, "file", fileName);
        }
        return await client.PostAsync("/api/books", form);
    }

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
}
