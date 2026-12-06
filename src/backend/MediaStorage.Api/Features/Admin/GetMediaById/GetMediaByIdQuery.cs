using MediaStorage.Shared.Contracts.Admin;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Admin.GetMediaById;

public sealed record GetMediaByIdQuery(string MediaId) : IQuery<MediaItemDto?>;
