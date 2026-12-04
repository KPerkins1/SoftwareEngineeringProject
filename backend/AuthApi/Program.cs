using AuthApi.Endpoints;
using AuthApi.Data;
using AuthApi.Models.Entities;
using AuthApi.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

const string angularPolicy = "AngularDevelopmentClient";
const string cookieScheme = CookieAuthenticationDefaults.AuthenticationScheme;
const string demoPassword = "Password123!";
const string demoEmail = "demo@example.com";

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options => options.AddPolicy(angularPolicy, policy =>
    policy.WithOrigins("http://localhost:4200")
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));
builder.Services
    .AddAuthentication(cookieScheme)
    .AddCookie(cookieScheme, options =>
    {
        options.Cookie.Name = "Northstar.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("CtfManagers", policy => policy.RequireRole("instructor", "admin"));
});
builder.Services.AddSingleton<CtfStore>();
builder.Services.AddScoped<CtfScoreService>();
builder.Services.AddScoped<ILeaderboardRepository, DatabaseLeaderboardRepository>();
builder.Services.AddScoped<Leaderboard>();

builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite("Data Source=ctf.db").UseSnakeCaseNamingConvention());

var app = builder.Build();
app.UseCors(angularPolicy);
app.UseAuthentication();
app.UseAuthorization();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();
    if (!await db.Users.AnyAsync(user => user.Email == demoEmail))
    {
        var demoUser = new User
        {
            Username = "Demo User",
            Email = demoEmail,
            Role = "admin",
        };
        demoUser.PasswordHash = new PasswordHasher<User>().HashPassword(demoUser, demoPassword);
        db.Users.Add(demoUser);
        await db.SaveChangesAsync();
    }
}

app.MapAuthEndpoints();
app.MapCtfEndpoints();
app.MapLeaderboardEndpoints();

app.Run();

public partial class Program { }