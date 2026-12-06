var builder = DistributedApplication.CreateBuilder(args);

// MediaStorage.Api binds Kestrel directly to ports 5000 (HTTP) and 5001 (HTTPS) via appsettings.json,
// so launch profile URLs are excluded and unproxied endpoints match Kestrel's configured ports.
var api = builder.AddProject<Projects.MediaStorage_Api>("api", options =>
    {
        options.ExcludeLaunchProfile = true;
    })
    .WithHttpEndpoint(port: 5000, targetPort: 5000, isProxied: false)
    .WithHttpsEndpoint(port: 5001, targetPort: 5001, isProxied: false)
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", builder.Environment.EnvironmentName)
    .WithEnvironment("ASPNETCORE_HOSTINGSTARTUPEXCLUDEASSEMBLIES", "Microsoft.WebTools.ApiEndpointDiscovery")
    .WithHttpHealthCheck("/health", endpointName: "http");

builder.AddProject<Projects.MediaStorage_Web>("web")
    .WithExternalHttpEndpoints()
    .WithReference(api)
    .WaitFor(api)
    .WithEnvironment("Api__BaseUrl", api.GetEndpoint("https"));

builder.Build().Run();
