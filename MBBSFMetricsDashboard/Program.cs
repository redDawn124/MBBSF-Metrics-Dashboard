using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.EntityFrameworkCore;
using MBBSFMetricsDashboard.Data;
using MBBSFMetricsDashboard.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();

// The admin Edit Data form falls back to posting every row as individual form
// values, so the default limit of 1024 rejected real Coursera exports with an
// HTTP 400 ("Form value count limit exceeded"). The JSON save path avoids this
// limit, but the ceiling is still configurable for the no-JavaScript fallback.
builder.Services.Configure<FormOptions>(builder.Configuration.GetSection("Form"));
builder.Services.AddDbContext<DashboardDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Dashboard")));
builder.Services.AddScoped<DashboardViewModelService>();
builder.Services.AddScoped<DashboardDataEditService>();
builder.Services.AddSingleton<AccountService>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Staff/Login";
        options.AccessDeniedPath = "/Staff/AccessDenied";
        options.Cookie.Name = "MBBSF.Session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = false;
        options.Events.OnValidatePrincipal = async context =>
        {
            var idValue = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var version = context.Principal?.FindFirst("mbbsf_version")?.Value;
            var role = context.Principal?.FindFirst(ClaimTypes.Role)?.Value;
            var accounts = context.HttpContext.RequestServices.GetRequiredService<AccountService>();
            if (!Guid.TryParse(idValue, out var id) || !accounts.IsSessionValid(id, version, role))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    await DashboardDatabaseInitializer.InitializeAsync(scope.ServiceProvider, app.Environment);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.Use(async (context, next) =>
{
    var action = context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>();
    var accountId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    if (action is not null && context.User.Identity?.IsAuthenticated == true &&
        Guid.TryParse(accountId, out var id) &&
        context.RequestServices.GetRequiredService<AccountService>().NeedsPasswordChange(id) &&
        !(action.ControllerName == "Account" && action.ActionName == "ChangePassword") &&
        !(action.ControllerName == "Staff" && action.ActionName == "Logout") &&
        !(action.ControllerName == "Admin" && action.ActionName == "Logout"))
    {
        context.Response.Redirect("/Account/ChangePassword");
        return;
    }
    await next();
});

app.MapStaticAssets();
app.MapControllerRoute(name: "default", pattern: "{controller=Login}/{action=Index}/{id?}")
    .WithStaticAssets();
app.Run();
