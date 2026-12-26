using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Tokseed.Api.Data;
using Tokseed.Api.Interfaces;
using Tokseed.Api.Middleware;
using Tokseed.Api.Models;
using Tokseed.Api.Services;

var app = Bootstrap.Build(args);
await Bootstrap.InitializeDatabase(app);
await app.RunAsync();

public partial class Program;

public static class Bootstrap
{
    public static WebApplication Build(string[] args, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(args);
        configure?.Invoke(builder);

        builder.Services.AddDbContext<CatalogDb>(options =>
            options.UseSqlite(builder.Configuration.GetConnectionString("Catalog") ?? "Data Source=tokseed.db;Foreign Keys=True"));
        builder.Services.AddScoped<ICategoryService, CategoryService>();
        builder.Services.AddScoped<IProductService, ProductService>();
        builder.Services.AddScoped<AccountService>();
        builder.Services.AddScoped<MarketplaceService>();
        builder.Services.AddScoped<PasswordResetMail>();
        builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.FromMinutes(5));
        builder.Services.AddDataProtection();
        builder.Services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(1));
        builder.Services.AddScoped<PhotoService>();
        builder.Services.AddControllers(options => options.Filters.Add<CsrfFilter>())
            .AddJsonOptions(options =>
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<ApiExceptionHandler>();
        builder.Services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        });
        builder.Services.AddIdentityCore<Account>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.User.AllowedUserNameCharacters = "";
            options.Password.RequiredLength = 10;
            options.Password.RequireNonAlphanumeric = false;
        }).AddUserStore<AccountStore>().AddSignInManager().AddClaimsPrincipalFactory<AccountClaims>().AddDefaultTokenProviders();
        builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        builder.Services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.HttpOnly = true;
            options.ExpireTimeSpan = TimeSpan.FromDays(7);
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
            options.Events.OnRedirectToLogin = context => { context.Response.StatusCode = 401; return Task.CompletedTask; };
            options.Events.OnRedirectToAccessDenied = context => { context.Response.StatusCode = 403; return Task.CompletedTask; };
        });
        builder.Services.AddAuthorizationBuilder()
            .AddPolicy("ManageCategories", policy => policy.RequireRole("Administrator"))
            .AddPolicy("ManageProducts", policy => policy.RequireAuthenticatedUser());
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("credentials", context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 12, Window = TimeSpan.FromMinutes(1) }));
        });
#if !OFFLINE_SDK
        builder.Services.AddOpenApi();
#endif

        var app = builder.Build();
        app.UseExceptionHandler();
        app.UseStatusCodePages();
#if !OFFLINE_SDK
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "tokseed API"));
        }
#endif
        app.UseDefaultFiles();
        app.UseStaticFiles();
        app.UseRouting();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.MapFallback("/api/{**path}", () => Results.Problem(statusCode: 404));
        app.MapFallbackToFile("index.html");
        return app;
    }

    public static async Task InitializeDatabase(WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<CatalogDb>();
        await database.Database.MigrateAsync();
        if (app.Environment.IsDevelopment()) await DemoData.Seed(database);

        var email = app.Configuration["Admin:Email"];
        var password = app.Configuration["Admin:Password"];
        if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(password))
        {
            var accounts = scope.ServiceProvider.GetRequiredService<UserManager<Account>>();
            if (await accounts.FindByEmailAsync(email) == null)
            {
                var admin = new Account { Email = email, UserName = email, DisplayName = "Администратор", IsAdministrator = true };
                if (!(await accounts.CreateAsync(admin, password)).Succeeded)
                    throw new InvalidOperationException("The configured administrator could not be created.");
            }
        }
    }
}
