using GroceryShop.Application.Interfaces;
using GroceryShop.Infrastructure.Data;
using GroceryShop.Infrastructure.Repositories;
using GroceryShop.Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;

namespace GroceryShop.Infrastructure;

public static class InfrastructureRegistration
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        // DB connection
        services.AddSingleton<IDbConnectionFactory, SqlConnectionFactory>();

        // Repositories
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ITokenRepository, TokenRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<ICouponRepository, CouponRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<IFeedbackRepository, FeedbackRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IMenuRepository, MenuRepository>();
        services.AddScoped<ISettingsRepository, SettingsRepository>();
        services.AddScoped<IAuditRepository, AuditRepository>();

        // Application services
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<ICouponService, CouponService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IFeedbackService, FeedbackService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IMenuService, MenuService>();
        services.AddScoped<ISettingsService, SettingsService>();
        services.AddScoped<IAuditService, AuditService>();

        // Infrastructure services
        services.AddSingleton<IJwtService, JwtService>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddSingleton<GroceryShop.Application.Interfaces.IExcelService, ExcelService>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();

        // Current user from JWT
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        return services;
    }
}

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _http;

    public CurrentUserService(IHttpContextAccessor http) => _http = http;

    public int UserId => int.TryParse(
        _http.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ??
        _http.HttpContext?.User.FindFirst("sub")?.Value, out var id) ? id : 0;

    public string Email => _http.HttpContext?.User.FindFirst(ClaimTypes.Email)?.Value ?? "";
    public string RoleName => _http.HttpContext?.User.FindFirst(ClaimTypes.Role)?.Value ?? "";
    public bool IsAuthenticated => _http.HttpContext?.User.Identity?.IsAuthenticated ?? false;
    public string? IPAddress => _http.HttpContext?.Connection.RemoteIpAddress?.ToString();
}
