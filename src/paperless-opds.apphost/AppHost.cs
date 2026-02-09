var builder = DistributedApplication.CreateBuilder(args);

#pragma warning disable ASPIRECERTIFICATES001 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.

var redis = builder.AddRedis("redis")
    .WithoutHttpsCertificate();

var paperlessNgx = builder.AddPaperlessNgx("paperless-ngx")
    .WithRedis(redis)
    .WithDataVolume()
    .WithMediaVolume()
    .WithAdminUser();

var apiService = builder.AddProject<Projects.paperless_opds>("apiservice")
    .WithHttpHealthCheck("/health")
    .WithReference(paperlessNgx)
    .WaitFor(paperlessNgx);

builder.Build().Run();
