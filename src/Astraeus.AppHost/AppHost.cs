var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("astraeus")
    .WithDataVolume("astraeus-data")
    .WithPgWeb()
    .AddDatabase("PostgresDb");

var api = builder.AddProject<Projects.Astraeus_Api>("astraeus-api")
    .WithHttpHealthCheck("/health")
    .WaitFor(postgres)
    .WithReference(postgres);

builder.AddProject<Projects.Astraeus_Blazor>("astraeus-blazor")
    .WithHttpHealthCheck("/health")
    .WithEnvironment("ConnectionStrings__Api", api.GetEndpoint("https"))
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();
