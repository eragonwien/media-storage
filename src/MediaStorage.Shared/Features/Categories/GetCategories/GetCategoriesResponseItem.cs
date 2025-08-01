namespace MediaStorage.Shared.Features.Categories.GetCategories;

using MediaStorage.Shared.Common.Enums;

public sealed record GetCategoriesResponseItem(int Id, CategoryType Type, int FileCount, double Size);
//{
//    //public required int Id { get; set; }

//    //public required CategoryType Type { get; set; }

//    ////public int FileCount { get; set; } = category.Type != CategoryType.Unoccupied ? category.MediaFiles!.Count : 0;
//    //public required int FileCount { get; set; }

//    ////public double Size { get; } = category.Type != CategoryType.Unoccupied ? category.MediaFiles!.Sum(x => x.Size) : driveInfo.AvailableFreeSpace;
//    //public required double Size { get; set; }
//}
