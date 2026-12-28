using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WebApi.Configs;
using Xunit;

namespace Tests;

public class ForwardedHeadersConfigurationTests
{
    [Fact]
    public void ForwardedHeaders_UsaCfConnectingIpERedesConfiaveis()
    {
        var services = new ServiceCollection();
        services.AddForwardedHeadersConfigurados();

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;

        Assert.Equal("CF-Connecting-IP", options.ForwardedForHeaderName);
        Assert.Equal(1, options.ForwardLimit);
        Assert.True(options.ForwardedHeaders.HasFlag(ForwardedHeaders.XForwardedFor));
        Assert.True(options.ForwardedHeaders.HasFlag(ForwardedHeaders.XForwardedProto));
        Assert.Contains(options.KnownNetworks, n => n.Prefix.Equals(System.Net.IPAddress.Parse("104.16.0.0")) && n.PrefixLength == 13);
        Assert.Contains(options.KnownNetworks, n => n.Prefix.Equals(System.Net.IPAddress.Parse("2606:4700::")) && n.PrefixLength == 32);
        Assert.DoesNotContain(options.KnownNetworks, n => n.PrefixLength == 0);
    }
}
