using Astraeus.Api.Services;

namespace Astraeus.Api.Middlewares
{
    public sealed class UserSyncMiddleware
    {
        private readonly RequestDelegate _next;

        public UserSyncMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, UserService userService)
        {
            var principal = context.User;

            if (principal?.Identity?.IsAuthenticated == true)
            {
                await userService.UpsertUserAsync(principal);
            }

            await _next(context);
        }
    }
}
