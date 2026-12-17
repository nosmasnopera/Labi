using StudyTracker.Api.Application;

namespace StudyTracker.Api.Tests.Fakes;

/// <summary>Пользователь текущего запроса в тестах: задаётся явно.</summary>
public class FakeCurrentUser(int id) : ICurrentUser
{
    public int Id { get; set; } = id;
}
