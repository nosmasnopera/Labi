using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace StudyTracker.Api.Hosting;

/// <summary>
/// Отмечает в описании API методы, для которых нужен токен входа.
/// Признак берётся с атрибута [Authorize] контроллера или метода.
/// </summary>
public class AuthorizeOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var method = context.MethodInfo;
        var needsToken = method.GetCustomAttributes<AuthorizeAttribute>(inherit: true).Any()
            || method.DeclaringType?.GetCustomAttributes<AuthorizeAttribute>(inherit: true).Any() == true;
        if (!needsToken) return;

        operation.Security ??= [];
        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
        });
    }
}
