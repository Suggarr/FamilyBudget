using FamilyBudget.API.Authentication;
using FamilyBudget.API.Filters;
using FamilyBudget.API.Hubs;
using FamilyBudget.API.Notifications;
using FamilyBudget.Application;
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Infrastructure;
using FamilyBudget.Persistence;
using FamilyBudget.Presentation.Telegram;
using Microsoft.AspNetCore.CookiePolicy;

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


services.AddControllers(options =>
{
    options.Filters.AddService<CsrfFilter>();
});
services.AddSignalR();
services.AddEndpointsApiExplorer();
services.AddSwaggerGen();

services.AddSingleton<IReceiptNotifier, ReceiptNotifier>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapGet("/api/auth/check", () => Results.NoContent()).RequireAuthorization();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseCookiePolicy(new CookiePolicyOptions
{
    HttpOnly = HttpOnlyPolicy.Always,
    MinimumSameSitePolicy = SameSiteMode.Lax,
    Secure = CookieSecurePolicy.Always
});

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<ReceiptHub>("/hubs/receipts");

app.Run();
