namespace Termorai;

public static class AuthConstants
{
    /// <summary>OAuth scope and token audience of this API.</summary>
    public const string Scope = "Termorai";
    public const string Audience = "Termorai";

    public const string AppClientIdKey = "AuthServer:AppClientId";
    public const string SwaggerClientIdKey = "AuthServer:SwaggerClientId";
    public const string DefaultAppClientId = "Termorai_App";
    public const string DefaultSwaggerClientId = "Termorai_Swagger";
}
