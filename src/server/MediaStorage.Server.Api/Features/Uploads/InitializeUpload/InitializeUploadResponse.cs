using MediaStorage.Server.Data.Entities;
using MediaStorage.Server.Data.Enums;

namespace MediaStorage.Server.Api.Features.Uploads.InitializeUpload;

public sealed class InitializeUploadResponse
{
	public InitializeUploadResponse(Upload upload)
	{
		Id = upload.Id;
		Guid = upload.Guid;
		Name = upload.FileName;
		Size = upload.Size;
		State = upload.State;
		Category = new InitializeUploadResponseCategory(upload.Category!);
	}

	public int Id { get; }

	public Guid Guid { get; }

	public string Name { get; }

	public double Size { get; }

	public UploadState State { get; }

	public InitializeUploadResponseCategory Category { get; }

	public sealed class InitializeUploadResponseCategory
	{
		public InitializeUploadResponseCategory(Category category)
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
