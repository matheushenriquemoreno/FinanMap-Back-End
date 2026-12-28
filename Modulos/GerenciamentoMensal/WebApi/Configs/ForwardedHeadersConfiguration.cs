using Microsoft.AspNetCore.HttpOverrides;

namespace WebApi.Configs;

/// <summary>
/// Configura a resolução do IP real do cliente atrás de proxies reversos.
/// A API fica atrás do Cloudflare em produção; sem isso, o rate limiting usa
/// o IP do edge/proxy e todos os usuários compartilham o mesmo bucket.
/// </summary>
public static class ForwardedHeadersConfiguration
{
    private static readonly string[] RedesConfiaveis =
    [
        // Loopback e redes privadas (proxy reverso local/container)
        "127.0.0.0/8",
        "10.0.0.0/8",
        "172.16.0.0/12",
        "192.168.0.0/16",
        "::1/128",
        "fc00::/7",

        // Faixas oficiais do Cloudflare (https://www.cloudflare.com/ips/)
        "173.245.48.0/20",
        "103.21.244.0/22",
        "103.22.200.0/22",
        "103.31.4.0/22",
        "141.101.64.0/18",
        "108.162.192.0/18",
        "190.93.240.0/20",
        "188.114.96.0/20",
        "197.234.240.0/22",
        "198.41.128.0/17",
        "162.158.0.0/15",
        "104.16.0.0/13",
        "104.24.0.0/14",
        "172.64.0.0/13",
        "131.0.72.0/22",
        "2400:cb00::/32",
        "2606:4700::/32",
        "2803:f800::/32",
        "2405:b500::/32",
        "2405:8100::/32",
        "2a06:98c0::/29",
        "2c0f:f248::/32",
    ];

    public static IServiceCollection AddForwardedHeadersConfigurados(this IServiceCollection services)
    {
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardedForHeaderName = "CF-Connecting-IP";
            options.ForwardLimit = 1;

            options.KnownProxies.Clear();
            options.KnownNetworks.Clear();

            foreach (var rede in RedesConfiaveis)
                options.KnownNetworks.Add(IPNetwork.Parse(rede));
        });

        return services;
    }
}
