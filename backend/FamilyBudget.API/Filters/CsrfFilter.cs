using FamilyBudget.API.Controllers;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FamilyBudget.API.Filters;

public class CsrfFilter(IAntiforgery antiforgery) : IAsyncAuthorizationFilter
{
    private static readonly HashSet<string> SafeMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        "GET",
        "HEAD",
        "OPTIONS",
        "TRACE"
    };
    
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var request = context.HttpContext.Request;
        if (SafeMethods.Contains(request.Method))
        {
            return;
        }
        if (context.ActionDescriptor is not ControllerActionDescriptor action)
            return;
        
        var controller = action.ControllerTypeInfo.AsType();
        var method = action.MethodInfo.Name;

        if (controller == typeof(AuthController) && 
            method == nameof(AuthController.Register))
        {
            return;
        }
        try
        {
            await antiforgery.ValidateRequestAsync(context.HttpContext);
        }
        catch (AntiforgeryValidationException)
        {
            context.Result = new BadRequestObjectResult(new
            {
                error = "Invalid or missing CSRF token."
            });
        }
    }
}