using MediaStorage.Shared.Contracts.Admin;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Admin.GetMediaFeed;

public sealed record GetMediaFeedQuery(
    string? UserEmail,
    int Page,
    int PageSize,
    string? FilterType,
    string? SearchQuery) : IQuery<List<MediaItemDto>>;
