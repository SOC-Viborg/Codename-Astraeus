using Astraeus.Api.Extensions;
using Astraeus.Api.Middlewares;

namespace Astraeus.Api
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            builder.AddServiceDefaults();

            // Add services to the container.

            builder.Services.AddControllers();

            builder.Services.AddOidcAuthentication(builder.Configuration);
            builder.Services.AddSwaggerServices(builder.Configuration);
            builder.Services.AddDatabaseServices(builder.Configuration);

            builder.Services.AddApiConfiguration(builder.Configuration);
            builder.Services.AddApiRepositories();
            builder.Services.AddApiServices();

            builder.Services.AddHttpContextAccessor();

            var app = builder.Build();

            app.MapDefaultEndpoints();

            // Configure the HTTP request pipeline.

            app.UseHttpsRedirection();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseSwaggerServices();

            // Global exception handling middleware
            app.UseMiddleware<ApiExceptionMiddleware>();

            // User synchronization middleware
            app.UseMiddleware<UserSyncMiddleware>();

            app.MapControllers();

            app.Run();
        }
    }
}
