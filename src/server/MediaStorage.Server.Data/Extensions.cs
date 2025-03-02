using MediaStorage.Server.Data.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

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
		".mp3" => CategoryType.Audio,
		".wav" => CategoryType.Audio,
		".wma" => CategoryType.Audio,
		".avi" => CategoryType.Video,
		".mp4" => CategoryType.Video,
		".wmv" => CategoryType.Video,
		".flv" => CategoryType.Video,
		".mkv" => CategoryType.Video,
		_ => CategoryType.Other,
	};
}
