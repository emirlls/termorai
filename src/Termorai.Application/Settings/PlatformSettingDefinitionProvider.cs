using Volo.Abp.Settings;

namespace Termorai.Settings;

public class PlatformSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        context.Add(new SettingDefinition(PlatformSettingNames.SelfServiceWorkspaces, defaultValue: "true"));
    }
}
