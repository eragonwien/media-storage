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

	public sealed class GetUploadsResponseItem
	{
		public GetUploadsResponseItem(Upload upload)
		{
			Id = upload.Id;
			Guid = upload.Guid;
			Name = upload.FileName;
			Size = upload.Size;
			State = upload.State;
			Category = new GetUploadsResponseItemCategory(upload.Category!);
		}

		public int Id { get; }

		public Guid Guid { get; }

		public string Name { get; }

		public double Size { get; }

		public UploadState State { get; }

		public GetUploadsResponseItemCategory Category { get; }

		public sealed class GetUploadsResponseItemCategory
		{
			public GetUploadsResponseItemCategory(Category category)
			{
				this.Id = category.Id;
				this.Name = category.Name;
				this.Type = category.Type;
			}

			public int Id { get; }

			public string Name { get; }

			public CategoryType Type { get; }
		}
	}
}
