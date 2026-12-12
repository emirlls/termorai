<h1 style="margin:0 0 16px;font-size:26px;line-height:32px;font-weight:700;color:#17211f;">{{ L "Email:WorkspaceInvitation:Title" }}</h1>
<p style="margin:0 0 28px;font-size:16px;line-height:24px;color:#3d4845;">{{ L "Email:WorkspaceInvitation:Body" model.workspace model.role }}</p>
<table role="presentation" cellpadding="0" cellspacing="0" border="0" style="margin:0 0 28px;">
  <tr>
    <td align="center" bgcolor="#1d4f47" style="border-radius:10px;">
      <a href="{{ model.link | html.escape }}" target="_blank" style="display:inline-block;padding:14px 30px;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;font-size:16px;font-weight:600;color:#ffffff;text-decoration:none;border-radius:10px;">{{ L "Email:WorkspaceInvitation:Button" }}</a>
    </td>
  </tr>
</table>
<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin:0 0 24px;">
  <tr>
    <td style="background-color:#edf3f1;border-left:4px solid #1d4f47;border-radius:6px;padding:12px 16px;font-size:14px;line-height:21px;color:#3d4845;">
      {{ L "Email:WorkspaceInvitation:Validity" model.expires_at }}
    </td>
  </tr>
</table>
<p style="margin:0 0 16px;font-size:14px;line-height:21px;color:#3d4845;">{{ L "Email:WorkspaceInvitation:HowTo" }}</p>
<p style="margin:0 0 8px;font-size:14px;line-height:21px;color:#6f7a76;">{{ L "Email:WorkspaceInvitation:Code" }}</p>
<p style="margin:0 0 24px;padding:10px 12px;background-color:#f4f3ee;border:1px solid #e0ded4;border-radius:6px;font-family:Consolas,'Courier New',monospace;font-size:13px;line-height:20px;color:#17211f;word-break:break-all;">{{ model.token | html.escape }}</p>
<p style="margin:0;font-size:14px;line-height:21px;color:#6f7a76;">{{ L "Email:WorkspaceInvitation:NotYou" }}</p>
