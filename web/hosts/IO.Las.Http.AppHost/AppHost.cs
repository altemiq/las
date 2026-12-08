// -----------------------------------------------------------------------
// <copyright file="AppHost.cs" company="Altemiq">
// Copyright (c) Altemiq. All rights reserved.
// </copyright>
// -----------------------------------------------------------------------

var builder = DistributedApplication.CreateBuilder(args);

_ = builder
    .AddDotnetProject("web-server", "../workers/HttpServer.cs")
    .WithHttpEndpoint(targetPort: 5000);

await builder
    .Build()
    .RunAsync()
    .ConfigureAwait(false);