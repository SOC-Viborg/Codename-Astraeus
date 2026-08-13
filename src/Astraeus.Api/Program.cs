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

            builder.Services.AddSwaggerServices();
            builder.Services.AddDatabaseServices(builder.Configuration);

            builder.Services.AddApiRepositories();
            builder.Services.AddApiServices();

            var app = builder.Build();

            app.MapDefaultEndpoints();

            // Configure the HTTP request pipeline.

            app.UseHttpsRedirection();

            app.UseAuthorization();

            app.UseSwaggerServices();

            // Global exception handling middleware
            app.UseMiddleware<ApiExceptionMiddleware>();

            app.MapControllers();

            app.Run();
        }
    }
}
