using MediaStorage.Server.Data.Entities;
using MediaStorage.Server.Data.Enums;
using static MediaStorage.Server.Api.Features.Uploads.GetUploads.GetUploadsResponse;
using static MediaStorage.Server.Api.Features.Uploads.GetUploads.GetUploadsResponse.GetUploadsResponseItem;

namespace MediaStorage.Server.Api.Features.Uploads.GetUploads;

public sealed class GetUploadsResponse : List<GetUploadsResponseItem>
{
	public GetUploadsResponse(List<Upload> uploads)
	{
		this.AddRange(
			uploads.Select(x => new GetUploadsResponseItem
			{
				Id = x.Id,
				Guid = x.Guid,
				Name = x.FileName,
				Size = x.Size,
				State = x.State,
				Category = new GetUploadsResponseItemCategory
				{
					Id = x.Category!.Id,
					Name = x.Category.Name,
					Type = x.Category.Type,
				},
			}));
	}

	public sealed class GetUploadsResponseItem
	{
		public required int Id { get; init; }

		public required Guid Guid { get; init; }

		public required string Name { get; init; }

		public required double Size { get; init; }

		public required UploadState State { get; init; }

		public required GetUploadsResponseItemCategory Category { get; init; }

		public sealed class GetUploadsResponseItemCategory
		{
			public required int Id { get; init; }

			public required string Name { get; init; }

			public required CategoryType Type { get; init; }
		}
	}
}
