using Astraeus.Blazor.Services;
using Microsoft.AspNetCore.Authentication;
using System.Net.Http.Headers;
using System.Runtime.Intrinsics.Arm;

namespace Astraeus.Blazor.Extensions
{
    public static class ServiceExtensions
    {
        public static IServiceCollection AddApiService(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddHttpClient<ApiService>(async (sp, client) =>
            {
                var apiBase = configuration.GetConnectionString("Api")
                    ?? throw new InvalidOperationException("API base address is not configured.");

                client.BaseAddress = new Uri(apiBase);

                var httpContext = sp.GetRequiredService<IHttpContextAccessor>().HttpContext;
                var token = await httpContext!.GetTokenAsync("access_token");

                if (!string.IsNullOrEmpty(token))
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            });

            return services;
        }
    }
}
