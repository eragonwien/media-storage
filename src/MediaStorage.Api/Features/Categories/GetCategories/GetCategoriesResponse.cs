namespace MediaStorage.Api.Features.Categories.GetCategories;
using MediaStorage.Api.Common.Entities;
using MediaStorage.Api.Common.Enums;

public sealed class GetCategoriesResponse : List<GetCategoriesResponse.GetCategoriesResponseItem>
{
    public GetCategoriesResponse(IEnumerable<GetCategoriesResponseItem> items)
    {
        this.AddRange(items);
    }

    public sealed class GetCategoriesResponseItem(Category category, DriveInfo driveInfo)
    {
        public int Id { get; } = category.Id;

        public CategoryType Type { get; } = category.Type;

        public int FileCount { get; } = category.Type != CategoryType.Unoccupied ? category.MediaFiles!.Count : 0;

        public double Size { get; } = category.Type != CategoryType.Unoccupied ? category.MediaFiles!.Sum(x => x.Size) : driveInfo.AvailableFreeSpace;
    }
}
