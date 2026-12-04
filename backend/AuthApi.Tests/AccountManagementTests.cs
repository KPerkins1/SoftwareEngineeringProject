using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AuthApi.Data;
using AuthApi.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AuthApi.Tests;

public sealed class AccountManagementTests
{
    private const string AdminEmail = "demo@example.com";
    private const string AdminPassword = "Password123!";

    [Fact]
    public async Task RegistrationCreatesPlayerAndSignsIn()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        var response = await RegisterAsync(client, "Player One", "player@example.com", "player-password");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("player", body.RootElement.GetProperty("role").GetString());
        Assert.False(body.RootElement.TryGetProperty("password", out _));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task RegistrationRejectsDuplicateEmailRegardlessOfCase()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Created,
            (await RegisterAsync(client, "First Player", "player@example.com", "player-password")).StatusCode);

        var duplicate = await RegisterAsync(client, "Second Player", "PLAYER@example.com", "player-password");

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task RegistrationRejectsMissingFields()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            username = "",
            email = "",
            password = "",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegistrationRejectsInvalidEmail()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        var response = await RegisterAsync(client, "Player One", "not-an-email", "player-password");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegistrationRejectsPasswordShorterThanEightCharacters()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        var response = await RegisterAsync(client, "Player One", "player@example.com", "short");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegistrationRejectsPasswordLongerThan128Characters()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        var response = await RegisterAsync(
            client,
            "Player One",
            "player@example.com",
            new string('p', 129));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PublicRegistrationCannotAssignAnElevatedRole()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            username = "Attempted Admin",
            email = "attempted-admin@example.com",
            password = "player-password",
            role = "admin",
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("player", body.RootElement.GetProperty("role").GetString());
        Assert.Equal(HttpStatusCode.Forbidden,
            (await client.PostAsJsonAsync("/api/admin/accounts", PrivilegedAccount(
                "Another User", "another-user@example.com", "another-password", "instructor"))).StatusCode);
    }

    [Fact]
    public async Task PlayerCanLogIn()
    {
        using var factory = new AuthApiFactory();
        using var registrationClient = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Created,
            (await RegisterAsync(registrationClient, "Player One", "player@example.com", "player-password")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await registrationClient.PostAsJsonAsync(
            "/api/auth/logout", new { })).StatusCode);
        using var client = factory.CreateClient();

        var response = await LoginAsync(client, "player@example.com", "player-password");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("player", body.RootElement.GetProperty("role").GetString());
    }

    [Fact]
    public async Task InstructorCanLogIn()
    {
        using var factory = new AuthApiFactory();
        using var admin = await CreateAdminClientAsync(factory);
        Assert.Equal(HttpStatusCode.Created, (await CreatePrivilegedAccountAsync(
            admin, "Instructor One", "instructor@example.com", "instructor-password", "instructor")).StatusCode);
        using var client = factory.CreateClient();

        var response = await LoginAsync(client, "instructor@example.com", "instructor-password");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("instructor", body.RootElement.GetProperty("role").GetString());
    }

    [Fact]
    public async Task AdministratorCanLogIn()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        var response = await LoginAsync(client, AdminEmail, AdminPassword);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("admin", body.RootElement.GetProperty("role").GetString());
    }

    [Fact]
    public async Task LoginRejectsIncorrectPassword()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Created,
            (await RegisterAsync(client, "Player One", "player@example.com", "player-password")).StatusCode);
        await client.PostAsJsonAsync("/api/auth/logout", new { });

        var response = await LoginAsync(client, "player@example.com", "wrong-password");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LoginRejectsNonexistentAccount()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        var response = await LoginAsync(client, "unknown@example.com", "player-password");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LogoutInvalidatesTheAuthenticatedSession()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(client, AdminEmail, AdminPassword)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/logout", new { })).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/leaderboard")).StatusCode);
    }

    [Fact]
    public async Task UnauthenticatedUsersCannotAccessProtectedEndpoints()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/leaderboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/ctfs")).StatusCode);
    }

    [Fact]
    public async Task PlayerCanAccessStandardProtectedEndpoints()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Created,
            (await RegisterAsync(client, "Player One", "player@example.com", "player-password")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/leaderboard")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/ctfs")).StatusCode);
    }

    [Fact]
    public async Task PlayerCannotCreateCtf()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Created,
            (await RegisterAsync(client, "Player One", "player@example.com", "player-password")).StatusCode);

        var response = await client.PostAsJsonAsync("/api/ctfs", new { name = "Restricted", description = "" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task PlayerCannotCreatePrivilegedAccount()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Created,
            (await RegisterAsync(client, "Player One", "player@example.com", "player-password")).StatusCode);

        var response = await CreatePrivilegedAccountAsync(
            client, "Instructor One", "instructor@example.com", "instructor-password", "instructor");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task InstructorCanCreateCtf()
    {
        using var factory = new AuthApiFactory();
        using var admin = await CreateAdminClientAsync(factory);
        Assert.Equal(HttpStatusCode.Created, (await CreatePrivilegedAccountAsync(
            admin, "Instructor One", "instructor@example.com", "instructor-password", "instructor")).StatusCode);
        using var instructor = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK,
            (await LoginAsync(instructor, "instructor@example.com", "instructor-password")).StatusCode);

        var response = await instructor.PostAsJsonAsync(
            "/api/ctfs", new { name = "Instructor Event", description = "Allowed management action." });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task InstructorCannotCreatePrivilegedAccount()
    {
        using var factory = new AuthApiFactory();
        using var admin = await CreateAdminClientAsync(factory);
        Assert.Equal(HttpStatusCode.Created, (await CreatePrivilegedAccountAsync(
            admin, "Instructor One", "instructor@example.com", "instructor-password", "instructor")).StatusCode);
        using var instructor = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK,
            (await LoginAsync(instructor, "instructor@example.com", "instructor-password")).StatusCode);

        var response = await CreatePrivilegedAccountAsync(
            instructor, "Admin Two", "admin-two@example.com", "admin-password", "admin");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AdministratorCanCreateInstructorAccount()
    {
        using var factory = new AuthApiFactory();
        using var admin = await CreateAdminClientAsync(factory);

        var response = await CreatePrivilegedAccountAsync(
            admin, "Instructor One", "instructor@example.com", "instructor-password", "instructor");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("instructor", body.RootElement.GetProperty("role").GetString());
    }

    [Fact]
    public async Task AdministratorCanCreateAnotherAdministrator()
    {
        using var factory = new AuthApiFactory();
        using var admin = await CreateAdminClientAsync(factory);

        var response = await CreatePrivilegedAccountAsync(
            admin, "Admin Two", "admin-two@example.com", "admin-password", "admin");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("admin", body.RootElement.GetProperty("role").GetString());
    }

    [Fact]
    public async Task CreatedInstructorCanAuthenticateAndUseInstructorFunctionality()
    {
        using var factory = new AuthApiFactory();
        using var admin = await CreateAdminClientAsync(factory);
        Assert.Equal(HttpStatusCode.Created, (await CreatePrivilegedAccountAsync(
            admin, "Instructor One", "instructor@example.com", "instructor-password", "instructor")).StatusCode);
        using var instructor = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK,
            (await LoginAsync(instructor, "instructor@example.com", "instructor-password")).StatusCode);

        var response = await instructor.PostAsJsonAsync(
            "/api/ctfs", new { name = "New Instructor Event", description = "" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await CreatePrivilegedAccountAsync(
            instructor, "Admin Two", "admin-two@example.com", "admin-password", "admin")).StatusCode);
    }

    [Fact]
    public async Task CreatedAdministratorCanAuthenticateAndCreateAccounts()
    {
        using var factory = new AuthApiFactory();
        using var admin = await CreateAdminClientAsync(factory);
        Assert.Equal(HttpStatusCode.Created, (await CreatePrivilegedAccountAsync(
            admin, "Admin Two", "admin-two@example.com", "admin-password", "admin")).StatusCode);
        using var secondAdmin = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK,
            (await LoginAsync(secondAdmin, "admin-two@example.com", "admin-password")).StatusCode);

        var response = await CreatePrivilegedAccountAsync(
            secondAdmin, "Instructor One", "instructor@example.com", "instructor-password", "instructor");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task PasswordIsHashedAndNeverReturnedByAccountEndpoints()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        const string password = "player-password";

        var response = await RegisterAsync(client, "Player One", "player@example.com", password);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var responseJson = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(password, responseJson, StringComparison.Ordinal);
        Assert.DoesNotContain("passwordHash", responseJson, StringComparison.OrdinalIgnoreCase);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var user = await db.Users.AsNoTracking().SingleAsync(account => account.Email == "player@example.com");
        Assert.NotEqual(password, user.PasswordHash);
        Assert.NotEmpty(user.PasswordHash);
    }

    [Fact]
    public async Task UnauthorizedAccountCreationDoesNotPersistAUser()
    {
        using var factory = new AuthApiFactory();
        using var admin = await CreateAdminClientAsync(factory);
        Assert.Equal(HttpStatusCode.Created, (await CreatePrivilegedAccountAsync(
            admin, "Instructor One", "instructor@example.com", "instructor-password", "instructor")).StatusCode);
        using var instructor = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK,
            (await LoginAsync(instructor, "instructor@example.com", "instructor-password")).StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var existingCount = await db.Users.CountAsync();

        var response = await CreatePrivilegedAccountAsync(
            instructor, "Unauthorized Admin", "unauthorized@example.com", "admin-password", "admin");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(existingCount, await db.Users.CountAsync());
        Assert.False(await db.Users.AnyAsync(user => user.Email == "unauthorized@example.com"));
    }

    private static Task<HttpResponseMessage> RegisterAsync(
        HttpClient client,
        string username,
        string email,
        string password) =>
        client.PostAsJsonAsync("/api/auth/register", new { username, email, password });

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new { email, password });

    private static async Task<HttpClient> CreateAdminClientAsync(AuthApiFactory factory)
    {
        var client = factory.CreateClient();
        var response = await LoginAsync(client, AdminEmail, AdminPassword);
        if (response.StatusCode != HttpStatusCode.OK)
        {
            client.Dispose();
            throw new InvalidOperationException("The seeded administrator could not sign in.");
        }

        return client;
    }

    private static Task<HttpResponseMessage> CreatePrivilegedAccountAsync(
        HttpClient client,
        string username,
        string email,
        string password,
        string role) =>
        client.PostAsJsonAsync(
            "/api/admin/accounts",
            PrivilegedAccount(username, email, password, role));

    private static object PrivilegedAccount(string username, string email, string password, string role) =>
        new { username, email, password, role };
}
