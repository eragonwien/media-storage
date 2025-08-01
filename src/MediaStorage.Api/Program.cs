using MediaStorage.Api;
using MediaStorage.Api.Features.Storage.GetStorageOverview;
using MediaStorage.Api.Middlewares;
using MediaStorage.Api.Security;
using MediaStorage.ServiceDefaults;
using Microsoft.AspNetCore.Authentication;
using System.Text.Json;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddOpenApi();

// Services
builder.Services.AddServices(builder.Configuration);

// API Versioning
builder.Services.AddVersioning();

// Authentication
builder.Services.AddAuthentication(Constants.Security.AuthenticationScheme.ApiKey)
    .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(Constants.Security.AuthenticationScheme.ApiKey, null);

// Authorization
builder.Services.AddAuthorization();

// JSON options
builder.Services.ConfigureHttpJsonOptions(x =>
{
    x.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    x.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    x.SerializerOptions.PropertyNameCaseInsensitive = true;
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

var app = builder.Build();

app.UseMiddleware<ExceptionHandlerMiddleware>();

app.UseAuthentication();
app.UseAuthorization();
app.UseCors();

app.MapOpenApi();
app.MapDefaultEndpoints();
app.MapUploadsEndpoints();
app.MapCategoriesEndpoints();
app.MapMediaFilesEndpoints();
app.MapGetStorageOverviewEndpoint();
app.UseHttpsRedirection();
app.Run();
