using System.Net;
using Application.Email.DTOs;
using Application.Email.Htmls;
using Domain.Enum;
using Xunit;

namespace Tests;

public class CustoFixoLembreteHtmlsTests
{
    [Fact]
    public void ObterHtmlLembrete_TipoAntecedencia_RenderizaItensEBadgeDe3Dias()
    {
        var itens = new List<CustoFixoLembreteItem>
        {
            new("Aluguel do Apartamento", 3),
            new("Conta de Internet (Fibra)", 3)
        };

        var html = CustoFixoLembreteHtmls.ObterHtmlLembrete("João Silva", itens, TipoLembrete.Antecedencia);
        var htmlDecodificado = WebUtility.HtmlDecode(html);

        Assert.Contains("Olá, João Silva!", htmlDecodificado);
        Assert.Contains("Lembrete:", htmlDecodificado);
        Assert.Contains("Aluguel do Apartamento", htmlDecodificado);
        Assert.Contains("Conta de Internet (Fibra)", htmlDecodificado);
        Assert.Contains("Vence em 3 dias", htmlDecodificado);
        Assert.Contains("#26a69a", html);
        Assert.Contains(">FM</div>", html);
        Assert.Contains("Outfit", html);
        Assert.Contains("DM Sans", html);
        Assert.DoesNotContain("@nomeUsuario", html);
        Assert.DoesNotContain("@itensHtml", html);
        Assert.DoesNotContain("@mensagemAlerta", html);
        Assert.DoesNotContain("@preheader", html);
        Assert.DoesNotContain("<svg", html);
        Assert.DoesNotContain("logo-sem-fundo", html);
    }

    [Fact]
    public void ObterHtmlLembrete_TipoDiaDoVencimento_RenderizaAlertaUrgenteEBadgeHoje()
    {
        var itens = new List<CustoFixoLembreteItem>
        {
            new("Energia Elétrica", 0)
        };

        var html = CustoFixoLembreteHtmls.ObterHtmlLembrete("Maria", itens, TipoLembrete.DiaDoVencimento);
        var htmlDecodificado = WebUtility.HtmlDecode(html);

        Assert.Contains("Olá, Maria!", htmlDecodificado);
        Assert.Contains("Atenção:", htmlDecodificado);
        Assert.Contains("Energia Elétrica", htmlDecodificado);
        Assert.Contains("Vence hoje", htmlDecodificado);
        Assert.Contains("#c10015", html);
        Assert.DoesNotContain("@nomeUsuario", html);
        Assert.DoesNotContain("@itensHtml", html);
        Assert.DoesNotContain("@mensagemAlerta", html);
        Assert.DoesNotContain("@preheader", html);
        Assert.DoesNotContain("<svg", html);
        Assert.DoesNotContain("logo-sem-fundo", html);
    }

    [Fact]
    public void ObterHtmlLembrete_CodificaNomeUsuarioEItensEEvitaInjecaoCruzada()
    {
        var itens = new List<CustoFixoLembreteItem>
        {
            new("<img src=x onerror=alert(1)>", 3)
        };

        var html = CustoFixoLembreteHtmls.ObterHtmlLembrete(
            "<script>alert(1)</script> @itensHtml",
            itens,
            TipoLembrete.Antecedencia);

        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt; @itensHtml", html);
        Assert.DoesNotContain("<script>", html);
        Assert.Contains("&lt;img src=x onerror=alert(1)&gt;", html);
        Assert.DoesNotContain("<img src=x", html);
    }
}
