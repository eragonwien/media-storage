namespace MediaStorage.Api.Common.Configuration;

public class StorageOptions
{
    public const string SectionName = "Storage";

    public string BasePath { get; set; } = "./storage";
    public string DatabasePath { get; set; } = "./storage/mediastorage.db";
}
