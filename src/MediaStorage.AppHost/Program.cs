var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.MediaStorage_Api>("mediastorage-api");
builder.AddProject<Projects.MediaStorage_MobileApp>("mediastorage-mobileapp");

builder.Build().Run();
