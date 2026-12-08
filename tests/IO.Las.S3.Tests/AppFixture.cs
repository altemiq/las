namespace Altemiq.IO.Las.S3;

using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

public class AppFixture : TUnit.Aspire.AspireFixture<Projects.IO_Las_AWS_AppHost>
{
    public Amazon.S3.IAmazonS3 CreateAmazonS3Client([ResourceName] string resourceName)
    {
        return App.Services.GetRequiredKeyedService<Amazon.S3.IAmazonS3>(resourceName);
    }

    protected override void ConfigureBuilder(Aspire.Hosting.Testing.IDistributedApplicationTestingBuilder builder)
    {
        _ = builder.Services.ConfigureHttpClientDefaults(static clientBuilder => clientBuilder.AddStandardResilienceHandler());
    }
}