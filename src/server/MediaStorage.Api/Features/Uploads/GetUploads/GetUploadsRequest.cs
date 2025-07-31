namespace MediaStorage.Server.Api.Features.Uploads.GetUploads;

public sealed class GetUploadsRequest
{
	public int? StartId { get; set; }

	public int? Limit { get; set; }
}
