using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CriaderosDePollos.WebApi.Middleware
{
    public class ApiExceptionHandler : IExceptionHandler
    {
        private const int SqlForeignKeyViolation = 547;
        private readonly ILogger<ApiExceptionHandler> _logger;

        public ApiExceptionHandler(ILogger<ApiExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            _logger.LogError(exception, "Error no controlado en {Metodo} {Ruta}", httpContext.Request.Method, httpContext.Request.Path);

            var problem = Mapear(httpContext, exception);
            httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
            await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
            return true;
        }

        private static ProblemDetails Mapear(HttpContext httpContext, Exception exception)
        {
            if (exception is DbUpdateException dbEx && EsViolacionDeFk(dbEx))
            {
                if (HttpMethods.IsDelete(httpContext.Request.Method))
                {
                    return new ProblemDetails
                    {
                        Status = StatusCodes.Status409Conflict,
                        Title = "No se puede eliminar el registro",
                        Detail = "Tiene datos relacionados. Eliminá primero los registros que dependen de él."
                    };
                }
                return new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Referencia inválida",
                    Detail = "Uno de los IDs enviados no existe."
                };
            }

            return new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Error interno del servidor",
                Detail = "Ocurrió un error inesperado. Intentá nuevamente más tarde."
            };
        }

        private static bool EsViolacionDeFk(DbUpdateException ex)
        {
            for (var inner = ex.InnerException; inner is not null; inner = inner.InnerException)
            {
                var numero = inner.GetType().GetProperty("Number")?.GetValue(inner) as int?;
                if (numero == SqlForeignKeyViolation) return true;
            }
            return false;
        }
    }
}
