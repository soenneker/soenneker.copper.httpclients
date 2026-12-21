using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Utils.HttpClientCache;

namespace Soenneker.Copper.HttpClients.Tests;

public sealed class ClientConfigurationTests
{
    [Test]
    public async Task CachedClientAndNewProviderUseIndependentSettings(CancellationToken cancellationToken)
    {
        using var cache = new HttpClientCache();
        IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection().Build();
        config["Copper:ApiKey"] = "sample";
        config["Copper:Email"] = "sample";

        await using var first = new CopperOpenApiHttpClient(cache, config);
        var original = await first.Get(cancellationToken);
        if (original.BaseAddress != new Uri("https://api.copper.com/developer_api/v1/"))
            throw new InvalidOperationException("Unexpected initial endpoint.");
        if (original.DefaultRequestHeaders.GetValues("X-PW-AccessToken").Single() != "sample")
            throw new InvalidOperationException("Unexpected default header.");

        config["Copper:ClientBaseUrl"] = "https://override.invalid/api///";
        config["Copper:AuthHeaderName"] = "X-Example";
        config["Copper:AuthHeaderValueTemplate"] = "key-{token}-{token}";
        if (!ReferenceEquals(original, await first.Get(cancellationToken)))
            throw new InvalidOperationException("The cached client changed.");

        await using var second = new CopperOpenApiHttpClient(cache, config);
        var client = await second.Get(cancellationToken);
        if (ReferenceEquals(original, client) || client.BaseAddress != new Uri("https://override.invalid/api/"))
            throw new InvalidOperationException("New provider did not use the configured endpoint.");
        if (client.DefaultRequestHeaders.GetValues("X-Example").Single() != "key-sample-sample")
            throw new InvalidOperationException("Custom token substitution failed.");
        if (client.DefaultRequestHeaders.GetValues("X-PW-UserEmail").Single() != "sample" ||
            client.DefaultRequestHeaders.GetValues("X-PW-Application").Single() != "developer_api")
            throw new InvalidOperationException("Missing Copper headers.");
    }
}
