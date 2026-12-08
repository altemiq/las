#!/usr/bin/env dotnet

#:sdk Microsoft.NET.Sdk.Web
#:package Azure.Storage.Blobs@12.30.1
#:package Microsoft.Extensions.Hosting@11.0.0
#:include Extensions.cs

using System.Diagnostics;
using Azure.Storage.Blobs;

var builder = Host
    .CreateApplicationBuilder(args)
    .ConfigureOpenTelemetry();

builder.Services
    .AddSingleton(new ActivitySource(builder.Environment.ApplicationName))
    .AddHostedService<Seeder>();

using var host = builder.Build();

await host.RunAsync().ConfigureAwait(false);

/// <summary>
/// The data seeder.
/// </summary>
/// <param name="activitySource">The activity source.</param>
/// <param name="configuration">The configuration.</param>
/// <param name="appLifetime">The application lifetime.</param>
/// <param name="logger">The logger.</param>
sealed class Seeder(
    ActivitySource activitySource,
    IConfiguration configuration,
    IHostApplicationLifetime appLifetime,
    ILogger<Seeder> logger) : BackgroundService
{
    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var activity = activitySource.StartActivity("seeding", ActivityKind.Internal);

        if (FindDataDirectory(Environment.CurrentDirectory) is { } rootDirectory)
        {
            var connectionString =
                configuration.GetConnectionString("blobs")
                ?? throw new InvalidOperationException("Missing connection string 'blobs'");

            await SeedAsync(
                new BlobServiceClient(connectionString),
                rootDirectory,
                logger,
                stoppingToken).ConfigureAwait(false);
        }

        appLifetime.StopApplication();

        static string? FindDataDirectory(string path)
        {
            return Path.Join(path, "data") switch
            {
                var desiredPath when Directory.Exists(desiredPath) => desiredPath,
                _ when Path.GetDirectoryName(path) is { } parentPath => FindDataDirectory(parentPath),
                _ => null,
            };
        }

        static async Task SeedAsync(
            BlobServiceClient blobServiceClient,
            string seedFolder,
            ILogger? logger,
            CancellationToken cancellationToken = default)
        {
            const string containerName = "lidar";

            var container =
                blobServiceClient.GetBlobContainerClient(containerName);

            _ = await container
                .CreateIfNotExistsAsync(cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            if (!Directory.Exists(seedFolder))
            {
                logger?.LogWarning("Seed folder not found: {Folder}", seedFolder);
                return;
            }

            foreach (var file in Directory.EnumerateFiles(seedFolder, "*", SearchOption.AllDirectories))
            {
                var relativePath = Path
                    .GetRelativePath(seedFolder, file)
                    .Replace(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

                var blob = container.GetBlobClient(relativePath);

                var exists = await blob
                    .ExistsAsync(cancellationToken)
                    .ConfigureAwait(false);

                if (exists)
                {
                    logger?.LogDebug("Skipping existing blob: {Blob}", relativePath);
                    continue;
                }

                logger?.LogInformation("Uploading: {Blob}", relativePath);

                var stream = File.OpenRead(file);
                await using (stream.ConfigureAwait(false))
                {
                    _ = await blob.UploadAsync(stream, cancellationToken).ConfigureAwait(false);
                }
            }

            logger?.LogInformation("Storage seed completed");
        }
    }
}