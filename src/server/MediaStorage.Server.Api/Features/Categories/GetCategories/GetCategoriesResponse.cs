using MediaStorage.Server.Data.Entities;
using MediaStorage.Server.Data.Enums;

namespace MediaStorage.Server.Api.Features.Categories.GetCategories;

public sealed class GetCategoriesResponse : List<GetCategoriesResponse.GetCategoriesResponseItem>
{
	public GetCategoriesResponse(IEnumerable<GetCategoriesResponseItem> items)
	{
		this.AddRange(items);
	}

	public sealed class GetCategoriesResponseItem(Category category)
	{
		public int Id { get; } = category.Id;

		public CategoryType Type { get; } = category.Type;

		public int FileCount { get; } = category.MediaFiles!.Count;

		public double Size { get; } = category.MediaFiles.Sum(x => x.Size);
	}
}
