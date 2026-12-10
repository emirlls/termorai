<!DOCTYPE html>
<html lang="{{ L "Email:Language" }}">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <meta name="color-scheme" content="light">
  <meta name="supported-color-schemes" content="light">
  <title>Termorai</title>
</head>
<body style="margin:0;padding:0;background-color:#f3f5fa;-webkit-text-size-adjust:100%;">
  <!-- Mail clients ignore <style> blocks unevenly; everything is inline and laid out with tables. -->
  <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background-color:#f3f5fa;">
    <tr>
      <td align="center" style="padding:32px 16px;">
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="max-width:560px;">
          <tr>
            <td style="background-color:#12203a;border-radius:16px 16px 0 0;padding:22px 32px;">
              <span style="font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;font-size:22px;font-weight:700;color:#ffffff;">Career</span><span style="font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;font-size:22px;font-weight:700;color:#f4b43c;">Pilot</span>
            </td>
          </tr>
          <tr>
            <td style="height:4px;line-height:4px;font-size:0;background-color:#2743d6;">&nbsp;</td>
          </tr>
          <tr>
            <td style="background-color:#ffffff;border-radius:0 0 16px 16px;padding:36px 32px 32px;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;color:#12203a;">
              {{ content }}
            </td>
          </tr>
          <tr>
            <td align="center" style="padding:18px 8px 0;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;font-size:12px;line-height:18px;color:#6b7690;">
              {{ L "Email:Footer" }}
            </td>
          </tr>
        </table>
      </td>
    </tr>
  </table>
</body>
</html>
