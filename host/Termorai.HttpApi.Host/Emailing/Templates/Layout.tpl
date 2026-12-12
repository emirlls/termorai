<!DOCTYPE html>
<html lang="{{ L "Email:Language" }}">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <meta name="color-scheme" content="light">
  <meta name="supported-color-schemes" content="light">
  <title>Termorai</title>
</head>
<body style="margin:0;padding:0;background-color:#f4f3ee;-webkit-text-size-adjust:100%;">
  <!-- Mail clients ignore <style> blocks unevenly; everything is inline and laid out with tables. The colours are the
       web client's light theme (primary #1d4f47, accent #c8932f, paper #f4f3ee). The mark is drawn with a table cell,
       because most clients block SVG and the web client ships no raster logo. -->
  <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background-color:#f4f3ee;">
    <tr>
      <td align="center" style="padding:32px 16px;">
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="max-width:560px;">
          <tr>
            <td style="padding:0 4px 18px;">
              <table role="presentation" cellpadding="0" cellspacing="0" border="0">
                <tr>
                  <td width="34" height="34" align="center" valign="middle" bgcolor="#1d4f47" style="width:34px;height:34px;border-radius:9px;font-family:Georgia,'Times New Roman',serif;font-size:19px;font-weight:700;line-height:34px;color:#f4f3ee;">T</td>
                  <td style="padding-left:10px;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;font-size:21px;font-weight:700;letter-spacing:-0.2px;color:#17211f;">Termorai<span style="color:#c8932f;">.</span></td>
                </tr>
              </table>
            </td>
          </tr>
          <tr>
            <td style="background-color:#ffffff;border:1px solid #e0ded4;border-top:4px solid #1d4f47;border-radius:14px;padding:34px 32px 30px;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;color:#17211f;">
              {{ content }}
            </td>
          </tr>
          <tr>
            <td align="center" style="padding:18px 8px 0;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;font-size:12px;line-height:18px;color:#8a938f;">
              {{ L "Email:Footer" }}
            </td>
          </tr>
        </table>
      </td>
    </tr>
  </table>
</body>
</html>
