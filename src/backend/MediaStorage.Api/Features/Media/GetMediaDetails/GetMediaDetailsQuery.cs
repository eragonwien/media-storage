using MediaStorage.Api.Common.Auth;
using MediaStorage.Shared.Cqrs;
using MediaStorage.Shared.Protos;

namespace MediaStorage.Api.Features.Media.GetMediaDetails;

public sealed record GetMediaDetailsQuery(UserIdentity Identity, MediaDetailsRequest Request) : IQuery<MediaDetailsResponse>;
