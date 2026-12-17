using StudyTracker.Api.Application.Contracts;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Application;

/// <summary>Сценарии работы с занятиями: начать, завершить, получить историю и статистику.</summary>
public class StudySessionService(
    IStudySessionRepository sessions,
    IBookRepository books,
    TimeProvider clock,
    ICurrentUser user)
{
    /// <summary>История занятий пользователя — одна страница.</summary>
    public async Task<PagedResult<StudySessionDto>> GetPageAsync(PagedQuery query, CancellationToken cancellationToken)
    {
        var page = await sessions.GetPageAsync(user.Id, query, cancellationToken);
        var bookIds = page.Items
            .Where(session => session.BookId is not null)
            .Select(session => session.BookId!.Value)
            .Distinct()
            .ToList();
        var titles = await books.GetTitlesAsync(user.Id, bookIds, cancellationToken);
        var now = UtcNow;

        var items = page.Items
            .Select(session => StudySessionDto.From(session, session.BookId is int id ? titles.GetValueOrDefault(id) : null, now))
            .ToList();
        return new PagedResult<StudySessionDto>(items, page.Page, page.PageSize, page.TotalCount);
    }

    /// <summary>Одно занятие пользователя по идентификатору.</summary>
    public async Task<StudySessionDto> GetAsync(int id, CancellationToken cancellationToken)
    {
        var session = await FindAsync(id, cancellationToken);
        var titles = await GetBookTitlesAsync(session, cancellationToken);
        return StudySessionDto.From(session, session.BookId is int bookId ? titles.GetValueOrDefault(bookId) : null, UtcNow);
    }

    /// <summary>Незавершённое занятие или null.</summary>
    public async Task<StudySessionDto?> GetActiveAsync(CancellationToken cancellationToken)
    {
        var session = await sessions.GetActiveAsync(user.Id, cancellationToken);
        if (session is null) return null;

        var titles = await GetBookTitlesAsync(session, cancellationToken);
        return StudySessionDto.From(session, session.BookId is int bookId ? titles.GetValueOrDefault(bookId) : null, UtcNow);
    }

    /// <summary>Статистика по завершённым занятиям. Начало периода приходит с часовым поясом: сервер не знает местное время пользователя.</summary>
    public async Task<SessionStatsDto> GetStatsAsync(DateTimeOffset? from, CancellationToken cancellationToken)
    {
        if (from is null) throw new ValidationException("from", "Укажите начало периода");

        var totals = await sessions.GetTotalsAsync(user.Id, from.Value.UtcDateTime, cancellationToken);
        return new SessionStatsDto(totals.PeriodSeconds, totals.TotalSeconds, totals.FinishedCount);
    }

    /// <summary>Начать занятие. Одновременно может идти только одно занятие.</summary>
    public async Task<StudySessionDto> StartAsync(StartSessionRequest request, CancellationToken cancellationToken)
    {
        string? bookTitle = null;
        if (request.BookId is int bookId)
        {
            // Книга должна существовать у этого пользователя.
            var titles = await books.GetTitlesAsync(user.Id, [bookId], cancellationToken);
            if (!titles.ContainsKey(bookId)) throw new ValidationException("bookId", "Книга не найдена");
            bookTitle = titles[bookId];
        }

        if (await sessions.GetActiveAsync(user.Id, cancellationToken) is not null)
            throw new ConflictException("Уже есть незавершённое занятие. Сначала завершите его");

        var session = StudySession.Start(request.Note, request.BookId, UtcNow);
        session.UserId = user.Id;
        await sessions.AddAsync(session, cancellationToken);
        return StudySessionDto.From(session, bookTitle, UtcNow);
    }

    /// <summary>Завершить занятие.</summary>
    public async Task<StudySessionDto> FinishAsync(int id, CancellationToken cancellationToken)
    {
        var session = await FindAsync(id, cancellationToken);
        session.Finish(UtcNow);
        await sessions.UpdateAsync(session, cancellationToken);

        var titles = await GetBookTitlesAsync(session, cancellationToken);
        return StudySessionDto.From(session, session.BookId is int bookId ? titles.GetValueOrDefault(bookId) : null, UtcNow);
    }

    /// <summary>Удалить запись о занятии.</summary>
    public async Task RemoveAsync(int id, CancellationToken cancellationToken)
    {
        var session = await FindAsync(id, cancellationToken);
        await sessions.DeleteAsync(session, cancellationToken);
    }

    // Запись ищется только среди записей пользователя: чужие записи для него не существуют.
    private async Task<StudySession> FindAsync(int id, CancellationToken cancellationToken)
    {
        return await sessions.GetByIdAsync(user.Id, id, cancellationToken)
            ?? throw new NotFoundException($"Занятие #{id} не найдено");
    }

    private Task<IReadOnlyDictionary<int, string>> GetBookTitlesAsync(StudySession session, CancellationToken cancellationToken)
    {
        return books.GetTitlesAsync(user.Id, session.BookId is int bookId ? [bookId] : [], cancellationToken);
    }

    private DateTime UtcNow => clock.GetUtcNow().UtcDateTime;
}
