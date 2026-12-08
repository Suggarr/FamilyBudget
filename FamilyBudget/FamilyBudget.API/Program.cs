using FamilyBudget.Application;
using FamilyBudget.Infrastructure;
using FamilyBudget.Persistence;
using FamilyBudget.Presentation.Telegram;
using FamilyBudget.API.Authentication;
using Microsoft.AspNetCore.CookiePolicy;
using Microsoft.OpenApi.Models;


var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

var configuration = builder.Configuration;
var services = builder.Services;

services.AddApplication()
    .AddInfrastructure(configuration)
    .AddPersistence(configuration)
    .AddJwtAuthentication(builder.Configuration)
    .AddTelegramBot(configuration);

services.AddControllersWithViews();
services.AddEndpointsApiExplorer();
services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {   
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        In = ParameterLocation.Header,
        Description = "Введите токен JWT в формате: Bearer {токен}",
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapGet("/api/auth/check", () => Results.NoContent())
    .RequireAuthorization();
}

app.UseHttpsRedirection();
app.UseCookiePolicy(new CookiePolicyOptions
{
    HttpOnly = HttpOnlyPolicy.Always,
    MinimumSameSitePolicy = SameSiteMode.Lax,
    Secure = CookieSecurePolicy.Always
});
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
