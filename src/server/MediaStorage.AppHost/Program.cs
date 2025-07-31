var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.MediaStorage_Server_Api>("mediastorage-server-api");

builder.Build().Run();
