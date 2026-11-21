// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Velopack;
using Velopack.Logging;
using Velopack.Sources;

namespace MediaStorage.Api.Features.Updates;

internal sealed record GithubUpdateSource : IUpdateSource
{
    public GithubUpdateSource(string repoUrl, string? accessToken, bool prerelease)
    {
        RepoUrl = repoUrl;
        AccessToken = accessToken;
        Prerelease = prerelease;
    }

    public string RepoUrl { get; }
    public string? AccessToken { get; }
    public bool Prerelease { get; }

    public Task DownloadReleaseEntry(IVelopackLogger logger, VelopackAsset releaseEntry, string localFile, Action<int> progress, CancellationToken cancelToken = default) => throw new NotImplementedException();
    public Task<VelopackAssetFeed> GetReleaseFeed(IVelopackLogger logger, string? appId, string channel, Guid? stagingId = null, VelopackAsset? latestLocalRelease = null) => throw new NotImplementedException();
}
