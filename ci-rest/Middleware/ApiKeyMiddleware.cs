using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using System.Threading.Tasks;

namespace MyApi.Middleware
{
    public class ApiKeyMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly string? _validApiKey;
        private readonly string? _validApiSecret;
        private const string APIKEY_HEADER = "apikey";
        private const string APISECRET_HEADER = "apisecret";

        public ApiKeyMiddleware(RequestDelegate next, IConfiguration configuration)
        {
            _next = next;
            _validApiKey = configuration["APICredential:API_KEY"] ?? throw new ArgumentNullException(nameof(configuration));
            _validApiSecret = configuration["APICredential:API_SECRET"] ?? throw new ArgumentNullException(nameof(configuration));
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (!context.Request.Headers.TryGetValue(APIKEY_HEADER, out var extractedApiKey) ||
                !context.Request.Headers.TryGetValue(APISECRET_HEADER, out var extractedApiSecret))
            {
                await ReturnUnauthorizedResponse(context, "Api Key and Secret are missing");
                return;
            }

            if (!_validApiKey.Equals(extractedApiKey) || !_validApiSecret.Equals(extractedApiSecret))
            {
                await ReturnUnauthorizedResponse(context, "Unauthorized");
                return;
            }

            // Call the next middleware in the pipeline
            await _next(context);
        }

        private static Task ReturnUnauthorizedResponse(HttpContext context, string message)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/json";

            var response = new
            {
                success = false,
                error = message
            };

            // Serialize response using Newtonsoft.Json
            var jsonResponse = JsonConvert.SerializeObject(response);
            return context.Response.WriteAsync(jsonResponse);
        }
    }
}
