using CampusIdentitySystem.Data;
using CampusIdentitySystem.Localization;
using CampusIdentitySystem.Models;
using CampusIdentitySystem.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.WebEncoders;
using System.Text.Encodings.Web;
using System.Text.Unicode;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// 1. Дерекқор: SQLite + Entity Framework Core
// ---------------------------------------------------------------------------
builder.Services.AddDbContext<AppDbContext>((services, options) =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var environment = services.GetRequiredService<IWebHostEnvironment>();
    var connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

    // Салыстырмалы файл жолын жоба қалтасына қатысты шешеміз (dotnet run, dotnet ef және VS үшін бірдей).
    var sqlite = new SqliteConnectionStringBuilder(connectionString);
    if (!Path.IsPathRooted(sqlite.DataSource) && sqlite.DataSource != ":memory:")
    {
        sqlite.DataSource = Path.Combine(environment.ContentRootPath, sqlite.DataSource);
    }

    options.UseSqlite(sqlite.ToString());
});

// ---------------------------------------------------------------------------
// 2. Локализация (kk-KZ әдепкі, ru-RU, en-US)
// ---------------------------------------------------------------------------
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var cultures = CultureSettings.SupportedCultures();
    options.DefaultRequestCulture = new RequestCulture(CultureSettings.DefaultCulture);
    options.SupportedCultures = cultures;
    options.SupportedUICultures = cultures;
    // Тіл тек cookie арқылы таңдалады; браузер тілі әдепкі қазақ тілін ауыстырмайды.
    options.RequestCultureProviders = [new CookieRequestCultureProvider()];
});

// ---------------------------------------------------------------------------
// 3. ASP.NET Core Identity
// ---------------------------------------------------------------------------
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireDigit = true;
        options.Password.RequireNonAlphanumeric = true;

        options.User.RequireUniqueEmail = true;

        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<LocalizedIdentityErrorDescriber>()
    .AddClaimsPrincipalFactory<AppClaimsPrincipalFactory>();

// Жойылған немесе өзгертілген аккаунттың cookie-і тез арада жарамсыз болуы үшін.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromMinutes(1));

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.Name = "CampusIdentity.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "CampusIdentity.Antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

// ---------------------------------------------------------------------------
// 4. MVC + DataAnnotations локализациясы
// ---------------------------------------------------------------------------
builder.Services
    .AddControllersWithViews()
    .AddViewLocalization()
    .AddDataAnnotationsLocalization(options =>
        options.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(SharedResource)));

// Модель байланыстыру (model binding) хабарламаларын да аударамыз.
builder.Services.AddOptions<MvcOptions>().Configure<IStringLocalizerFactory>((options, factory) =>
{
    var localizer = factory.Create(typeof(SharedResource));
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustNotBeNullAccessor(field => localizer["Validation_Required", field]);
    messages.SetMissingBindRequiredValueAccessor(field => localizer["Validation_Required", field]);
    messages.SetMissingKeyOrValueAccessor(() => localizer["Validation_ValueRequired"]);
    messages.SetAttemptedValueIsInvalidAccessor((_, field) => localizer["Validation_Invalid", field]);
    messages.SetUnknownValueIsInvalidAccessor(field => localizer["Validation_Invalid", field]);
    messages.SetValueIsInvalidAccessor(_ => localizer["Validation_ValueInvalid"]);
    messages.SetValueMustBeANumberAccessor(field => localizer["Validation_Invalid", field]);
    messages.SetNonPropertyAttemptedValueIsInvalidAccessor(_ => localizer["Validation_ValueInvalid"]);
    messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => localizer["Validation_ValueInvalid"]);
    messages.SetNonPropertyValueMustBeANumberAccessor(() => localizer["Validation_ValueInvalid"]);
    messages.SetMissingRequestBodyRequiredValueAccessor(() => localizer["Validation_ValueRequired"]);
});

// Қазақ/орыс әріптері HTML-де &#x...; түрінде емес, қалыпты күйде шығуы үшін.
// <, >, &, " және ' таңбалары бұрынғыдай кодталады (XSS қорғанысы сақталады).
builder.Services.Configure<WebEncoderOptions>(options =>
    options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(365);
    options.IncludeSubDomains = true;
});

var app = builder.Build();

// ---------------------------------------------------------------------------
// 5. Миграциялар және рөлдерді seed жасау
// ---------------------------------------------------------------------------
await using (var scope = app.Services.CreateAsyncScope())
{
    var services = scope.ServiceProvider;
    var db = services.GetRequiredService<AppDbContext>();
    var startupLogger = services.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");

    if (app.Configuration.GetValue("Database:ApplyMigrationsOnStartup", true))
    {
        await db.Database.MigrateAsync();
    }

    if ((await db.Database.GetPendingMigrationsAsync()).Any())
    {
        startupLogger.LogWarning("Database has pending migrations. Run 'dotnet ef database update' before seeding roles.");
    }
    else
    {
        await IdentitySeeder.SeedAsync(services);
    }
}

// ---------------------------------------------------------------------------
// 6. HTTP pipeline
// ---------------------------------------------------------------------------
if (!app.Environment.IsDevelopment())
{
    // Production: stack trace көрсетілмейді, тек қауіпсіз қате беті.
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/StatusCode", "?code={0}");

app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers.XContentTypeOptions = "nosniff";
    headers.XFrameOptions = "DENY";
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    headers.ContentSecurityPolicy =
        "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; font-src 'self'; " +
        "connect-src 'self' ws: wss:; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
    await next();
});

app.UseHttpsRedirection();
app.UseRequestLocalization();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

await app.RunAsync();

/// <summary>Интеграциялық тесттер (WebApplicationFactory) үшін ашық класс.</summary>
public partial class Program;
