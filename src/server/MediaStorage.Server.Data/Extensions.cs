using MediaStorage.Server.Data.Entities;
using MediaStorage.Server.Data.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediaStorage.Server.Data;
public static class Extensions
{
	public static void AddMediaStorageDbContext(this IServiceCollection services, string connectionString)
	{
		services
			.AddDbContext<MediaStorageDbContext>(options =>
			{
				options.UseSqlite(connectionString);
				options.UseSeeding(SeedData);
				options.UseAsyncSeeding(SeedDataAsync);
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
		".xml" => CategoryType.Document,

		".jpg" => CategoryType.Image,
		".jpeg" => CategoryType.Image,
		".png" => CategoryType.Image,
		".gif" => CategoryType.Image,
		".bmp" => CategoryType.Image,

		".mp3" => CategoryType.Audio,
		".wav" => CategoryType.Audio,
		".wma" => CategoryType.Audio,
		".m4a" => CategoryType.Audio,

		".avi" => CategoryType.Video,
		".mp4" => CategoryType.Video,
		".wmv" => CategoryType.Video,
		".flv" => CategoryType.Video,
		".mkv" => CategoryType.Video,

		_ => CategoryType.Other,
	};

	private static void SeedData(
		DbContext context,
		bool arg2)
	{
		SeedCategory(context, CategoryType.Document);
		SeedCategory(context, CategoryType.Image);
		SeedCategory(context, CategoryType.Audio);
		SeedCategory(context, CategoryType.Video);
		SeedCategory(context, CategoryType.Other);
		SeedCategory(context, CategoryType.Unoccupied);
	}

	private static async Task SeedDataAsync(DbContext context, bool arg2, CancellationToken cancellationToken = default)
	{
		await SeedCategoryAsync(context, CategoryType.Document, cancellationToken);
		await SeedCategoryAsync(context, CategoryType.Image, cancellationToken);
		await SeedCategoryAsync(context, CategoryType.Audio, cancellationToken);
		await SeedCategoryAsync(context, CategoryType.Video, cancellationToken);
		await SeedCategoryAsync(context, CategoryType.Other, cancellationToken);
		await SeedCategoryAsync(context, CategoryType.Unoccupied, cancellationToken);
	}

	private static void SeedCategory(DbContext context, CategoryType type)
	{
		var category = context.Set<Category>().SingleOrDefault(x => x.Type == type);

		if (category == null)
		{
			category = new Category
			{
				Type = type,
				Created = DateTime.UtcNow,
			};

			context.Set<Category>().Add(category);
		}

		context.SaveChanges();
	}

	private static async Task SeedCategoryAsync(DbContext context, CategoryType type, CancellationToken cancellationToken = default)
	{
		var category = await context.Set<Category>().SingleOrDefaultAsync(x => x.Type == type, cancellationToken);

		if (category == null)
		{
			category = new Category
			{
				Type = type,
				Created = DateTime.UtcNow,
			};

			context.Set<Category>().Add(category);
		}

		await context.SaveChangesAsync(cancellationToken);
	}
}
