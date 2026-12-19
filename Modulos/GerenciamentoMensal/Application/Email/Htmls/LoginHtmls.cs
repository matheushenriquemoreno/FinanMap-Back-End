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
            .access-code { font-size: 32px !important; letter-spacing: 6px !important; }
        }
    </style>
</head>
<body style="margin: 0; padding: 0; background-color: #eef2f7;">
    <div style="display: none; max-height: 0; overflow: hidden; mso-hide: all; color: #eef2f7; opacity: 0;">
        Seu código de acesso FinanMap chegou. Válido por {{expiracao}} minutos.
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
                        <td class="email-content" style="padding: 38px 36px 32px;">
                            <!-- Pill Eyebrow -->
                            <table role="presentation" cellspacing="0" cellpadding="0" border="0" style="margin-bottom: 14px; border-collapse: collapse;">
                                <tr>
                                    <td style="background-color: #e0f2f1; border: 1px solid #b2dfdb; border-radius: 9999px; padding: 4px 12px;">
                                        <span style="color: #00695c; font-family: 'DM Sans', 'Segoe UI', Arial, sans-serif; font-size: 11px; font-weight: 700; letter-spacing: 0.8px; text-transform: uppercase;">Acesso seguro</span>
                                    </td>
                                </tr>
                            </table>

                            <h1 style="margin: 0 0 12px; color: #001f3f; font-family: 'Outfit', 'Segoe UI', Arial, sans-serif; font-size: 28px; font-weight: 700; letter-spacing: -0.5px; line-height: 34px;">Seu código chegou.</h1>
                            <p style="margin: 0 0 28px; color: #475569; font-family: 'DM Sans', 'Segoe UI', Arial, sans-serif; font-size: 15px; line-height: 24px;">Use o código abaixo para entrar na sua conta. Ele é pessoal e não deve ser compartilhado.</p>

                            <!-- Elevated OTP Card -->
                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="width: 100%; background-color: #f8fafc; border: 1px solid #cbd5e1; border-top: 4px solid #1d169c; border-radius: 14px; border-collapse: separate;">
                                <tr>
                                    <td align="center" style="padding: 24px 20px 26px;">
                                        <div style="margin: 0 0 10px; color: #475569; font-family: 'DM Sans', 'Segoe UI', Arial, sans-serif; font-size: 11px; font-weight: 700; letter-spacing: 1.3px; line-height: 16px; text-transform: uppercase;">Código de acesso</div>
                                        <div class="access-code" style="color: #1d169c; font-family: 'Outfit', 'Segoe UI', Arial, sans-serif; font-size: 40px; font-weight: 700; letter-spacing: 8px; line-height: 46px; font-variant-numeric: tabular-nums;">{{codigo}}</div>
                                    </td>
                                </tr>
                            </table>

                            <!-- Validity Strip -->
                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="width: 100%; margin-top: 20px; border-collapse: collapse;">
                                <tr>
                                    <td style="padding: 12px 16px; background-color: #f1f5f9; border-radius: 10px;">
                                        <table role="presentation" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
                                            <tr>
                                                <td width="30" valign="middle">
                                                    <div style="width: 20px; height: 20px; background-color: #e0f2f1; border: 1px solid #80cbc4; border-radius: 9999px; color: #00796b; font-family: 'Outfit', 'Segoe UI', Arial, sans-serif; font-size: 12px; font-weight: 700; line-height: 18px; text-align: center; box-sizing: border-box;">i</div>
                                                </td>
                                                <td valign="middle">
                                                    <p style="margin: 0; color: #334155; font-family: 'DM Sans', 'Segoe UI', Arial, sans-serif; font-size: 13px; line-height: 20px;"><strong style="color: #001f3f;">Válido por {{expiracao}} minutos.</strong> Após esse prazo, solicite um novo código.</p>
                                                </td>
                                            </tr>
                                        </table>
                                    </td>
                                </tr>
                            </table>

                            <!-- Security Notice Card -->
                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="width: 100%; margin-top: 16px; background-color: #ffffff; border: 1px solid #e2e8f0; border-radius: 12px; border-collapse: separate;">
                                <tr>
                                    <td style="padding: 14px 16px;">
                                        <table role="presentation" cellspacing="0" cellpadding="0" border="0" style="border-collapse: collapse;">
                                            <tr>
                                                <td width="30" valign="top" style="padding-top: 1px;">
                                                    <div style="width: 20px; height: 20px; background-color: #eef2ff; border: 1px solid #c7d2fe; border-radius: 6px; color: #1d169c; font-family: 'Outfit', 'Segoe UI', Arial, sans-serif; font-size: 12px; font-weight: 700; line-height: 18px; text-align: center; box-sizing: border-box;">!</div>
                                                </td>
                                                <td valign="top">
                                                    <p style="margin: 0; color: #475569; font-family: 'DM Sans', 'Segoe UI', Arial, sans-serif; font-size: 13px; line-height: 20px;"><strong style="color: #001f3f;">Não foi você?</strong> Ignore esta mensagem. Nenhum acesso será realizado sem este código.</p>
                                                </td>
                                            </tr>
                                        </table>
                                    </td>
                                </tr>
                            </table>
                        </td>
                    </tr>

                    <!-- Footer -->
                    <tr>
                        <td class="email-footer" style="padding: 20px 36px 26px; background-color: #f8fafc; border-top: 1px solid #e2e8f0;">
                            <p style="margin: 0; color: #64748b; font-family: 'DM Sans', 'Segoe UI', Arial, sans-serif; font-size: 12px; line-height: 19px; text-align: center;">Este é um e-mail automático do FinanMap. Por favor, não responda a esta mensagem.</p>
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
