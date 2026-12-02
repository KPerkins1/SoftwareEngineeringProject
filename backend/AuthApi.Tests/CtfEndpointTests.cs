using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using AuthApi.Endpoints;
using AuthApi.Models;
using AuthApi.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace AuthApi.Tests;

public sealed class CtfEndpointTests
{
    [Fact]
    public async Task CreateCtf_TrimsFieldsAndReturnsCreatedEvent()
    {
        await using var harness = await ApiHarness.StartAsync();
        using var response = await harness.Client.PostAsJsonAsync("/api/ctfs", new
        {
            name = "  Night Shift  ",
            description = "  Capture the hidden signal.  ",
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var ctf = await response.Content.ReadFromJsonAsync<CtfResponse>();
        Assert.NotNull(ctf);
        Assert.Equal("Night Shift", ctf.Name);
        Assert.Equal("Capture the hidden signal.", ctf.Description);
        Assert.Empty(ctf.Challenges);
    }

    [Fact]
    public async Task CreateCtf_RejectsMissingEventName()
    {
        await using var harness = await ApiHarness.StartAsync();
        using var response = await harness.Client.PostAsJsonAsync("/api/ctfs", new
        {
            name = "   ",
            description = "Description without a name",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateCtf_RejectsPlayerRole()
    {
        await using var harness = await ApiHarness.StartAsync();
        harness.Client.DefaultRequestHeaders.Add("X-Test-Role", "player");
        using var response = await harness.Client.PostAsJsonAsync("/api/ctfs", new
        {
            name = "Night Shift",
            description = "",
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task UploadChallenge_StoresFileAndDoesNotReturnExpectedFlag()
    {
        await using var harness = await ApiHarness.StartAsync();
        var ctf = await CreateCtfAsync(harness.Client);
        const string fileContents = "encoded puzzle bytes";

        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("Hidden Signal"), "name");
        form.Add(new StringContent("Decode the attached transmission."), "description");
        form.Add(new StringContent("FLAG{signal_found}"), "flag");
        form.Add(new StringContent("250"), "points");
        var file = new ByteArrayContent(Encoding.UTF8.GetBytes(fileContents));
        file.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        form.Add(file, "file", "signal.txt");

        using var response = await harness.Client.PostAsync($"/api/ctfs/{ctf.Id}/challenges", form);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var responseBody = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("FLAG{signal_found}", responseBody, StringComparison.Ordinal);
        var challenge = await response.Content.ReadFromJsonAsync<ChallengeResponse>();
        Assert.NotNull(challenge);
        Assert.Equal("Hidden Signal", challenge.Name);
        Assert.Equal("Decode the attached transmission.", challenge.Description);
        Assert.Equal(250, challenge.Points);
        Assert.Equal("signal.txt", challenge.FileName);
        Assert.Equal(Encoding.UTF8.GetByteCount(fileContents), challenge.FileSize);

        var uploadDirectory = Path.Combine(
            harness.ContentRootPath,
            "App_Data",
            "uploads",
            ctf.Id.ToString("N"),
            challenge.Id.ToString("N"));
        var storedFiles = Directory.GetFiles(uploadDirectory);
        var storedFile = Assert.Single(storedFiles);
        Assert.Equal(fileContents, await File.ReadAllTextAsync(storedFile));
    }

    private static async Task<CtfResponse> CreateCtfAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/api/ctfs", new
        {
            name = "Night Shift",
            description = "",
        });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CtfResponse>())!;
    }

    private sealed class ApiHarness : IAsyncDisposable
    {
        private ApiHarness(WebApplication application, HttpClient client, string contentRootPath)
        {
            Application = application;
            Client = client;
            ContentRootPath = contentRootPath;
        }

        public WebApplication Application { get; }
        public HttpClient Client { get; }
        public string ContentRootPath { get; }

        public static async Task<ApiHarness> StartAsync()
        {
            var contentRootPath = Path.Combine(Path.GetTempPath(), "AuthApi.Tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(contentRootPath);
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ContentRootPath = contentRootPath,
                EnvironmentName = "Testing",
            });
            builder.WebHost.UseTestServer();
            builder.Services
                .AddAuthentication("Test")
                .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>("Test", _ => { });
            builder.Services.AddAuthorization(options => options.AddPolicy("CtfManagers", policy =>
                policy.RequireRole("instructor", "admin")));
            builder.Services.AddSingleton<CtfStore>();

            var application = builder.Build();
            application.UseAuthentication();
            application.UseAuthorization();
            application.MapCtfEndpoints();
            await application.StartAsync();

            return new ApiHarness(application, application.GetTestClient(), contentRootPath);
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await Application.DisposeAsync();
            if (Directory.Exists(ContentRootPath))
            {
                Directory.Delete(ContentRootPath, recursive: true);
            }
        }
    }

    private sealed class TestAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        System.Text.Encodings.Web.UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var role = Request.Headers.TryGetValue("X-Test-Role", out var requestedRole)
                ? requestedRole.ToString()
                : "instructor";
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "test-user"),
                new Claim(ClaimTypes.Name, "Test User"),
                new Claim(ClaimTypes.Role, role),
            };
            var identity = new ClaimsIdentity(claims, Scheme.Name);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}