using MediaStorage.Api.Common.Auth;
using MediaStorage.Shared.Cqrs;
using MediaStorage.Shared.Protos;

namespace MediaStorage.Api.Features.Media.GetMediaFeed;

public sealed record GetMediaFeedQuery(UserIdentity Identity, MediaFeedRequest Request) : IQuery<MediaFeedResponse>;
