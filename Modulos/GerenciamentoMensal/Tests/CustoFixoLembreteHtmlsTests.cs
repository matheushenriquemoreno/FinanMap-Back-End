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

        Assert.Contains("<title>Lembrete de Vencimento | FinanMap</title>", htmlDecodificado);
        Assert.DoesNotContain("Direção 6", htmlDecodificado);
        Assert.Contains("Olá, João Silva!", htmlDecodificado);
        Assert.Contains("Lembrete: Você tem custos fixos com vencimento em 3 dias.", htmlDecodificado);
        Assert.Contains("Vencimento em 3 dias", htmlDecodificado);
        Assert.Contains("Vence em 3 dias", htmlDecodificado);
        Assert.Contains("Aluguel do Apartamento", htmlDecodificado);
        Assert.Contains("Conta de Internet (Fibra)", htmlDecodificado);
        Assert.Contains("#f0fdfa", html);
        Assert.Contains("#99e2d8", html);
        Assert.Contains("#bfeae4", html);
        Assert.Contains("#15756b", html);
        Assert.Contains("1px dashed #e5e7eb", html);
        Assert.Contains(">1</div>", html);
        Assert.Contains(">2</div>", html);
        Assert.Contains(">FM</div>", html);
        Assert.Contains("FinanMap", html);
        Assert.DoesNotContain("@nomeUsuario", html);
        Assert.DoesNotContain("@itensHtml", html);
        Assert.DoesNotContain("@preheader", html);
        Assert.DoesNotContain("@estiloSubtituloHero", html);
        Assert.DoesNotContain("@subtituloHero", html);
        Assert.DoesNotContain("@estiloBadgePrincipal", html);
        Assert.DoesNotContain("@textoBadgePrincipal", html);
        Assert.DoesNotContain("<svg", html);
        Assert.DoesNotContain("min-height: 100vh", html);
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

        Assert.Contains("<title>Lembrete de Vencimento | FinanMap</title>", htmlDecodificado);
        Assert.DoesNotContain("Direção 6", htmlDecodificado);
        Assert.Contains("Olá, Maria!", htmlDecodificado);
        Assert.Contains("Atenção: Você tem custos fixos que vencem hoje!", htmlDecodificado);
        Assert.Contains("Energia Elétrica", htmlDecodificado);
        Assert.Contains("Vence hoje", htmlDecodificado);
        Assert.Contains("#c10015", html);
        Assert.Contains("#fef2f2", html);
        Assert.Contains("#f5b8bf", html);
        Assert.Contains(">1</div>", html);
        Assert.DoesNotContain("border-bottom: 1px dashed #e5e7eb;", html);
        Assert.DoesNotContain("@nomeUsuario", html);
        Assert.DoesNotContain("@itensHtml", html);
        Assert.DoesNotContain("@preheader", html);
        Assert.DoesNotContain("@estiloSubtituloHero", html);
        Assert.DoesNotContain("@subtituloHero", html);
        Assert.DoesNotContain("@estiloBadgePrincipal", html);
        Assert.DoesNotContain("@textoBadgePrincipal", html);
        Assert.DoesNotContain("<svg", html);
        Assert.DoesNotContain("min-height: 100vh", html);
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
