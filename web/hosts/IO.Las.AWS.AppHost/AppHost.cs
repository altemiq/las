// -----------------------------------------------------------------------
// <copyright file="AppHost.cs" company="Altemiq">
// Copyright (c) Altemiq. All rights reserved.
// </copyright>
// -----------------------------------------------------------------------

const string ProfileName = "LAS";

var builder = DistributedApplication.CreateBuilder(args);

var profiles = builder
    .AddAWSProfileConfig("aws")
    .AsConfigurationFile()
    .WithProfile(ProfileName);

var ministack = builder
    .AddMiniStack("ministack", regionEndPoint: Amazon.RegionEndpoint.APSoutheast2, services: MiniStackServices.SimpleStorageService)
    .WithReference(profiles)
    .EnsureBucket("lidar", ProfileName);

if (FindDataDirectory(builder.AppHostDirectory) is { } rootDirectory)
{
    _ = ministack.WithMirror(rootDirectory, "lidar", isReadOnly: true);
}

builder.AddAmazonS3(ministack, builder.AddAWSSDKConfig().WithProfile(ProfileName));

await builder.Build().RunAsync().ConfigureAwait(false);

static string? FindDataDirectory(string path)
{
    return Path.Join(path, "data") switch
    {
        var desiredPath when Directory.Exists(desiredPath) => desiredPath,
        _ when Path.GetDirectoryName(path) is { } parentPath => FindDataDirectory(parentPath),
        _ => null,
    };
}