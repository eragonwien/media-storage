using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Updates.ApplyUpdate;

public sealed record ApplyUpdateCommand : ICommand<ApplyUpdateResponse>;
