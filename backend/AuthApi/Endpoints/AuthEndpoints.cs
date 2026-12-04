using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using AuthApi.Data;
using AuthApi.Models;
using AuthApi.Models.Entities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AuthApi.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        const string cookieScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        var passwordHasher = new PasswordHasher<User>();

        app.MapPost("/api/auth/register", async (RegisterRequest request, HttpContext context, ApplicationDbContext db) =>
        {
            var username = request.Username?.Trim();
            var email = request.Email?.Trim().ToLowerInvariant();
            var password = request.Password;
            if (!HasValidCredentials(username, email, password))
            {
                return Results.BadRequest(new
                {
                    message = "Enter a username (2–40 characters), a valid email address, and a password (8–128 characters)."
                });
            }

            if (await db.Users.AnyAsync(user => user.Email == email))
            {
                return Results.Conflict(new { message = "An account with that email already exists." });
            }

            var user = new User
            {
                Username = username!,
                Email = email!,
                Role = "player",
            };
            user.PasswordHash = passwordHasher.HashPassword(user, password!);
            db.Users.Add(user);
            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqliteException { SqliteErrorCode: 19 })
            {
                return Results.Conflict(new { message = "An account with that email already exists." });
            }

            await SignInAsync(user, context, cookieScheme);
            return Results.Created("/api/auth/me", ToResponse(user));
        });

        app.MapPost("/api/admin/accounts", async (CreatePrivilegedAccountRequest request, ApplicationDbContext db) =>
        {
            var username = request.Username?.Trim();
            var email = request.Email?.Trim().ToLowerInvariant();
            var password = request.Password;
            var role = request.Role?.Trim().ToLowerInvariant();
            if (!HasValidCredentials(username, email, password)
                || role is not ("instructor" or "admin"))
            {
                return Results.BadRequest(new
                {
                    message = "Enter a valid username, email, password, and role (Instructor or Admin)."
                });
            }

            if (await db.Users.AnyAsync(user => user.Email == email))
            {
                return Results.Conflict(new { message = "An account with that email already exists." });
            }

            var user = new User
            {
                Username = username!,
                Email = email!,
                Role = role,
            };
            user.PasswordHash = passwordHasher.HashPassword(user, password!);
            db.Users.Add(user);
            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqliteException { SqliteErrorCode: 19 })
            {
                return Results.Conflict(new { message = "An account with that email already exists." });
            }

            return Results.Json(ToResponse(user), statusCode: StatusCodes.Status201Created);
        }).RequireAuthorization(policy => policy.RequireRole("admin"));

        app.MapPost("/api/auth/login", async (LoginRequest request, HttpContext context, ApplicationDbContext db) =>
        {
            var email = request.Email?.Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(request.Password))
            {
                return Results.BadRequest(new { message = "Email and password are required." });
            }

            var user = await db.Users.SingleOrDefaultAsync(candidate => candidate.Email == email);
            if (user is null
                || passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password)
                    == PasswordVerificationResult.Failed)
            {
                return Results.Unauthorized();
            }

            await SignInAsync(user, context, cookieScheme);
            return Results.Ok(ToResponse(user));
        });

        app.MapGet("/api/auth/me", async (ClaimsPrincipal principal, ApplicationDbContext db) =>
        {
            var id = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(id, out var userId))
            {
                return Results.Unauthorized();
            }

            var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(candidate => candidate.Id == userId);
            return user is null ? Results.Unauthorized() : Results.Ok(ToResponse(user));
        }).RequireAuthorization();

        app.MapPost("/api/auth/logout", async (HttpContext context) =>
        {
            await context.SignOutAsync(cookieScheme);
            return Results.Ok();
        }).RequireAuthorization();
    }

    private static async Task SignInAsync(User user, HttpContext context, string cookieScheme)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role),
        };
        var identity = new ClaimsIdentity(claims, cookieScheme);
        await context.SignInAsync(cookieScheme, new ClaimsPrincipal(identity));
    }

    private static UserResponse ToResponse(User user) =>
        new(user.Id.ToString(), user.Email, user.Username, user.Role, user.CreatedAt);

    private static bool HasValidCredentials(string? username, string? email, string? password) =>
        !string.IsNullOrWhiteSpace(username) && username.Length is >= 2 and <= 40
        && !string.IsNullOrWhiteSpace(email) && email.Length <= 320
        && new EmailAddressAttribute().IsValid(email)
        && !string.IsNullOrEmpty(password) && password.Length is >= 8 and <= 128;
}