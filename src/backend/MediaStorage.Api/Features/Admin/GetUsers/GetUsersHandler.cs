using Microsoft.EntityFrameworkCore;
using MediaStorage.Api.Common.Database;
using MediaStorage.Shared.Contracts.Admin;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Admin.GetUsers;

public sealed class GetUsersHandler(
    MediaStorageDbContext dbContext) : IQueryHandler<GetUsersQuery, List<UserSummaryDto>>
{
    public async Task<List<UserSummaryDto>> HandleAsync(GetUsersQuery query, CancellationToken ct = default)
    {
        return await dbContext.Users
            .AsNoTracking()
            .OrderBy(u => u.Email)
            .Select(u => new UserSummaryDto
            {
                UserId = u.UserId,
                Email = u.Email,
                DisplayName = u.DisplayName,
                PictureUrl = u.PictureUrl,
                CreatedAtUtc = u.CreatedAtUtc,
                LastLoginUtc = u.LastLoginUtc
            })
            .ToListAsync(ct);
    }
}
