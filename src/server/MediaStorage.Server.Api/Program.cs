using MediaStorage.Server.Api.Features.Uploads.InitializeUpload;
using MediaStorage.Server.Api.Middlewares;
using MediaStorage.Server.Api.Workers;
using MediaStorage.Server.Data;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddMediaStorageDbContext(builder.Configuration.GetConnectionString("DefaultConnection")!);
builder.Services.AddHostedService<MasterWorker>();

var app = builder.Build();

app.UseMiddleware<ApiKeyAuthorizationMiddleware>();
app.UseMiddleware<ExceptionHandlerMiddleware>();
app.UseHttpLogging();

app.MapDefaultEndpoints();
app.MapInitializeUploadEndpoint();

if (app.Environment.IsDevelopment())
{
	app.UseSwagger();
	app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.Run();
