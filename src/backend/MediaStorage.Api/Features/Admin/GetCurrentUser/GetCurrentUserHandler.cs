using System.Security.Claims;
using MediaStorage.Shared.Contracts.Admin;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Admin.GetCurrentUser;

public sealed class GetCurrentUserHandler(
    IConfiguration configuration) : IQueryHandler<GetCurrentUserQuery, CurrentUserDto>
{
    public Task<CurrentUserDto> HandleAsync(GetCurrentUserQuery query, CancellationToken ct = default)
    {
        var principal = query.Principal;
        if (principal?.Identity?.IsAuthenticated != true)
        {
            return Task.FromResult(new CurrentUserDto());
        }

        var email = principal.FindFirst(ClaimTypes.Email)?.Value
            ?? principal.FindFirst("email")?.Value
            ?? principal.Identity?.Name;

        var displayName = principal.FindFirst("name")?.Value
            ?? principal.Identity?.Name
            ?? email;

        var isAdmin = false;
        if (!string.IsNullOrWhiteSpace(email))
        {
            var configuredAdmins = configuration.GetSection("Security:AdminEmails").Get<string[]>() ?? Array.Empty<string>();
            isAdmin = configuredAdmins.Length == 0
                || configuredAdmins.Any(a => string.Equals(a, email, StringComparison.OrdinalIgnoreCase));
        }

        return Task.FromResult(new CurrentUserDto
        {
            Email = email,
            DisplayName = displayName,
            IsAdmin = isAdmin
        });
    }
}
