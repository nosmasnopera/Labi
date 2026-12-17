using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace StudyTracker.Api.Hosting;

/// <summary>
/// Ответ на запрос, данные которого не удалось разобрать, — например, дата не в формате «ГГГГ-ММ-ДД».
/// Стандартные сообщения привязки данных приходят на английском, поэтому текст заменяется общим.
/// </summary>
public static class InvalidModelResponse
{
    private const string Message = "Значение указано неверно или отсутствует";

    public static IActionResult Create(ActionContext context)
    {
        var errors = new Dictionary<string, string[]>();
        foreach (var (key, state) in context.ModelState)
        {
            if (state.Errors.Count == 0) continue;

            // Ключ ошибки разбора JSON выглядит как «$.date» — оставляем только имя поля.
            var field = key.StartsWith("$.") ? key[2..] : key;
            errors[field] = [Message];
        }

        var problemDetails = new ValidationProblemDetails(errors)
        {
            Title = "Проверка данных не пройдена",
            Status = StatusCodes.Status400BadRequest,
        };
        return new BadRequestObjectResult(problemDetails);
    }
}
