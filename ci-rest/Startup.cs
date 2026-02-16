using Microsoft.EntityFrameworkCore;
using MyApi.Model;
using MyApi.Services;

namespace MyApi
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(Configuration.GetConnectionString("DefaultConnection")));
            
            // HTTP Client
            services.AddHttpClient();

            // Register the background service
            services.AddHostedService<StartupBackgroundService>();

            // Add controllers to the services collection
            services.AddControllers();

            services.AddHealthChecks();

            // Register the CORS service and define the policy
            services.AddCors(options =>
            {
                options.AddPolicy("AllowAll",
                    builder =>
                    {
                        builder.AllowAnyOrigin()
                               .AllowAnyMethod()
                               .AllowAnyHeader();
                    });
            });
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                // Global Exception Handling and HSTS
                app.UseExceptionHandler("/error");
                app.UseHsts();
            }

            // Redirect all HTTP traffic to HTTPS
            app.UseHttpsRedirection();

            // Routing
            app.UseRouting();

            // apply middleware to check apikey and apiscret
            app.UseMiddleware<MyApi.Middleware.ApiKeyMiddleware>();
            
            // Enable CORS using the defined policy
            app.UseCors("AllowAll");

            app.UseAuthorization();

            // Map endpoints
            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
                endpoints.MapHealthChecks("/health"); // Health check endpoint
            });
        }
    }
}