using System.Globalization;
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
    <style>
        html, body {
            margin: 0;
            padding: 0;
            background-color: #f7f7f7;
            -webkit-font-smoothing: antialiased;
        }
        @media screen and (max-width: 600px) {
            .email-outer { padding: 16px 12px !important; }
            .email-card { width: 100% !important; border-radius: 14px !important; }
            .email-body { padding: 32px 22px 28px !important; }
            .hero-title { font-size: 24px !important; line-height: 30px !important; }
            .cost-pill { display: inline-block !important; margin-top: 8px !important; }
        }
    </style>
</head>
<body style="margin: 0; padding: 0; background-color: #f7f7f7; font-family: -apple-system, BlinkMacSystemFont, 'Inter', 'Segoe UI', Roboto, Helvetica, Arial, sans-serif;">
    <div style="display: none; max-height: 0; overflow: hidden; mso-hide: all; color: #f7f7f7; opacity: 0;">
        @preheader
    </div>

    <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="width: 100%; background-color: #f7f7f7; border-collapse: collapse;">
        <tr>
            <td class="email-outer" align="center" valign="top" style="padding: 36px 20px;">
                <!-- Single White Card -->
                <table class="email-card" role="presentation" width="600" cellspacing="0" cellpadding="0" border="0" style="width: 600px; max-width: 600px; background-color: #ffffff; border: 1px solid #e5e7eb; border-radius: 18px; border-collapse: separate;">
                    <tr>
                        <td class="email-body" style="padding: 44px 44px 36px;">

                            <!-- Centered Brand Header (White Top) -->
                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
                                <tr>
                                    <td align="center" style="padding-bottom: 24px;">
                                        <table role="presentation" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse; margin: 0 auto;">
                                            <tr>
                                                <td valign="middle" style="padding-right: 9px;">
                                                    <div style="width: 30px; height: 30px; line-height: 30px; border-radius: 8px; background-color: #1d169c; color: #ffffff; font-size: 12px; font-weight: 700; text-align: center; letter-spacing: 0.4px;">FM</div>
                                                </td>
                                                <td valign="middle">
                                                    <span style="color: #111827; font-size: 19px; font-weight: 700; letter-spacing: -0.3px; line-height: 24px;">FinanMap</span>
                                                </td>
                                            </tr>
                                        </table>
                                    </td>
                                </tr>
                            </table>

                            <!-- Centered Hero Copy -->
                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
                                <tr>
                                    <td align="center">
                                        <h1 class="hero-title" style="margin: 0 0 12px; color: #111827; font-size: 28px; font-weight: 700; letter-spacing: -0.5px; line-height: 34px;">Olá, @nomeUsuario!</h1>
                                        <p style="margin: 0 auto 22px; max-width: 410px; @estiloSubtituloHero">@subtituloHero</p>
                                    </td>
                                </tr>
                            </table>

                            <!-- Centered Soft Badge -->
                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
                                <tr>
                                    <td align="center" style="padding-bottom: 34px;">
                                        <span style="@estiloBadgePrincipal">@textoBadgePrincipal</span>
                                    </td>
                                </tr>
                            </table>

                            <!-- Secondary Section Title -->
                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
                                <tr>
                                    <td align="left" style="padding-bottom: 12px;">
                                        <h2 style="margin: 0; color: #111827; font-size: 15px; font-weight: 700; line-height: 22px;">Custos fixos</h2>
                                    </td>
                                </tr>
                            </table>

                            <!-- Light Gray Secondary Card with Dashed Dividers -->
                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="width: 100%; background-color: #f9fafb; border: 1px solid #e5e7eb; border-radius: 12px; border-collapse: separate;">
                                <tr>
                                    <td style="padding: 4px 24px;">
                                        <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
@itensHtml
                                        </table>
                                    </td>
                                </tr>
                            </table>

                            <!-- Supporting Message -->
                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
                                <tr>
                                    <td align="center" style="padding: 24px 12px 0;">
                                        <p style="margin: 0; color: #4b5563; font-size: 13px; line-height: 21px;">Organize o pagamento para evitar multas e juros. Mantenha seu planejamento financeiro em dia!</p>
                                    </td>
                                </tr>
                            </table>

                            <!-- Light Centered Footer -->
                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
                                <tr>
                                    <td align="center" style="padding: 26px 12px 0;">
                                        <p style="margin: 0 0 6px; color: #4b5563; font-size: 12px; line-height: 18px;">Você está recebendo este e-mail porque cadastrou custos fixos com lembretes no FinanMap.</p>
                                        <p style="margin: 0 0 8px; color: #6b7280; font-size: 12px; line-height: 18px;">Se não desejar mais receber estas notificações, você pode desativá-las a qualquer momento acessando as configurações do seu perfil no aplicativo.</p>
                                        <p style="margin: 0; color: #6b7280; font-size: 12px; font-weight: 600; line-height: 18px;">Este é um e-mail automático, por favor não responda.</p>
                                    </td>
                                </tr>
                            </table>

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

        var estiloSubtituloHero = ehDiaDoVencimento
            ? "color: #c10015; font-size: 15px; font-weight: 600; line-height: 23px;"
            : "color: #4b5563; font-size: 15px; line-height: 23px;";

        var subtituloHero = preheader;

        var estiloBadgePrincipal = ehDiaDoVencimento
            ? "display: inline-block; padding: 8px 22px; border-radius: 9999px; background-color: #fef2f2; border: 1px solid #f5b8bf; color: #c10015; font-size: 13px; font-weight: 700; line-height: 18px; letter-spacing: 0.1px;"
            : "display: inline-block; padding: 8px 20px; border-radius: 9999px; background-color: #f0fdfa; border: 1px solid #99e2d8; color: #15756b; font-size: 13px; font-weight: 600; line-height: 18px; letter-spacing: 0.1px;";

        var textoBadgePrincipal = ehDiaDoVencimento
            ? "Vence hoje"
            : "Vencimento em 3 dias";

        var estiloBadgeItem = ehDiaDoVencimento
            ? "display: inline-block; padding: 4px 11px; border-radius: 9999px; background-color: #fef2f2; border: 1px solid #f5b8bf; color: #c10015; font-size: 11px; font-weight: 700; line-height: 16px;"
            : "display: inline-block; padding: 4px 11px; border-radius: 9999px; background-color: #f0fdfa; border: 1px solid #bfeae4; color: #15756b; font-size: 11px; font-weight: 600; line-height: 16px;";

        var textoBadgeItem = ehDiaDoVencimento
            ? "Vence hoje"
            : "Vence em 3 dias";

        var itensSeguros = itens ?? new List<CustoFixoLembreteItem>();
        var itensBuilder = new StringBuilder();

        for (var i = 0; i < itensSeguros.Count; i++)
        {
            var numeroItem = (i + 1).ToString(CultureInfo.InvariantCulture);
            var nomeItemSeguro = WebUtility.HtmlEncode(itensSeguros[i]?.Nome ?? string.Empty);
            var bordaInferior = i < itensSeguros.Count - 1
                ? " border-bottom: 1px dashed #e5e7eb;"
                : string.Empty;

            itensBuilder.AppendLine($"""
                                            <tr>
                                                <td style="padding: 18px 0;{bordaInferior}">
                                                    <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
                                                        <tr>
                                                            <td width="44" valign="middle" style="width: 44px;">
                                                                <div style="width: 30px; height: 30px; line-height: 30px; border-radius: 8px; background-color: #ffffff; border: 1px solid #e5e7eb; color: #6b7280; font-size: 13px; font-weight: 600; text-align: center;">{numeroItem}</div>
                                                            </td>
                                                            <td valign="middle">
                                                                <div style="color: #111827; font-size: 15px; font-weight: 600; line-height: 22px;">{nomeItemSeguro}</div>
                                                            </td>
                                                            <td align="right" valign="middle" style="white-space: nowrap;">
                                                                <span class="cost-pill" style="{estiloBadgeItem}">{textoBadgeItem}</span>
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
            .Replace("@estiloSubtituloHero", estiloSubtituloHero)
            .Replace("@subtituloHero", subtituloHero)
            .Replace("@estiloBadgePrincipal", estiloBadgePrincipal)
            .Replace("@textoBadgePrincipal", textoBadgePrincipal)
            .Replace("@itensHtml", itensBuilder.ToString().TrimEnd('\r', '\n'))
            .Replace("@nomeUsuario", nomeUsuarioSeguro);
    }
}
