using FamilyBudget.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;

namespace FamilyBudget.API.Authentication
{
    public static class AuthenticationExtensions
    {
        public static IServiceCollection AddJwtAuthentication(
            this IServiceCollection services, 
            IConfiguration configuration)
        {
            services.AddOptions<JwtOptions>()
                .Bind(configuration.GetSection("JwtSettings"))
                .ValidateDataAnnotations() // проверки на основе атрибутов в JwtOptions
                .Validate(
                    options => !string.IsNullOrWhiteSpace(options.SecretKey)
                        && Encoding.UTF8.GetByteCount(options.SecretKey) >= 32,
                    "JWT secret key must contain at least 32 bytes.")
                .ValidateOnStart();

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer();

            services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
                .Configure<IOptions<JwtOptions>>((options, jwtOptions) =>
                {
                    var jwt = jwtOptions.Value;
                    options.MapInboundClaims = false;

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = jwt.Issuer,

                        ValidateAudience = true,
                        ValidAudience = jwt.Audience,

                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.Zero,

                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SecretKey)),

                        ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 }
                    };

                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            var request = context.Request;

                            var allowAnonymous = context.HttpContext.GetEndpoint()
                                ?.Metadata.GetMetadata<IAllowAnonymous>() is not null;
                            
                            if (HttpMethods.IsGet(request.Method) &&
                                !request.Headers.ContainsKey("Authorization") &&
                                !allowAnonymous)
                            {
                                context.Token = context.Request.Cookies[CookieService.AccessTokenCookieName];
                            }
                            
                            return Task.CompletedTask;
                        }
                    };
                });
            
            services.AddAntiforgery(options =>
            {
                options.FormFieldName = "AntiForgeryToken";
                options.HeaderName = "X-CSRF-TOKEN";
                options.SuppressXFrameOptionsHeader = false;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.HttpOnly = true;
            });
            
            services.AddSingleton<CookieService>();
            
            return services;
        }
    }
}
