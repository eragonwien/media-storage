using Microsoft.EntityFrameworkCore;
using MediaStorage.Api.Common.Database;
using MediaStorage.Api.Common.Database.Projections;
using MediaStorage.Shared.Contracts.Admin;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Admin.GetMediaById;

public sealed class GetMediaByIdHandler(
    MediaStorageDbContext dbContext) : IQueryHandler<GetMediaByIdQuery, MediaItemDto?>
{
    public async Task<MediaItemDto?> HandleAsync(GetMediaByIdQuery query, CancellationToken ct = default)
    {
        return await dbContext.MediaFiles
            .AsNoTracking()
            .Include(m => m.Device)
            .Where(m => m.Id == query.MediaId)
            .Select(MediaItemProjections.ToDto)
            .FirstOrDefaultAsync(ct);
    }
}
