var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.MediaStorage_Api>("mediastorage-api");

builder.Build().Run();
