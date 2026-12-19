using System.Net;
using System.Text;
using Application.Email.DTOs;
using Domain.Enum;

namespace Application.Email.Htmls;

public static class CustoFixoLembreteHtmls
{
    private const string TemplateBase = """
<!DOCTYPE html>
<html lang="pt-BR" xmlns="http://www.w3.org/1999/xhtml">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <meta name="x-apple-disable-message-reformatting">
    <meta name="color-scheme" content="light only">
    <meta name="supported-color-schemes" content="light only">
    <title>Lembrete de Vencimento | FinanMap</title>
    <link rel="preconnect" href="https://fonts.googleapis.com">
    <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin>
    <link href="https://fonts.googleapis.com/css2?family=DM+Sans:wght@400;500;600;700&family=Outfit:wght@600;700&display=swap" rel="stylesheet">
    <style>
        html, body {
            margin: 0;
            padding: 0;
            background-color: #eef2f7;
            -webkit-font-smoothing: antialiased;
        }
        @media screen and (max-width: 600px) {
            .email-shell { width: 100% !important; border-radius: 12px !important; }
            .email-header { padding: 24px !important; }
            .email-content { padding: 28px 22px !important; }
            .email-footer { padding: 20px 22px 24px !important; }
            .cost-row-cell { display: block !important; width: 100% !important; text-align: left !important; }
            .cost-badge-cell { padding-top: 8px !important; }
        }
    </style>
</head>
<body style="margin: 0; padding: 0; background-color: #eef2f7;">
    <div style="display: none; max-height: 0; overflow: hidden; mso-hide: all; color: #eef2f7; opacity: 0;">
        @preheader
    </div>

    <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="width: 100%; background-color: #eef2f7; border-collapse: collapse;">
        <tr>
            <td align="center" valign="top" style="padding: 36px 20px;">
                <table class="email-shell" role="presentation" width="600" cellspacing="0" cellpadding="0" border="0" style="width: 600px; max-width: 600px; background-color: #ffffff; border: 1px solid #dbe3ee; border-radius: 18px; box-shadow: 0 10px 28px rgba(0, 31, 63, 0.07); border-collapse: separate; overflow: hidden;">
                    <!-- App-Native Gradient Header -->
                    <tr>
                        <td class="email-header" style="padding: 26px 36px; background-color: #001f3f; background-image: linear-gradient(135deg, #001f3f 0%, #002f5f 58%, #1d169c 100%); border-bottom: 3px solid #26a69a;">
                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
                                <tr>
                                    <td width="56" valign="middle" style="width: 56px;">
                                        <div style="width: 42px; height: 42px; line-height: 40px; border-radius: 12px; background-color: #00796b; border: 1px solid #26a69a; color: #ffffff; font-family: 'Outfit', 'Segoe UI', Arial, sans-serif; font-size: 16px; font-weight: 700; text-align: center; letter-spacing: 0.6px; box-sizing: border-box;">FM</div>
                                    </td>
                                    <td valign="middle">
                                        <div style="color: #ffffff; font-family: 'Outfit', 'Segoe UI', Arial, sans-serif; font-size: 22px; font-weight: 700; line-height: 26px; letter-spacing: -0.3px;">FinanMap</div>
                                        <div style="margin-top: 3px; color: #80cbc4; font-family: 'DM Sans', 'Segoe UI', Arial, sans-serif; font-size: 11px; font-weight: 600; letter-spacing: 0.9px; line-height: 15px; text-transform: uppercase;">Mapeando suas finanças, mês a mês</div>
                                    </td>
                                </tr>
                            </table>
                        </td>
                    </tr>

                    <!-- Body -->
                    <tr>
                        <td class="email-content" style="padding: 36px 36px 32px;">
                            <h1 style="margin: 0 0 18px; color: #001f3f; font-family: 'Outfit', 'Segoe UI', Arial, sans-serif; font-size: 24px; font-weight: 700; letter-spacing: -0.4px; line-height: 30px;">Olá, @nomeUsuario!</h1>

                            <!-- Alert Card -->
                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="width: 100%; margin-bottom: 24px; background-color: @corFundoAlerta; border: 1px solid @corBordaAlerta; border-radius: 12px; border-collapse: separate;">
                                <tr>
                                    <td style="padding: 16px 18px;">
                                        <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
                                            <tr>
                                                <td width="38" valign="middle">
                                                    <div style="width: 28px; height: 28px; background-color: @corFundoIconeAlerta; border-radius: 8px; color: #ffffff; font-family: 'Outfit', 'Segoe UI', Arial, sans-serif; font-size: @tamanhoFonteIconeAlerta; font-weight: 700; line-height: 28px; text-align: center;">@textoIconeAlerta</div>
                                                </td>
                                                <td valign="middle">
                                                    <p style="margin: 0; color: @corTextoAlerta; font-family: 'DM Sans', 'Segoe UI', Arial, sans-serif; font-size: 14px; line-height: 21px;">@mensagemAlerta</p>
                                                </td>
                                            </tr>
                                        </table>
                                    </td>
                                </tr>
                            </table>

                            <!-- Structured Fintech List Container -->
                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="width: 100%; margin-bottom: 24px; background-color: #ffffff; border: 1px solid @corBordaLista; border-radius: 14px; border-collapse: separate; overflow: hidden;">
                                <tr>
                                    <td style="padding: 12px 18px; background-color: @corFundoCabecalhoLista; border-bottom: 1px solid @corBordaCabecalhoLista;">
                                        <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
                                            <tr>
                                                <td style="color: @corTextoCabecalhoLista; font-family: 'DM Sans', 'Segoe UI', Arial, sans-serif; font-size: 11px; font-weight: 700; letter-spacing: 0.8px; text-transform: uppercase;">Custos fixos</td>
                                                <td align="right" style="color: @corTextoCabecalhoLista; font-family: 'DM Sans', 'Segoe UI', Arial, sans-serif; font-size: 11px; font-weight: 700; letter-spacing: 0.8px; text-transform: uppercase;">Vencimento</td>
                                            </tr>
                                        </table>
                                    </td>
                                </tr>
                                @itensHtml
                            </table>

                            <!-- Support Message -->
                            <p style="margin: 0; color: #475569; font-family: 'DM Sans', 'Segoe UI', Arial, sans-serif; font-size: 14px; line-height: 22px; text-wrap: balance;">Organize o pagamento para evitar multas e juros. Mantenha seu planejamento financeiro em dia!</p>
                        </td>
                    </tr>

                    <!-- Footer -->
                    <tr>
                        <td class="email-footer" style="padding: 22px 36px 26px; background-color: #f8fafc; border-top: 1px solid #e2e8f0;">
                            <p style="margin: 0 0 8px; color: #64748b; font-family: 'DM Sans', 'Segoe UI', Arial, sans-serif; font-size: 12px; line-height: 18px; text-align: center;">Você está recebendo este e-mail porque cadastrou custos fixos com lembretes no FinanMap.</p>
                            <p style="margin: 0 0 12px; color: #64748b; font-family: 'DM Sans', 'Segoe UI', Arial, sans-serif; font-size: 12px; line-height: 18px; text-align: center;">Se não desejar mais receber estas notificações, você pode desativá-las a qualquer momento acessando as configurações do seu perfil no aplicativo.</p>
                            <p style="margin: 0; color: #475569; font-family: 'DM Sans', 'Segoe UI', Arial, sans-serif; font-size: 12px; font-weight: 600; line-height: 18px; text-align: center;">Este é um e-mail automático, por favor não responda.</p>
                        </td>
                    </tr>
                </table>
            </td>
        </tr>
    </table>
</body>
</html>
""";

    public static string ObterHtmlLembrete(string nomeUsuario, List<CustoFixoLembreteItem> itens, TipoLembrete tipo)
    {
        var ehDiaDoVencimento = tipo == TipoLembrete.DiaDoVencimento;

        var preheader = ehDiaDoVencimento
            ? "Atenção: Você tem custos fixos que vencem hoje!"
            : "Lembrete: Você tem custos fixos com vencimento em 3 dias.";

        var corFundoAlerta = ehDiaDoVencimento ? "#fff5f5" : "#ecfeff";
        var corBordaAlerta = ehDiaDoVencimento ? "#feb2b2" : "#a5f3fc";
        var corFundoIconeAlerta = ehDiaDoVencimento ? "#c10015" : "#26a69a";
        var textoIconeAlerta = ehDiaDoVencimento ? "!" : "3d";
        var tamanhoFonteIconeAlerta = ehDiaDoVencimento ? "16px" : "12px";
        var corTextoAlerta = ehDiaDoVencimento ? "#7f1d1d" : "#004d40";
        var mensagemAlerta = ehDiaDoVencimento
            ? "<strong style=\"color: #c10015;\">Atenção:</strong> Você tem custos fixos que vencem <strong>hoje</strong>!"
            : "<strong>Lembrete:</strong> Você tem custos fixos com vencimento em <strong>3 dias</strong>.";

        var corBordaLista = ehDiaDoVencimento ? "#fecaca" : "#e2e8f0";
        var corFundoCabecalhoLista = ehDiaDoVencimento ? "#fff5f5" : "#f8fafc";
        var corBordaCabecalhoLista = ehDiaDoVencimento ? "#fecaca" : "#e2e8f0";
        var corTextoCabecalhoLista = ehDiaDoVencimento ? "#991b1b" : "#64748b";
        var corDivisorItem = ehDiaDoVencimento ? "#fee2e2" : "#f1f5f9";
        var corPontoItem = ehDiaDoVencimento ? "#c10015" : "#26a69a";

        var estiloBadge = ehDiaDoVencimento
            ? "display: inline-block; padding: 5px 12px; background-color: #c10015; border-radius: 9999px; color: #ffffff; font-family: 'DM Sans', 'Segoe UI', Arial, sans-serif; font-size: 11px; font-weight: 700; letter-spacing: 0.4px; text-transform: uppercase;"
            : "display: inline-block; padding: 5px 12px; background-color: #e8f5e9; border: 1px solid #a5d6a7; border-radius: 9999px; color: #1b5e20; font-family: 'DM Sans', 'Segoe UI', Arial, sans-serif; font-size: 11px; font-weight: 700; letter-spacing: 0.4px; text-transform: uppercase;";

        var textoBadge = ehDiaDoVencimento ? "Vence hoje" : "Vence em 3 dias";

        var itensSeguros = itens ?? new List<CustoFixoLembreteItem>();
        var itensBuilder = new StringBuilder();

        for (var i = 0; i < itensSeguros.Count; i++)
        {
            var nomeItemSeguro = WebUtility.HtmlEncode(itensSeguros[i]?.Nome ?? string.Empty);
            var bordaInferior = i < itensSeguros.Count - 1
                ? $" border-bottom: 1px solid {corDivisorItem};"
                : string.Empty;

            itensBuilder.AppendLine($"""
                                <tr>
                                    <td style="padding: 16px 18px;{bordaInferior}">
                                        <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
                                            <tr>
                                                <td class="cost-row-cell" valign="middle">
                                                    <table role="presentation" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
                                                        <tr>
                                                            <td width="18" valign="middle">
                                                                <div style="width: 8px; height: 8px; border-radius: 9999px; background-color: {corPontoItem};"></div>
                                                            </td>
                                                            <td valign="middle">
                                                                <span style="color: #001f3f; font-family: 'DM Sans', 'Segoe UI', Arial, sans-serif; font-size: 15px; font-weight: 600; line-height: 22px;">{nomeItemSeguro}</span>
                                                            </td>
                                                        </tr>
                                                    </table>
                                                </td>
                                                <td class="cost-row-cell cost-badge-cell" align="right" valign="middle" style="white-space: nowrap;">
                                                    <span style="{estiloBadge}">{textoBadge}</span>
                                                </td>
                                            </tr>
                                        </table>
                                    </td>
                                </tr>
            """);
        }

        var nomeUsuarioSeguro = WebUtility.HtmlEncode(nomeUsuario ?? string.Empty);

        // Substitui os placeholders internos antes de @nomeUsuario para evitar injeção cruzada
        // caso o nome do usuário contenha tokens como "@itensHtml".
        return TemplateBase
            .Replace("@preheader", preheader)
            .Replace("@corFundoAlerta", corFundoAlerta)
            .Replace("@corBordaAlerta", corBordaAlerta)
            .Replace("@corFundoIconeAlerta", corFundoIconeAlerta)
            .Replace("@tamanhoFonteIconeAlerta", tamanhoFonteIconeAlerta)
            .Replace("@textoIconeAlerta", textoIconeAlerta)
            .Replace("@corTextoAlerta", corTextoAlerta)
            .Replace("@mensagemAlerta", mensagemAlerta)
            .Replace("@corBordaLista", corBordaLista)
            .Replace("@corFundoCabecalhoLista", corFundoCabecalhoLista)
            .Replace("@corBordaCabecalhoLista", corBordaCabecalhoLista)
            .Replace("@corTextoCabecalhoLista", corTextoCabecalhoLista)
            .Replace("@itensHtml", itensBuilder.ToString())
            .Replace("@nomeUsuario", nomeUsuarioSeguro);
    }
}
