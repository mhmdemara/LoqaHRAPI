
using LoqaHR.Access.Tenant;
using LoqaHR.Dtos.Dtos.Response;
using LoqaHR.Services.Helpers;
using LoqaHR.Services.Logger;
using LoqaHRAPI.Extensions;
using Microsoft.Extensions.Primitives;
using System.Net;
using static LoqaHRAPI.Routes.APIRoutes;

namespace LoqaHRAPI.CustomExceptionMiddleware
{
    public class APIResponseMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger _loggr;
        private readonly ITenant _tenant;
        private readonly ILoggerManager _logger;

        public APIResponseMiddleware(RequestDelegate next, ITenant tenant, ILoggerManager logger, ILogger logeer)
        {
            _logger = logger;
            _next = next;
            _tenant = tenant;
            _loggr = logeer;
        }

        public async Task InvokeAsync(HttpContext httpContext)
        {
            try
            {
                if (httpContext.Request.Headers.Authorization.Any())
                {
                    var _tenantId = _tenant.SetDefualtTenant();

                    if (_tenantId != 0)
                        await _next(httpContext);
                    else
                    {
                        //_tenant.SetTenant(1);
                        //await _next(httpContext);
                        await HandleTenantErrorAsync(httpContext);
                    }
                }
                else
                {
                    await _next(httpContext);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Something went wrong: {ex}");
                _loggr.Log(LogLevel.Error, ex.ToString());
                await HandleExceptionAsync(httpContext, ex);
            }
        }
        private async Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            try
            {
                context.Response.ContentType = "application/json";
                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                string _exp = $"Error. {exception.Message} - {exception.InnerException?.Message} -  {exception.StackTrace}";
                await context.Response.WriteAsync(new ErrorResponse()
                {
                    IsSuccess = false,
                    StatusCode = context.Response.StatusCode,
                    Status = "Error",
                    Data = _exp
                }.ToString());
                _logger.LogError($"Something went wrong: {_exp}");
                _loggr.Log(LogLevel.Error, _exp.ToString());
                // await HandleExceptionAsync(context, exception);
                //AppLogHelper.CreateLogStatic("Exceptions", _exp);
            }
            catch (Exception ex)
            {
                string _expMsg = $"Error. {ex.Message} - {ex.InnerException?.Message} -  {ex.StackTrace}";

                _loggr.Log(LogLevel.Error, ex.ToString());
                _logger.LogError($"Something went wrong: {ex}");
                //AppLogHelper.CreateLogStatic("Exceptions", _expMsg);
                await HandleExceptionAsync(context, ex);
            }
        }

        private async Task HandleTenantErrorAsync(HttpContext context)
        {
            context.Response.ContentType = "application/json";
            context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
            await context.Response.WriteAsync(new ErrorResponse()
            {
                IsSuccess = false,
                StatusCode = context.Response.StatusCode,
                Status = "Error",
                Data = "Tenant id is required."
            }.ToString());
        }
    }
}
