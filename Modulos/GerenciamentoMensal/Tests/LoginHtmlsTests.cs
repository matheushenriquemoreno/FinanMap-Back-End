using System.Net;
using Application.Email.Htmls;
using Xunit;

namespace Tests;

public class LoginHtmlsTests
{
    [Fact]
    public void ObterHtmlLogin_InsereCodigoEValidadeNoTemplate()
    {
        var html = LoginHtmls.ObterHtmlLogin("UVE96W", 15);
        var htmlDecodificado = WebUtility.HtmlDecode(html);

        Assert.Contains("UVE96W", htmlDecodificado);
        Assert.Contains("Seu código de acesso FinanMap chegou. Válido por 15 minutos.", htmlDecodificado);
        Assert.Contains("Válido por 15 minutos.", htmlDecodificado);
        Assert.Contains("<title>Código de acesso | FinanMap</title>", htmlDecodificado);
        Assert.DoesNotContain("Direção 6", htmlDecodificado);
        Assert.DoesNotContain("{{codigo}}", html);
        Assert.DoesNotContain("{{expiracao}}", html);
    }

    [Fact]
    public void ObterHtmlLogin_CodificaCodigoAntesDeInseriLoNoHtml()
    {
        var html = LoginHtmls.ObterHtmlLogin("<script>", 15);

        Assert.Contains("&lt;script&gt;", html);
        Assert.DoesNotContain("<script>", html);
    }

    [Fact]
    public void ObterHtmlLogin_UsaIdentidadeVisualDaDirecao6SemSvgOuImagemExterna()
    {
        var html = LoginHtmls.ObterHtmlLogin("123456", 10);
        var htmlDecodificado = WebUtility.HtmlDecode(html);

        Assert.Contains(">FM</div>", html);
        Assert.Contains("FinanMap", html);
        Assert.Contains("color: #111827;", html);
        Assert.Contains("border-bottom: 1px dashed #e5e7eb;", html);
        Assert.Contains(">1</div>", html);
        Assert.Contains(">2</div>", html);
        Assert.Contains("Informações importantes", htmlDecodificado);
        Assert.DoesNotContain("<svg", html);
        Assert.DoesNotContain("min-height: 100vh", html);
        Assert.DoesNotContain("logo-sem-fundo", html);
    }
}
