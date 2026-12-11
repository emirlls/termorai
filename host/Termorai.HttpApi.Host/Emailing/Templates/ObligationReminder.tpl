<h1 style="margin:0 0 16px;font-size:26px;line-height:32px;font-weight:700;color:#12203a;">{{ if model.overdue }}{{ L "Email:ObligationReminder:OverdueTitle" }}{{ else }}{{ L "Email:ObligationReminder:DueTitle" }}{{ end }}</h1>
<p style="margin:0 0 12px;font-size:16px;line-height:24px;color:#38445e;">{{ L "Email:ObligationReminder:Body" model.obligation model.document }}</p>
<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin:0 0 28px;">
  <tr>
    <td style="background-color:{{ if model.overdue }}#fdeeee{{ else }}#eef1fd{{ end }};border-left:4px solid {{ if model.overdue }}#c62828{{ else }}#2743d6{{ end }};border-radius:6px;padding:12px 16px;font-size:15px;line-height:22px;font-weight:600;color:#12203a;">
      {{ L "Email:ObligationReminder:DueDate" model.due_date }}
    </td>
  </tr>
</table>
<table role="presentation" cellpadding="0" cellspacing="0" border="0" style="margin:0 0 28px;">
  <tr>
    <td align="center" bgcolor="#2743d6" style="border-radius:10px;">
      <a href="{{ model.link | html.escape }}" target="_blank" style="display:inline-block;padding:14px 30px;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;font-size:16px;font-weight:600;color:#ffffff;text-decoration:none;border-radius:10px;">{{ L "Email:ObligationReminder:Button" }}</a>
    </td>
  </tr>
</table>
<p style="margin:0;font-size:14px;line-height:21px;color:#6b7690;">{{ L "Email:ObligationReminder:Why" }}</p>
