using MediaStorage.Server.Api;
using MediaStorage.Server.Api.Middlewares;
using MediaStorage.Server.Api.Security;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Swagger.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Services
builder.Services.AddServices(builder.Configuration);

// API Versioning
builder.Services.AddVersioning();

// Authentication
builder.Services.AddAuthentication(Const.Security.AuthenticationScheme.ApiKey)
	.AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(Const.Security.AuthenticationScheme.ApiKey, null);

// Authorization
builder.Services.AddAuthorization();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlerMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();
app.MapUploadsEndpoints();

if (app.Environment.IsDevelopment())
{
	app.UseSwagger();
	app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.Run();
