namespace MediaStorage.Api.Features.Uploads.GetUploads;
using MediaStorage.Api.Common.Entities;
using MediaStorage.Api.Common.Enums;
using static MediaStorage.Api.Features.Uploads.GetUploads.GetUploadsResponse;

public sealed class GetUploadsResponse : List<GetUploadsResponseItem>
{
    public GetUploadsResponse(IEnumerable<GetUploadsResponseItem> items)
    {
        this.AddRange(items);
    }

    public sealed class GetUploadsResponseItem(Upload upload)
    {
        public int Id { get; } = upload.Id;

        public Guid Guid { get; } = upload.Guid;

        public string Name { get; } = upload.FileName;

        public double Size { get; } = upload.Size;

        public UploadState State { get; } = upload.State;

        public GetUploadsResponseItemCategory Category { get; } = new GetUploadsResponseItemCategory(upload.Category!);

        public GetUploadsResponseItemMediaFile MediaFile { get; } = new GetUploadsResponseItemMediaFile(upload.MediaFile!);

        public sealed class GetUploadsResponseItemCategory(Category category)
        {
            public int Id { get; } = category.Id;

            public CategoryType Type { get; } = category.Type;
        }

        public sealed class GetUploadsResponseItemMediaFile(MediaFile mediaFile)
        {
            public int Id { get; } = mediaFile.Id;
            public string FileName { get; } = mediaFile.FileName;
            public string ContentType { get; } = mediaFile.ContentType;
        }
    }
}
