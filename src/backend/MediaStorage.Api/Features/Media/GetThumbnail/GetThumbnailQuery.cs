using MediaStorage.Api.Common.Auth;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Media.GetThumbnail;

public sealed record GetThumbnailQuery(string MediaId, int TargetSize, UserIdentity? Identity = null)
    : IQuery<GetThumbnailResponse?>;
