using MediaStorage.Server.Api;
using MediaStorage.Server.Api.Middlewares;
using MediaStorage.Server.Api.Security;
using Microsoft.AspNetCore.Authentication;
using System.Text.Json;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Swagger.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Services
builder.Services.AddServices(builder.Configuration);

// Anti-forgery
builder.Services.AddAntiforgery();

// API Versioning
builder.Services.AddVersioning();

// Authentication
builder.Services.AddAuthentication(Const.Security.AuthenticationScheme.ApiKey)
	.AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(Const.Security.AuthenticationScheme.ApiKey, null);

// Authorization
builder.Services.AddAuthorization();

// JSON options
builder.Services.ConfigureHttpJsonOptions(x =>
{
	x.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
	x.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

var app = builder.Build();

app.UseMiddleware<ExceptionHandlerMiddleware>();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapDefaultEndpoints();
app.MapUploadsEndpoints();
app.MapSecurityEndpoints();

if (app.Environment.IsDevelopment())
{
	app.UseSwagger();
	app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.Run();
