using System.Globalization;
using System.Net;

namespace Application.Email.Htmls;

public static class LoginHtmls
{
    private const string HtmlLogin = """
<!DOCTYPE html>
<html lang="pt-BR" xmlns="http://www.w3.org/1999/xhtml">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <meta name="x-apple-disable-message-reformatting">
    <meta name="color-scheme" content="light only">
    <meta name="supported-color-schemes" content="light only">
    <title>Código de acesso | FinanMap</title>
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
            .access-code { font-size: 26px !important; letter-spacing: 5px !important; }
            .hero-title { font-size: 24px !important; line-height: 30px !important; }
        }
    </style>
</head>
<body style="margin: 0; padding: 0; background-color: #f7f7f7; font-family: -apple-system, BlinkMacSystemFont, 'Inter', 'Segoe UI', Roboto, Helvetica, Arial, sans-serif;">
    <div style="display: none; max-height: 0; overflow: hidden; mso-hide: all; color: #f7f7f7; opacity: 0;">
        Seu código de acesso FinanMap chegou. Válido por {{expiracao}} minutos.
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

                            <!-- Centered Hero Copy (Discreet Typographic Eyebrow) -->
                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
                                <tr>
                                    <td align="center">
                                        <p style="margin: 0 0 10px; color: #26a69a; font-size: 11px; font-weight: 700; letter-spacing: 1.2px; line-height: 16px; text-transform: uppercase;">Acesso seguro</p>
                                        <h1 class="hero-title" style="margin: 0 0 12px; color: #111827; font-size: 28px; font-weight: 700; letter-spacing: -0.5px; line-height: 34px;">Seu código chegou.</h1>
                                        <p style="margin: 0 auto 28px; max-width: 410px; color: #4b5563; font-size: 15px; line-height: 23px;">Use o código abaixo para entrar na sua conta. Ele é pessoal e não deve ser compartilhado.</p>
                                    </td>
                                </tr>
                            </table>

                            <!-- Sober High-Contrast Code Block -->
                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
                                <tr>
                                    <td align="center" style="padding-bottom: 36px;">
                                        <table role="presentation" cellspacing="0" cellpadding="0" border="0" style="width: 100%; max-width: 360px; margin: 0 auto; background-color: #f9fafb; border: 1px solid #e5e7eb; border-radius: 12px; border-collapse: separate;">
                                            <tr>
                                                <td align="center" style="padding: 22px 24px 24px;">
                                                    <div style="margin: 0 0 10px; color: #6b7280; font-size: 11px; font-weight: 600; letter-spacing: 1.1px; text-transform: uppercase;">Código de acesso</div>
                                                    <div class="access-code" style="color: #111827; font-family: 'SFMono-Regular', Consolas, 'Liberation Mono', Menlo, monospace; font-size: 34px; font-weight: 700; letter-spacing: 7px; line-height: 40px; font-variant-numeric: tabular-nums;">{{codigo}}</div>
                                                </td>
                                            </tr>
                                        </table>
                                    </td>
                                </tr>
                            </table>

                            <!-- Secondary Section Title -->
                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
                                <tr>
                                    <td align="left" style="padding-bottom: 12px;">
                                        <h2 style="margin: 0; color: #111827; font-size: 15px; font-weight: 700; line-height: 22px;">Informações importantes</h2>
                                    </td>
                                </tr>
                            </table>

                            <!-- Light Gray Secondary Card with Dashed Dividers -->
                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="width: 100%; background-color: #f9fafb; border: 1px solid #e5e7eb; border-radius: 12px; border-collapse: separate;">
                                <tr>
                                    <td style="padding: 4px 24px;">
                                        <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
                                            <!-- Item 1 -->
                                            <tr>
                                                <td style="padding: 18px 0; border-bottom: 1px dashed #e5e7eb;">
                                                    <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
                                                        <tr>
                                                            <td width="44" valign="top" style="width: 44px;">
                                                                <div style="width: 30px; height: 30px; line-height: 30px; border-radius: 8px; background-color: #ffffff; border: 1px solid #e5e7eb; color: #6b7280; font-size: 13px; font-weight: 600; text-align: center;">1</div>
                                                            </td>
                                                            <td valign="top">
                                                                <div style="color: #111827; font-size: 14px; font-weight: 600; line-height: 20px;">Válido por {{expiracao}} minutos.</div>
                                                                <div style="margin-top: 3px; color: #4b5563; font-size: 13px; line-height: 19px;">Após esse prazo, solicite um novo código.</div>
                                                            </td>
                                                        </tr>
                                                    </table>
                                                </td>
                                            </tr>
                                            <!-- Item 2 -->
                                            <tr>
                                                <td style="padding: 18px 0;">
                                                    <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
                                                        <tr>
                                                            <td width="44" valign="top" style="width: 44px;">
                                                                <div style="width: 30px; height: 30px; line-height: 30px; border-radius: 8px; background-color: #ffffff; border: 1px solid #e5e7eb; color: #6b7280; font-size: 13px; font-weight: 600; text-align: center;">2</div>
                                                            </td>
                                                            <td valign="top">
                                                                <div style="color: #111827; font-size: 14px; font-weight: 600; line-height: 20px;">Não foi você?</div>
                                                                <div style="margin-top: 3px; color: #4b5563; font-size: 13px; line-height: 19px;">Ignore esta mensagem. Nenhum acesso será realizado sem este código.</div>
                                                            </td>
                                                        </tr>
                                                    </table>
                                                </td>
                                            </tr>
                                        </table>
                                    </td>
                                </tr>
                            </table>

                            <!-- Light Centered Footer -->
                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
                                <tr>
                                    <td align="center" style="padding: 28px 16px 0;">
                                        <p style="margin: 0; color: #6b7280; font-size: 12px; line-height: 19px;">Este é um e-mail automático do FinanMap. Por favor, não responda a esta mensagem.</p>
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

    public static string ObterHtmlLogin(string codigo, int minutosExpiracao)
    {
        return HtmlLogin
            .Replace("{{codigo}}", WebUtility.HtmlEncode(codigo))
            .Replace("{{expiracao}}", minutosExpiracao.ToString(CultureInfo.InvariantCulture));
    }
}
