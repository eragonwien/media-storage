using MediaStorage.Server.Data.Entities;
using MediaStorage.Server.Data.Enums;
using static MediaStorage.Server.Api.Features.Uploads.GetUploads.GetUploadsResponse;
using static MediaStorage.Server.Api.Features.Uploads.GetUploads.GetUploadsResponse.GetUploadsResponseItem;

namespace MediaStorage.Server.Api.Features.Uploads.GetUploads;

public sealed class GetUploadsResponse : List<GetUploadsResponseItem>
{
	public GetUploadsResponse(List<Upload> uploads)
	{
		this.AddRange(uploads.Select(upload => new GetUploadsResponseItem(upload)));
	}

	public sealed class GetUploadsResponseItem(Upload upload)
	{
		public int Id { get; } = upload.Id;

		public Guid Guid { get; } = upload.Guid;

		public string Name { get; } = upload.FileName;

		public double Size { get; } = upload.Size;

		public UploadState State { get; } = upload.State;

		public GetUploadsResponseItemCategory Category { get; } = new GetUploadsResponseItemCategory(upload.Category!);

		public sealed class GetUploadsResponseItemCategory(Category category)
		{
			public int Id { get; } = category.Id;

			public CategoryType Type { get; } = category.Type;
		}
	}
}
