using FluentValidation;
using MediaStorage.Server.Api;
using MediaStorage.Server.Api.Features.Uploads.CompleteUpload;
using MediaStorage.Server.Api.Features.Uploads.InitializeUpload;
using MediaStorage.Server.Api.Features.Uploads.UploadContent;
using MediaStorage.Server.Api.Middlewares;
using MediaStorage.Server.Api.Security;
using MediaStorage.Server.Api.Workers;
using MediaStorage.Server.Data;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddMediaStorageDbContext(builder.Configuration.GetConnectionString("DefaultConnection")!);
builder.Services.AddHostedService<MasterWorker>();

builder.Services.AddScoped<IValidator<InitializeUploadRequest>, InitializeUploadRequestValidator>();

builder.Services.AddAuthentication(Const.Security.AuthenticationScheme.ApiKey)
	.AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(Const.Security.AuthenticationScheme.ApiKey, null);

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlerMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();
app.MapInitializeUploadEndpoint();
app.MapUploadContentEndpoint();
app.MapCompleteUploadEndpoint();

if (app.Environment.IsDevelopment())
{
	app.UseSwagger();
	app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.Run();
