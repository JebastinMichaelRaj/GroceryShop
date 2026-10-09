using GroceryShop.Application.DTOs;
using GroceryShop.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;
using Dapper;

namespace GroceryShop.Web.Controllers;

[Authorize]
public class CategoriesController : BaseWebController
{
    private readonly ICategoryService _categories;
    private readonly IMenuService _menus;

    public CategoriesController(ICategoryService categories, IMenuService menus)
    { _categories = categories; _menus = menus; }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var data = await _categories.GetCategoriesAsync(false, ct);
        ViewBag.NavMenus = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        return View(data.Data);
    }

    [HttpGet]
    public IActionResult Create() => View();

    [HttpPost]
    public async Task<IActionResult> Create(CreateCategoryRequest model, CancellationToken ct)
    {
        var res = await _categories.CreateCategoryAsync(model, CurrentUserId, ct);
        if (res.Success) return RedirectToAction("Index");
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var data = await _categories.GetCategoryByIdAsync(id, ct);
        return View(data.Data);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, UpdateCategoryRequest model, CancellationToken ct)
    {
        await _categories.UpdateCategoryAsync(id, model, CurrentUserId, ct);
        return RedirectToAction("Index");
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _categories.DeleteCategoryAsync(id, CurrentUserId, ct);
        return RedirectToAction("Index");
    }
}

[Authorize]
public class CouponsController : BaseWebController
{
    private readonly ICouponService _coupons;
    private readonly IMenuService _menus;

    public CouponsController(ICouponService coupons, IMenuService menus)
    { _coupons = coupons; _menus = menus; }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var data = await _coupons.GetCouponsAsync(null, ct);
        ViewBag.NavMenus = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        return View(data.Data);
    }

    [HttpGet]
    public IActionResult Create() => View();

    [HttpPost]
    public async Task<IActionResult> Create(CreateCouponRequest model, CancellationToken ct)
    {
        await _coupons.CreateCouponAsync(model, CurrentUserId, ct);
        return RedirectToAction("Index");
    }

    [HttpPost]
    public async Task<IActionResult> Toggle(int id, bool active, CancellationToken ct)
    {
        await _coupons.ToggleCouponAsync(id, active, ct);
        return RedirectToAction("Index");
    }
}

[Authorize(Roles = "SuperAdmin,Admin")]
public class MenusController : BaseWebController
{
    private readonly IMenuService _menus;

    public MenusController(IMenuService menus)
    { _menus = menus; }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var data = await _menus.GetAllMenusAsync(ct);
        ViewBag.NavMenus = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        return View(data.Data);
    }

    [HttpGet] public IActionResult Create() => View();
    [HttpGet] public IActionResult Edit(int id) => View();
    [HttpPost] public IActionResult Delete(int id) => RedirectToAction("Index");
}

[Authorize(Roles = "SuperAdmin,Admin")]
public class PermissionsController : BaseWebController
{
    private readonly IMenuService _menus;

    public PermissionsController(IMenuService menus)
    { _menus = menus; }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var data = await _menus.GetRolePermissionsAsync(1, ct);
        ViewBag.NavMenus = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        return View(data.Data);
    }

    [HttpGet] public IActionResult Edit(int id) => View();
    [HttpPost] public async Task<IActionResult> Save(SavePermissionRequest model, CancellationToken ct) 
    {
        await _menus.SavePermissionAsync(model, CurrentUserId, ct);
        return RedirectToAction("Index");
    }
}

[Authorize(Roles = "SuperAdmin,Admin")]
public class AuditController : BaseWebController
{
    private readonly IAuditService _audit;
    private readonly IMenuService _menus;

    public AuditController(IAuditService audit, IMenuService menus)
    { _audit = audit; _menus = menus; }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var data = await _audit.GetAuditLogsAsync(null, null, null, null, 1, 50, ct);
        ViewBag.NavMenus = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        return View(data.Data);
    }
}

[Authorize]
public class CustomersController : BaseWebController
{
    private readonly IMenuService _menus;
    private readonly IConfiguration _config;
    public CustomersController(IMenuService menus, IConfiguration config) { _menus = menus; _config = config; }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewBag.NavMenus = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        var data = await conn.QueryAsync("usp_GetCustomers", new { Page = 1, PageSize = 100 }, commandType: System.Data.CommandType.StoredProcedure);
        return View(data);
    }

    [HttpGet] public IActionResult Create() => View();
    [HttpGet] public IActionResult Edit(int id) => View();
    [HttpPost] public IActionResult Delete(int id) => RedirectToAction("Index");
}

[Authorize]
public class StaffController : BaseWebController
{
    private readonly IMenuService _menus;
    private readonly IConfiguration _config;
    public StaffController(IMenuService menus, IConfiguration config) { _menus = menus; _config = config; }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewBag.NavMenus = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        var data = await conn.QueryAsync("usp_GetStaffProfiles", commandType: System.Data.CommandType.StoredProcedure);
        return View(data);
    }

    [HttpGet] public IActionResult Create() => View();
    [HttpGet] public IActionResult Edit(int id) => View();
    [HttpPost] public IActionResult Delete(int id) => RedirectToAction("Index");
}

[Authorize]
public class PricingRulesController : BaseWebController
{
    private readonly IMenuService _menus;
    private readonly IConfiguration _config;
    public PricingRulesController(IMenuService menus, IConfiguration config) { _menus = menus; _config = config; }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewBag.NavMenus = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        var data = await conn.QueryAsync("SELECT * FROM PricingRules ORDER BY RuleId DESC");
        return View(data);
    }

    [HttpGet] public IActionResult Create() => View();
    [HttpGet] public IActionResult Edit(int id) => View();
    [HttpPost] public IActionResult Delete(int id) => RedirectToAction("Index");
}
