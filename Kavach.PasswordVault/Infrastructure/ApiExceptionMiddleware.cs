using System.Text.Json;using Kavach.PasswordVault.Domain.Contracts;
namespace Kavach.PasswordVault.Infrastructure;
public sealed class ApiExceptionMiddleware(RequestDelegate next,ILogger<ApiExceptionMiddleware> logger)
{
 public async Task Invoke(HttpContext context){context.TraceIdentifier=Guid.NewGuid().ToString();try{await next(context);}catch(Exception ex){var (status,code,message)=ex switch{ArgumentException=>(422,"VALIDATION_ERROR","Request could not be accepted"),InvalidOperationException when ex.Message=="PLAN_LIMIT"=>(409,"PLAN_LIMIT","Plan limit reached"),InvalidOperationException when ex.Message=="VERSION_CONFLICT"=>(412,"VERSION_CONFLICT","Request could not be accepted"),UnauthorizedAccessException=>(403,"STEP_UP_REQUIRED","Recent authentication required"),_ =>(500,"INTERNAL_ERROR","An unexpected error occurred")};if(status==500)logger.LogError(ex,"Unhandled Password Vault API exception");context.Response.StatusCode=status;context.Response.ContentType="application/json";await context.Response.WriteAsync(JsonSerializer.Serialize(new ApiErrorEnvelope(new ApiError(code,message,Guid.TryParse(context.TraceIdentifier,out var rid)?rid:Guid.NewGuid()))));}
 }
}
