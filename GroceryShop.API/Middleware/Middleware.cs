using GroceryShop.Application.Common;
using GroceryShop.Application.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace GroceryShop.API.Middleware;

// ============================================================
// Global Exception Handler
// ============================================================
public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    { _next = next; _logger = logger; }

    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await _next(ctx);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception for {Method} {Path}", ctx.Request.Method, ctx.Request.Path);
            await HandleExceptionAsync(ctx, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext ctx, Exception ex)
    {
        int statusCode = ex switch
        {
            UnauthorizedAccessException => 401,
            InvalidOperationException   => 400,
            ArgumentException           => 400,
            KeyNotFoundException        => 404,
            _                           => 500
        };

        var response = ApiResponse<object>.Fail(
            ex.Message.Contains("RAISERROR") || ex.Message.Contains("Cannot")
                ? ExtractSqlMessage(ex.Message)
                : (statusCode == 500 ? "An internal error occurred." : ex.Message),
            statusCode);

        ctx.Response.ContentType = "application/json";
        ctx.Response.StatusCode = statusCode;
        return ctx.Response.WriteAsync(JsonSerializer.Serialize(response,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    }

    private static string ExtractSqlMessage(string message)
    {
        // Extract the user-friendly part from SQL Server RAISERROR messages
        var idx = message.IndexOf("RAISERROR:");
        if (idx >= 0) return message[(idx + 10)..].Split('\n')[0].Trim();
        return message.Split('\n')[0].Trim();
    }
}

// ============================================================
// Dynamic Menu Permission Filter
// ============================================================
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public class RequireMenuPermissionAttribute : Attribute, IAsyncAuthorizationFilter
{
    private readonly string _menuController;
    private readonly string _action; // View, Add, Edit, Delete

    public RequireMenuPermissionAttribute(string menuController, string action = "View")
    {
        _menuController = menuController;
        _action = action;
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var currentUser = context.HttpContext.RequestServices.GetRequiredService<ICurrentUserService>();
        if (!currentUser.IsAuthenticated)
        {
            context.Result = new UnauthorizedObjectResult(
                ApiResponse<object>.Fail("Authentication required.", 401));
            return;
        }

        // SuperAdmin bypasses all permission checks
        if (currentUser.RoleName == "SuperAdmin") return;

        var menuService = context.HttpContext.RequestServices.GetRequiredService<IMenuService>();
        var menus = (await menuService.GetUserMenusAsync(currentUser.UserId)).Data;

        bool hasPermission = CheckPermission(menus, _menuController, _action);
        if (!hasPermission)
        {
            context.Result = new ObjectResult(
                ApiResponse<object>.Fail("You do not have permission to perform this action.", 403))
            { StatusCode = 403 };
        }
    }

    private bool CheckPermission(IEnumerable<Application.DTOs.MenuDto>? menus, string controller, string action)
    {
        if (menus == null) return false;
        foreach (var m in menus)
        {
            if (string.Equals(m.Controller, controller, StringComparison.OrdinalIgnoreCase))
            {
                return action switch
                {
                    "View"   => m.CanView,
                    "Add"    => m.CanAdd,
                    "Edit"   => m.CanEdit,
                    "Delete" => m.CanDelete,
                    _        => false
                };
            }
            if (m.Children.Any() && CheckPermission(m.Children, controller, action))
                return true;
        }
        return false;
    }
}

// ============================================================
// Request Logging Middleware
// ============================================================
public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    { _next = next; _logger = logger; }

    public async Task InvokeAsync(HttpContext ctx)
    {
        var start = DateTime.UtcNow;
        await _next(ctx);
        var elapsed = (DateTime.UtcNow - start).TotalMilliseconds;
        _logger.LogInformation("{Method} {Path} → {StatusCode} ({Elapsed:N0}ms)",
            ctx.Request.Method, ctx.Request.Path, ctx.Response.StatusCode, elapsed);
    }
}
