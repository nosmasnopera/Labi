using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StudyTracker.Api.Application;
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
            // Строка подключения нужна приложению при запуске, но в тестах база данных не используется.
            builder.UseSetting("ConnectionStrings:StudyTracker", "Host=localhost");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IStudySessionRepository>();
                services.RemoveAll<IBookRepository>();
                services.RemoveAll<IPlanRepository>();
                services.AddSingleton(InMemoryStore.WithDemoData(DateTime.UtcNow));
                services.AddSingleton<IStudySessionRepository, InMemoryStudySessionRepository>();
                services.AddSingleton<IBookRepository, InMemoryBookRepository>();
                services.AddSingleton<IPlanRepository, InMemoryPlanRepository>();
            });
        });
    private readonly HttpClient client;

    public ApiTests()
    {
        client = factory.CreateClient();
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
