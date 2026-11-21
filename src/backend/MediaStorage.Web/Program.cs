using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MediaStorage.Api.Common.Configuration;
using MediaStorage.Api.Common.Database;
using MediaStorage.Api.Common.Imaging;
using MediaStorage.Api.Common.Storage;
using MediaStorage.Web.Components;
using MediaStorage.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Storage Configuration
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection(StorageOptions.SectionName));

// EF Core SQLite Database
builder.Services.AddDbContext<MediaStorageDbContext>((sp, options) =>
{
    var storageOptions = sp.GetRequiredService<IOptions<StorageOptions>>().Value;
    var dbPath = storageOptions.GetResolvedDatabasePath();
    var dbDir = Path.GetDirectoryName(dbPath);
    if (!string.IsNullOrEmpty(dbDir) && !Directory.Exists(dbDir))
    {
        Directory.CreateDirectory(dbDir);
    }
    options.UseSqlite($"Data Source={dbPath}");
});

// Storage and Imaging Infrastructure Services
builder.Services.AddSingleton<IStorageManager, StorageManager>();
builder.Services.AddSingleton<IThumbnailService, ThumbnailService>();

// Web & Admin Domain Services
builder.Services.AddHttpClient();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<IStorageConsistencyService, StorageConsistencyService>();

// Authentication: Cookie + Google OAuth
var authBuilder = builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = GoogleDefaults.AuthenticationScheme;
})
.AddCookie(options =>
{
    options.LoginPath = "/login";
    options.LogoutPath = "/logout";
    options.AccessDeniedPath = "/access-denied";
    options.ExpireTimeSpan = TimeSpan.FromDays(30);
    options.SlidingExpiration = true;
});

var googleClientId = builder.Configuration["Google:Web:ClientId"];
var googleClientSecret = builder.Configuration["Google:Web:ClientSecret"];

if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    authBuilder.AddGoogle(options =>
    {
        options.ClientId = googleClientId;
        options.ClientSecret = googleClientSecret;
        options.Scope.Add("email");
        options.Scope.Add("profile");
        options.SaveTokens = true;
    });
}

builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

// Blazor Server Interactive Components
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// Auto-initialize database schema
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<MediaStorageDbContext>();
    await dbContext.Database.EnsureCreatedAsync();
    await dbContext.Database.ExecuteSqlRawAsync("PRAGMA journal_mode = WAL;");
    await dbContext.Database.ExecuteSqlRawAsync("PRAGMA synchronous = NORMAL;");
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

// Auth Endpoints
app.MapGet("/login-google", () =>
{
    return Results.Challenge(new AuthenticationProperties { RedirectUri = "/" }, [GoogleDefaults.AuthenticationScheme]);
});

app.MapPost("/api/auth/dev-login", async (HttpContext ctx, DevLoginRequest req) =>
{
    var email = string.IsNullOrWhiteSpace(req.Email) ? "admin@mediastorage.local" : req.Email.Trim();
    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, email),
        new(ClaimTypes.Email, email),
        new(ClaimTypes.Name, email.Split('@')[0]),
        new("sub", email)
    };

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    var principal = new ClaimsPrincipal(identity);

    await ctx.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
    return Results.Ok(new { success = true, email });
});

app.MapGet("/logout", async (HttpContext ctx) =>
{
    await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/");
});

// Media Stream & Download Endpoints
app.MapGet("/media/download/{id}", async (string id, MediaStorageDbContext db, IStorageManager storage) =>
{
    var media = await db.MediaFiles.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
    if (media == null) return Results.NotFound("Media not found");

    var absPath = storage.GetAbsolutePath(media.RelativeStoragePath);
    if (!File.Exists(absPath)) return Results.NotFound("File on disk not found");

    return Results.File(absPath, media.MimeType, media.FileName, enableRangeProcessing: true);
});

app.MapGet("/media/stream/{id}", async (string id, MediaStorageDbContext db, IStorageManager storage) =>
{
    var media = await db.MediaFiles.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
    if (media == null) return Results.NotFound("Media not found");

    var absPath = storage.GetAbsolutePath(media.RelativeStoragePath);
    if (!File.Exists(absPath)) return Results.NotFound("File on disk not found");

    return Results.File(absPath, media.MimeType, enableRangeProcessing: true);
});

app.MapGet("/media/thumbnail/{id}", async (
    string id,
    int? size,
    MediaStorageDbContext db,
    IStorageManager storage,
    IThumbnailService thumbnailService) =>
{
    var targetSize = Math.Clamp(size ?? 256, 64, 1024);
    var media = await db.MediaFiles.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
    if (media == null) return Results.NotFound();

    var expectedThumbPath = storage.ResolveUserThumbnailPath(media.UserEmail, targetSize, media.ContentHash);
    if (File.Exists(expectedThumbPath))
    {
        return Results.File(expectedThumbPath, "image/webp");
    }

    var originalAbsPath = storage.GetAbsolutePath(media.RelativeStoragePath);
    if (!File.Exists(originalAbsPath)) return Results.NotFound();

    if (media.MimeType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
    {
        var result = await thumbnailService.GenerateThumbnailAsync(originalAbsPath, expectedThumbPath, media.MimeType, targetSize);
        if (result != null && File.Exists(result.ThumbnailPath))
        {
            return Results.File(result.ThumbnailPath, "image/webp");
        }
    }

    // Return original image if small, or not found
    return Results.File(originalAbsPath, media.MimeType);
});

// Map Interactive Blazor Components
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public record DevLoginRequest(string? Email);

public partial class Program { }
