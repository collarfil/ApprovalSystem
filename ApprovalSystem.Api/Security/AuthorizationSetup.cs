using System.Security.Claims;
using ApprovalSystem.Application.Common;

namespace ApprovalSystem.Api.Security;

public static class Policies
{
    /// <summary>Users holding the Admin (or Administrator) role, or listed in Authorization:BootstrapAdminEmails.</summary>
    public const string Admin = "Admin";
}

public static class AdminRules
{
    public static readonly string[] AdminRoleNames = { "Admin", "Administrator", "SuperAdmin", "System Administrator" };

    public static bool IsAdmin(ClaimsPrincipal user, IConfiguration configuration)
    {
        if (AdminRoleNames.Any(user.IsInRole))
            return true;

        // Case-insensitive role match (role names are user-defined).
        if (user.FindAll(ClaimTypes.Role).Any(c =>
                AdminRoleNames.Contains(c.Value, StringComparer.OrdinalIgnoreCase)))
            return true;

        // Bootstrap: lets the first administrator in before any Admin role is assigned.
        var email = user.FindFirst(ClaimTypes.Email)?.Value;
        var bootstrap = configuration.GetSection("Authorization:BootstrapAdminEmails").Get<string[]>() ?? Array.Empty<string>();
        return !string.IsNullOrWhiteSpace(email) &&
               bootstrap.Contains(email, StringComparer.OrdinalIgnoreCase);
    }
}

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(value, out var id))
            throw new Core.Exceptions.AuthenticationFailedException("The access token has no valid user id.");
        return id;
    }
}

/// <summary>Builds the <see cref="Caller"/> for the current HTTP request.</summary>
public interface ICallerAccessor
{
    Caller Current { get; }
}

public sealed class HttpCallerAccessor : ICallerAccessor
{
    private readonly IHttpContextAccessor _http;
    private readonly IConfiguration _configuration;

    public HttpCallerAccessor(IHttpContextAccessor http, IConfiguration configuration)
    {
        _http = http;
        _configuration = configuration;
    }

    public Caller Current
    {
        get
        {
            var user = _http.HttpContext?.User
                ?? throw new Core.Exceptions.AuthenticationFailedException("No authenticated user.");
            return new Caller(user.GetUserId(), AdminRules.IsAdmin(user, _configuration));
        }
    }
}
