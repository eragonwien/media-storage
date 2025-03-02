using MediaStorage.Server.Data.Entities;
using MediaStorage.Server.Data.Enums;

namespace MediaStorage.Server.Api.Features.Uploads.GetUpload;

public sealed class GetUploadResponse(Upload upload)
{
	public int Id { get; } = upload.Id;

	public Guid Guid { get; } = upload.Guid;

	public string Name { get; } = upload.FileName;

	public double Size { get; } = upload.Size;

	public UploadState State { get; } = upload.State;

	public GetUploadResponseCategory Category { get; } = new GetUploadResponseCategory(upload.Category!);

	public sealed class GetUploadResponseCategory(Category category)
	{
		public int Id { get; } = category.Id;

		public CategoryType Type { get; } = category.Type;
	}
}
