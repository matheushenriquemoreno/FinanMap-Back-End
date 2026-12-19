using Application.Email.Htmls;
using Xunit;

namespace Tests;

public class LoginHtmlsTests
{
    [Fact]
    public void ObterHtmlLogin_InsereCodigoEValidadeNoTemplate()
    {
        var html = LoginHtmls.ObterHtmlLogin("UVE96W", 15);

        Assert.Contains("UVE96W", html);
        Assert.Contains("Válido por 15 minutos", html);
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
    public void ObterHtmlLogin_UsaIdentidadeVisualDaDirecao2SemSvgOuImagemExterna()
    {
        var html = LoginHtmls.ObterHtmlLogin("123456", 10);

        Assert.Contains(">FM</div>", html);
        Assert.Contains("FinanMap", html);
        Assert.Contains("Outfit", html);
        Assert.Contains("DM Sans", html);
        Assert.DoesNotContain("<svg", html);
        Assert.DoesNotContain("logo-sem-fundo", html);
    }
}
