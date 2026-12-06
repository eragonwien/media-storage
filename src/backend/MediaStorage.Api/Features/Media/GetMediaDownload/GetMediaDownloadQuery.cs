using MediaStorage.Api.Common.Auth;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Media.GetMediaDownload;

public sealed record GetMediaDownloadQuery(string MediaId, UserIdentity? Identity = null)
    : IQuery<GetMediaDownloadResponse?>;
