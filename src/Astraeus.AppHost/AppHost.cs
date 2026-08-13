var builder = DistributedApplication.CreateBuilder(args);

var api = builder.AddProject<Projects.Astraeus_Api>("astraeus-api")
    .WithHttpHealthCheck("/health");

builder.AddProject<Projects.Astraeus_Blazor>("astraeus-blazor")
    .WithHttpHealthCheck("/health")
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();
