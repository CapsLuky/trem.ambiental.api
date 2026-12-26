using System.Text;
using API.TrenAmbiental.DTO;
using API.TrenAmbiental.WebApi.Configurations;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;

namespace API.TrenAmbiental.WebApi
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
            services.ResolverDependencias();
            services.AddHealthChecks();
            services.AddLocalization();
            services.AddScoped<Data.Mysql.Repositories.DatabaseSession>();
            services.AddScoped<Data.Mysql.Repositories.ProgramRepository>();
            services.AddScoped<Domain.Services.ProgramService>();
            services.Configure<ApiBehaviorOptions>(options => options.SuppressModelStateInvalidFilter = true);
            services.AddControllers(options => options.Filters.Add<Bases.TransactionFilter>())
                .AddNewtonsoftJson(options =>
                    options.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore);

            #region Token JWT

            var appSettingsSection = Configuration.GetSection("AppSettings");
            services.Configure<AppSettings>(appSettingsSection);

            var appSettings = appSettingsSection.Get<AppSettings>();
            if (appSettings.Secret?.Length is null or < 32) throw new System.InvalidOperationException("Set AppSettings__Secret (32+ characters)");
            var key = Encoding.UTF8.GetBytes(appSettings.Secret);

            services.AddAuthentication(x =>
            {
                x.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                x.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            }).AddJwtBearer(x =>
            {
                x.RequireHttpsMetadata = true;
                x.SaveToken = true;
                x.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey =
                        true, // Valida quem está emitindo, é o mesmo que está recebendo, com base na chave.
                    IssuerSigningKey = new SymmetricSecurityKey(key),

                    ValidateIssuer = true,
                    ValidIssuer = appSettings.Emissor,

                    ValidateAudience = true, ValidAudience = appSettings.ValidoEm
                    //ValidAudience = appSettings.ValidoEm,
                };
            });

            #endregion

            #region Versionamento

            services.AddApiVersioning(
                options =>
                {
                    options.AssumeDefaultVersionWhenUnspecified = true;
                    options.DefaultApiVersion = new ApiVersion(1, 0);
                    options.ReportApiVersions = true;
                });

            services.AddVersionedApiExplorer(
                options =>
                {
                    options.GroupNameFormat = "'v'VVV";
                    options.SubstituteApiVersionInUrl = true;
                });

            services.AdicionarSwaggerConfig();

            #endregion
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env, IApiVersionDescriptionProvider provider)
        {
            Demo.Initialize(Configuration);
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
                app.UsarSwaggerConfig(provider);
            }

            //app.UseHttpsRedirection();

            app.UseRequestLocalization(options =>
            {
                var cultures = new[] { "pt-BR", "pt", "en-US", "en" };
                options.SetDefaultCulture("pt-BR").AddSupportedCultures(cultures).AddSupportedUICultures(cultures);
                options.RequestCultureProviders = [new Microsoft.AspNetCore.Localization.AcceptLanguageHeaderRequestCultureProvider()];
                options.ApplyCurrentCultureToResponseHeaders = true;
            });
            app.UseRouting();

            app.UseAuthentication(); // JWT
            app.UseAuthorization();


            app.UseEndpoints(endpoints => { endpoints.MapHealthChecks("/health"); endpoints.MapControllers(); });
        }
    }
}