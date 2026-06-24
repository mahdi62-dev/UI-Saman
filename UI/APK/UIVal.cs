using UI.Components.Shared.UC.Def;

namespace UI.APK;

public class UIVal
{
    public readonly Dictionary<string, Type> Components = new()
    {
        ["ADRList"] = typeof(ADR),
        ["PersonNew"] = typeof(PersonNew),
        ["Service"] = typeof(Service),
        ["FormSetting"] = typeof(FormSetting)

    };
}