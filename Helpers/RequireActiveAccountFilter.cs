using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using PruebaASP.Models;

namespace PruebaASP.Helpers;

// Corta la sesión de inmediato si la cuenta ya no está "Activa" (por ejemplo, si un
// Admin la desactivó mientras el usuario seguía con su cookie de sesión vigente).
public class RequireActiveAccountFilter : IAsyncActionFilter
{
    private readonly ApplicationDbContext _context;

    public RequireActiveAccountFilter(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var userIdStr = context.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (int.TryParse(userIdStr, out int userId))
        {
            var usuario = _context.Usuarios.Find(userId);

            if (usuario == null || usuario.Estado != "Activa")
            {
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

                bool esAjax = context.HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest";
                if (esAjax)
                {
                    context.Result = new UnauthorizedObjectResult(new
                    {
                        success = false,
                        sessionInvalid = true,
                        message = "Tu cuenta ya no está activa. Vuelve a iniciar sesión."
                    });
                }
                else
                {
                    context.Result = new RedirectResult("/Login");
                }
                return;
            }
        }

        await next();
    }
}
