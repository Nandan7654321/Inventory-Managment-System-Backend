using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Inventory_Managment_System_Backend.Exceptions
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            int statusCode;
            string message;

            if (exception is AppException appException)
            {
                statusCode = appException.StatusCode;
                message = appException.Message;
            }
            else if (IsSqlError(exception, 2601, 2627))
            {
                statusCode = 409;
                message = "A record with the same unique value already exists.";
            }
            else if (IsSqlError(exception, 547))
            {
                statusCode = 409;
                message = "This record is linked to other data, so the change was not allowed.";
            }
            else
            {
                _logger.LogError(exception, "Unexpected error");
                statusCode = 500;
                message = "Something went wrong on the server.";
            }

            httpContext.Response.StatusCode = statusCode;
            await httpContext.Response.WriteAsJsonAsync(new { message }, cancellationToken);

            return true;
        }

        // SQL Server error numbers: 2601 and 2627 = duplicate in a unique index,
        // 547 = foreign key conflict
        private static bool IsSqlError(Exception exception, params int[] errorNumbers)
        {
            if (exception is DbUpdateException dbException &&
                dbException.InnerException is SqlException sqlException)
            {
                return errorNumbers.Contains(sqlException.Number);
            }

            return false;
        }
    }
}