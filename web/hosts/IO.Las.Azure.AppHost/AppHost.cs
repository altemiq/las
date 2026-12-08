// -----------------------------------------------------------------------
// <copyright file="AppHost.cs" company="Altemiq">
// Copyright (c) Altemiq. All rights reserved.
// </copyright>
// -----------------------------------------------------------------------

var builder = DistributedApplication.CreateBuilder(args);

var azure = builder
    .AddAzureStorage("azure")
    .RunAsEmulator()
    .AddBlobs("blobs");

_ = builder
    .AddDotnetProject("seeder", "../workers/Seeder.cs")
    .WithReference(azure)
    .WaitFor(azure);

await builder
    .Build()
    .RunAsync()
    .ConfigureAwait(false);