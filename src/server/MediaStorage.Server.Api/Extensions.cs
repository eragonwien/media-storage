namespace MediaStorage.Server.Api;

public static class Extensions
{
	public static string UploadBaseDirectory(this IConfiguration configuration) => configuration.GetValue<string>("UploadBaseDirectory") ?? throw new InvalidOperationException("UploadBaseDirectory is not configured");

	public static string MediaFileBaseDirectory(this IConfiguration configuration) => configuration.GetValue<string>("MediaFileBaseDirectory") ?? throw new InvalidOperationException("MediaFileBaseDirectory is not configured");
}
