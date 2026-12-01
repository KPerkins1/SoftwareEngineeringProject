namespace AuthApi.Models;

public record LoginRequest(string? Email, string? Password);
public record RegisterRequest(string? Username, string? Email, string? Password);
public record CreatePrivilegedAccountRequest(string? Username, string? Email, string? Password, string? Role);
public record UserResponse(string Id, string Email, string Name, string Role, DateTime CreatedAt);