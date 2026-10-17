using UI.Components.Shared.UC.Def;

namespace UI.APK;

public class UIVal
{
    public readonly Dictionary<string, Type> Components = new()
    {
        ["ADRList"] = typeof(ADR),
        ["PersonNew"] = typeof(PersonNew),
        ["Service"] = typeof(Service),
        ["FormSetting"] = typeof(FormSetting),
        ["UserPermission"] = typeof(UserPermission),
        ["ReportPermission"] = typeof(ReportPermission),
        ["LabReferenceSetting"] = typeof(LabReferenceSetting),
        ["ERPSettings"] = typeof(ERPSettings),
        ["EncToolbarAccessSetting"] = typeof(EncToolbarAccessSetting),
        ["InpatientBedSetting"] = typeof(InpatientBedSetting),
        ["ServicePackageSetting"] = typeof(ServicePackageSetting),
        ["ServiceAccessDepMatrix"] = typeof(ServiceAccessDepMatrix),
        ["EPrescriptionMappingSetting"] = typeof(EPrescriptionMappingSetting),
        ["CashReceiptTemplateSetting"] = typeof(CashReceiptTemplateSetting),

        // Alias های صفحه تنظیمات ERP برای جلوگیری از خطای DefMain
        ["ErpCenterSetting"] = typeof(ERPSettings),
        ["ErpSetting"] = typeof(ERPSettings),
        ["ErpSettingConfig"] = typeof(ERPSettings),
        ["ErpSettingApp"] = typeof(ERPSettings),
        ["ErpConfig"] = typeof(ERPSettings),
        ["Center"] = typeof(ERPSettings),
        ["Setting"] = typeof(ERPSettings),
        ["SettingConfig"] = typeof(ERPSettings),
        ["SettingApp"] = typeof(ERPSettings),
        ["Config"] = typeof(ERPSettings)
    };
}
