using MediaStorage.Server.Data.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.IO;

namespace MediaStorage.Server.Data;
public static class Extensions
{
	public static void AddMediaStorageDbContext(this IServiceCollection services, string connectionString)
	{
		services.AddDbContext<MediaStorageDbContext>(options =>
		{
			options.UseSqlite(connectionString);
		});
	}

	public static CategoryType GetCategoryType(this string path) => Path.GetExtension(path) switch
	{
		".doc" => CategoryType.Document,
		".docx" => CategoryType.Document,
		".pdf" => CategoryType.Document,
		".xls" => CategoryType.Document,
		".xlsx" => CategoryType.Document,
		".ppt" => CategoryType.Document,
		".pptx" => CategoryType.Document,
		".txt" => CategoryType.Document,
		".rtf" => CategoryType.Document,
		".jpg" => CategoryType.Image,
		".jpeg" => CategoryType.Image,
		".png" => CategoryType.Image,
		".gif" => CategoryType.Image,
		".bmp" => CategoryType.Image,
		".mp3" => CategoryType.Music,
		".wav" => CategoryType.Music,
		".wma" => CategoryType.Music,
		".avi" => CategoryType.Video,
		".mp4" => CategoryType.Video,
		".wmv" => CategoryType.Video,
		".flv" => CategoryType.Video,
		".mkv" => CategoryType.Video,
		_ => CategoryType.None,
	};

	public static string GetContentType(this string path) => Path.GetExtension(path) switch
	{
		".doc" => "application/msword",
		".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
		".pdf" => "application/pdf",
		".xls" => "application/vnd.ms-excel",
		".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
		".ppt" => "application/vnd.ms-powerpoint",
		".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
		".txt" => "text/plain",
		".rtf" => "application/rtf",
		".jpg" => "image/jpeg",
		".jpeg" => "image/jpeg",
		".png" => "image/png",
		".gif" => "image/gif",
		".bmp" => "image/bmp",
		".mp3" => "audio/mpeg",
		".wav" => "audio/wav",
		".wma" => "audio/x-ms-wma",
		".avi" => "video/x-msvideo",
		_ => "application/octet-stream",
	};
}
