using DaftarMan.Data;
using DaftarMan.Models;
using DaftarMan.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;

var publishedRoot = Directory.Exists(Path.Combine(AppContext.BaseDirectory, "wwwroot")) ? AppContext.BaseDirectory : Directory.GetCurrentDirectory();
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args.Where(a => a != "--schema" && a != "--migrate-office").ToArray(), ContentRootPath = publishedRoot });
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
#if PRODUCTION_RELEASE
var labEnabled = false;
if (!builder.Environment.IsProduction()) throw new InvalidOperationException("This package requires Production.");
builder.Services.AddSingleton(new AcceptanceLabMode(false));
#else
var labEnabled = builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Lab:Enabled");
if (labEnabled) {
    var labRoot = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "AcceptanceLab");
    Directory.CreateDirectory(labRoot);
    builder.Configuration["Database:Provider"] = "Sqlite";
    builder.Configuration["Database:Initialize"] = "true";
    builder.Configuration["Storage:Path"] = labRoot;
    builder.Configuration["ConnectionStrings:Default"] = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = Path.Combine(labRoot,"acceptance.db") }.ToString();
}
builder.Services.AddSingleton(new AcceptanceLabMode(labEnabled));
builder.Services.AddScoped<AcceptanceLab>();
#endif
if (builder.Environment.IsProduction()) {
    if (builder.Configuration["Database:Provider"] != "SqlServer" || builder.Configuration.GetValue<bool>("Database:Initialize"))
        throw new InvalidOperationException("Production requires SqlServer and Database:Initialize=false.");
    var connection = builder.Configuration.GetConnectionString("Default");
    if (string.IsNullOrWhiteSpace(connection) || connection.Contains("YOUR_", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Configure ConnectionStrings:Default in appsettings.Production.json.");
    if (!args.Contains("--schema") && (string.IsNullOrWhiteSpace(builder.Configuration["AllowedHosts"]) || builder.Configuration["AllowedHosts"] == "*" || builder.Configuration["AllowedHosts"]!.Contains("YOUR_")))
        throw new InvalidOperationException("Configure AllowedHosts with the production DNS hostname.");
}
var dataRoot = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
if (!string.IsNullOrWhiteSpace(builder.Configuration["Storage:Path"]))
    dataRoot = Path.GetFullPath(builder.Configuration["Storage:Path"]!, builder.Environment.ContentRootPath);
else if (builder.Configuration["Database:Provider"] != "SqlServer") {
    var source = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(builder.Configuration.GetConnectionString("Default")!).DataSource;
    if (!string.IsNullOrEmpty(source) && source != ":memory:")
        dataRoot = Path.GetDirectoryName(Path.GetFullPath(source, builder.Environment.ContentRootPath))!;
}
Directory.CreateDirectory(dataRoot);
builder.Services.AddSingleton(new AppStorage(dataRoot));
var protection = builder.Services.AddDataProtection().SetApplicationName("DaftarMan").PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(dataRoot,"keys")));
if (OperatingSystem.IsWindows()) protection.ProtectKeysWithDpapi();
builder.Services.AddDbContext<AppDb>(o => {
    var cs = builder.Configuration.GetConnectionString("Default")!;
    if (builder.Configuration["Database:Provider"] == "SqlServer") o.UseSqlServer(cs, p => p.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery));
    else {
        var sqlite = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(cs);
        if (!string.IsNullOrEmpty(sqlite.DataSource) && sqlite.DataSource != ":memory:" && !Path.IsPathRooted(sqlite.DataSource))
            sqlite.DataSource = Path.Combine(builder.Environment.ContentRootPath, sqlite.DataSource);
        o.UseSqlite(sqlite.ToString(), p => p.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery));
    }
});
builder.Services.AddIdentity<Person, IdentityRole>(o => {
    o.Password.RequiredLength = 10;
    o.Lockout.MaxFailedAccessAttempts = 5;
    o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
}).AddEntityFrameworkStores<AppDb>().AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(o => {
    if (labEnabled) o.Cookie.Name = "DaftarMan.AcceptanceLab";
    o.LoginPath = "/Account/Login";
    o.AccessDeniedPath = "/Account/Denied";
    o.Cookie.HttpOnly = true;
    if (builder.Environment.IsProduction()) o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
});
builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()))
    .AddMvcOptions(o => o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);
builder.Services.AddScoped<Workflow>();
builder.Services.AddScoped<UnifiedOffice>();
var app = builder.Build();
if (labEnabled) app.Use(async (context, next) => {
    var address = context.Connection.RemoteIpAddress;
    if (address == null || !System.Net.IPAddress.IsLoopback(address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address)) { context.Response.StatusCode = 404; return; }
    context.Response.Headers.CacheControl = "no-cache, no-store";
    context.Response.Headers.Pragma = "no-cache";
    await next();
});
if (!app.Environment.IsDevelopment()) { app.UseExceptionHandler("/Account/Error"); app.UseHsts(); app.UseHttpsRedirection(); }
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Activities}/{action=Index}/{id?}");
using (var scope = app.Services.CreateScope()) {
    var db = scope.ServiceProvider.GetRequiredService<AppDb>();
    if (args.Contains("--schema")) { Console.WriteLine(db.Database.GenerateCreateScript()); return; }
    if (app.Configuration.GetValue<bool>("Database:Initialize")) {
        await db.Database.EnsureCreatedAsync();
        if (db.Database.IsSqlite()) await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Data","calendar-sqlite.sql")));
    }
    if (args.Contains("--migrate-office")) { await scope.ServiceProvider.GetRequiredService<UnifiedOffice>().Migrate(); Console.WriteLine("Unified office migration completed."); return; }
    var users = scope.ServiceProvider.GetRequiredService<UserManager<Person>>();
    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var role in new[] { "Admin", "Manager", "Employee" }) if (!await roles.RoleExistsAsync(role)) await roles.CreateAsync(new IdentityRole(role));
    var password = app.Configuration["Bootstrap:Password"];
    if (!labEnabled && !await db.Users.AnyAsync() && !string.IsNullOrWhiteSpace(password)) {
        var admin = new Person { UserName = "admin", DisplayName = "مدیر دفتر", Department = "مدیریت" };
        var result = await users.CreateAsync(admin, password);
        if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
        await users.AddToRoleAsync(admin, "Admin");
    }
#if !PRODUCTION_RELEASE
    if (labEnabled) await scope.ServiceProvider.GetRequiredService<AcceptanceLab>().Initialize();
#endif
}
app.Run();
