using MediaStorage.Api.Common.Updates;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Updates.CheckForUpdates;

public sealed record CheckForUpdatesQuery : IQuery<UpdateCheckResult>;
