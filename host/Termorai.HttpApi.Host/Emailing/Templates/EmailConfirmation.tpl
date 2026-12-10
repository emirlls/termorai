<h1 style="margin:0 0 16px;font-size:26px;line-height:32px;font-weight:700;color:#12203a;">{{ L "Email:EmailConfirmation:Title" }}</h1>
<p style="margin:0 0 28px;font-size:16px;line-height:24px;color:#38445e;">{{ L "Email:EmailConfirmation:Body" }}</p>
<table role="presentation" cellpadding="0" cellspacing="0" border="0" style="margin:0 0 28px;">
  <tr>
    <td align="center" bgcolor="#2743d6" style="border-radius:10px;">
      <a href="{{ model.link | html.escape }}" target="_blank" style="display:inline-block;padding:14px 30px;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;font-size:16px;font-weight:600;color:#ffffff;text-decoration:none;border-radius:10px;">{{ L "Email:EmailConfirmation:Button" }}</a>
    </td>
  </tr>
</table>
<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin:0 0 24px;">
  <tr>
    <td style="background-color:#eef1fd;border-left:4px solid #2743d6;border-radius:6px;padding:12px 16px;font-size:14px;line-height:21px;color:#38445e;">
      {{ L "Email:EmailConfirmation:Validity" model.valid_hours }}
    </td>
  </tr>
</table>
<p style="margin:0;font-size:14px;line-height:21px;color:#6b7690;">{{ L "Email:EmailConfirmation:NotYou" }}</p>
