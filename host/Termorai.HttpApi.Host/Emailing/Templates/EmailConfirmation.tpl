<h1 style="margin:0 0 16px;font-size:26px;line-height:32px;font-weight:700;color:#17211f;">{{ L "Email:EmailConfirmation:Title" }}</h1>
<p style="margin:0 0 28px;font-size:16px;line-height:24px;color:#3d4845;">{{ L "Email:EmailConfirmation:Body" }}</p>
<table role="presentation" cellpadding="0" cellspacing="0" border="0" style="margin:0 0 28px;">
  <tr>
    <td align="center" bgcolor="#1d4f47" style="border-radius:10px;">
      <a href="{{ model.link | html.escape }}" target="_blank" style="display:inline-block;padding:14px 30px;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;font-size:16px;font-weight:600;color:#ffffff;text-decoration:none;border-radius:10px;">{{ L "Email:EmailConfirmation:Button" }}</a>
    </td>
  </tr>
</table>
<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin:0 0 24px;">
  <tr>
    <td style="background-color:#edf3f1;border-left:4px solid #1d4f47;border-radius:6px;padding:12px 16px;font-size:14px;line-height:21px;color:#3d4845;">
      {{ L "Email:EmailConfirmation:Validity" model.valid_hours }}
    </td>
  </tr>
</table>
<p style="margin:0;font-size:14px;line-height:21px;color:#6f7a76;">{{ L "Email:EmailConfirmation:NotYou" }}</p>
