using Microsoft.AspNetCore.Components;
using UI.APK;

namespace UI.Components.Pages;

public class MPCode : ComponentBase
{
    protected string PageTitle = "صفحه اصلی";

    protected int ActiveTabIndex { get; set; }

    protected record MpTab(string Key, string Text, string GroupKey);

    protected List<MpTab> AllTabs { get; } = new()
    {
        new("Clinic", "مدیریت کلینیک", "MP.Clinic"),
        new("MedicalDocuments", "پذیرش و مدارک پزشکی", "MP.MedicalDocuments"),
        new("Paraclinic", "پاراکلینیک", "MP.Paraclinic"),
        new("Financial", "امورمالی", "MP.Financial"),
        new("Inpatient", "بستری", "MP.Inpatient"),
        new("HERP", "HERP", "MP.HERP"),
        new("Management", "مدیریت ERP", "MP.Management"),
        new("Accounting", "سامانه جامع مالی", "MP.Accounting"),
        new("DashboardTools", "داشبورد هوشمند و ابزارها", "MP.DashboardTools")
    };

    protected List<MpTab> VisibleTabs => AllTabs.Where(t => CanMpGroupVisible(t.GroupKey)).ToList();

    protected string ActiveTabKey
    {
        get
        {
            var tabs = VisibleTabs;
            if (tabs.Count == 0) return string.Empty;
            if (ActiveTabIndex < 0 || ActiveTabIndex >= tabs.Count) ActiveTabIndex = 0;
            return tabs[ActiveTabIndex].Key;
        }
    }

    protected bool CanMpGroupVisible(string groupKey)
    {
        if (_AppDataState.Oper.OperPersID == 1) return true;
        if (!_AppDataState.HasPermission(groupKey)) return false;

        var group = PermissionCatalog.GetAll().FirstOrDefault(x => x.ActionNameEn == groupKey);
        if (group == null) return false;

        var children = PermissionCatalog.GetAll()
            .Where(x => x.ParentID == group.ActionID && x.ResourceType == "MenuItem")
            .ToList();

        return children.Count == 0 || children.Any(x => _AppDataState.HasPermission(x.ActionNameEn));
    }

    public void GotoMod(string modName, int modID, int depID = 0)
    {
        _AppDataState.DS.ModID = modID;
        _AppDataState.DS.DepID = depID;
        _AppDataState.NotifyStateChanged();

        if (!string.IsNullOrWhiteSpace(modName) && !string.Equals(modName, "MP", StringComparison.OrdinalIgnoreCase))
            NavigationManager.NavigateTo(modName);
    }

    protected bool CanMpAccess(string groupKey, string itemKey)
    {
        if (_AppDataState.Oper.OperPersID == 1) return true;
        if (!string.IsNullOrWhiteSpace(groupKey) && !_AppDataState.HasPermission(groupKey)) return false;
        if (!string.IsNullOrWhiteSpace(itemKey) && !_AppDataState.HasPermission(itemKey)) return false;
        return true;
    }

    protected void GotoMpItem(string groupKey, string itemKey, string route, int modID, int depID = 0)
    {
        if (!CanMpAccess(groupKey, itemKey)) return;
        GotoMod(route, modID, depID);
    }

    protected void GoEncCurByMod(int modID, int depID = 0) => GotoMod("EncCur", modID, depID);

    protected void DoEncCur() => GotoMpItem("MP.Clinic", "MP.Clinic.EncCur", "EncCur", 9, 1);

    // مسیر پذیرش بستری:
    // MP > تب پذیرش و مدارک پزشکی > پذیرش بستری
    // ابتدا وارد EncCur با فیلتر بیماران بستری می‌شود؛ از تولبار، پذیرش بستری جدید باز می‌شود.
    protected void DoClinicEnc() => GotoMpItem("MP.MedicalDocuments", "MP.MedicalDocuments.Enc", "EncCur", 1, 0);

    // مسیر پذیرش DayCare:
    // MP > تب پذیرش و مدارک پزشکی > پذیرش DayCare
    // مستقیم فرم پیش‌پذیرش DayCare را باز می‌کند؛ بیمار بعد از ذخیره وارد لیست انتظار DayCare می‌شود.
    protected void DoDayCareAdmission() => GotoMpItem("MP.MedicalDocuments", "MP.MedicalDocuments.DayCareAdmission", "EncDayCare", 7, 7);

    protected void DoDischarge() => GotoMpItem("MP.Financial", "MP.Financial.Discharge", "Discharge", 6, 6);
    protected void DoSur() => GotoMpItem("MP.Paraclinic", "MP.Paraclinic.OperationRoom", "OperationRoom", 3, 2);
    protected void DoLab() => GotoMpItem("MP.Paraclinic", "MP.Paraclinic.Lab", "EncCur", 10, 0);
    protected void DoPathology() => GotoMpItem("MP.Paraclinic", "MP.Paraclinic.Pathology", "EncCur", 11, 0);
    protected void DoPhysiotherapy() => GotoMpItem("MP.Paraclinic", "MP.Paraclinic.Physiotherapy", "EncCur", 12, 0);
    protected void DoImaging() => GotoMpItem("MP.Paraclinic", "MP.Paraclinic.PetScan", "EncCur", 13, 0);
    protected void DoDentistry() => GotoMpItem("MP.Paraclinic", "MP.Paraclinic.Dentistry", "EncCur", 14, 0);
    protected void DoDialysis() => GotoMpItem("MP.Paraclinic", "MP.Paraclinic.Dialysis", "EncCur", 15, 0);
    protected void DoDrugManagement() => GotoMpItem("MP.Paraclinic", "MP.Paraclinic.DrugManagement", "EncCur", 16, 0);
    protected void DoDiscountSocialWork() => GotoMpItem("MP.Financial", "MP.Financial.Discount", "Discount/Inpatient", 17, 0);
    protected void DoIncomeInsurance() => GotoMpItem("MP.Financial", "MP.Financial.IncomeInsurance", "EncCur", 18, 0);
    protected void DoEmergency() => GotoMpItem("MP.Inpatient", "MP.Inpatient.Emergency", "EncCur", 20, 0);
    // محیط کاری بخش مراقبت روزانه برای منشی/بخش: لیست انتظار و پذیرش روی تخت/صندلی
    protected void DoDayCare() => GotoMpItem("MP.Inpatient", "MP.Inpatient.DayCare", "DayCare", 7, 7);
    protected void DoInpatientWard() => GotoMpItem("MP.Inpatient", "MP.Inpatient.Ward", "InpatientWard", 8, 0);
    protected void DoNutrition() => GotoMpItem("MP.Inpatient", "MP.Inpatient.Nutrition", "EncCur", 21, 0);
    protected void DoMedicalRecords() => GotoMpItem("MP.Inpatient", "MP.Inpatient.MedicalRecords", "EncCur", 22, 0);
    protected void DoNursingOffice() => GotoMpItem("MP.Inpatient", "MP.Inpatient.NursingOffice", "EncCur", 23, 0);
    protected void DoBedSupervisor() => GotoMpItem("MP.Inpatient", "MP.Inpatient.BedSupervisor", "EncCur", 24, 0);
    protected void DoOperatingRoomServices() => GoEncCurByMod(27, 0);
    protected void DoOperatingRoomPharmacy() => GoEncCurByMod(28, 0);
    protected void DoPetScan() => GotoMpItem("MP.Paraclinic", "MP.Paraclinic.PetScan", "EncCur", 30, 0);
    protected void DoMRI() => GotoMpItem("MP.Paraclinic", "MP.Paraclinic.MRI", "EncCur", 31, 0);
    protected void DoCTScan() => GotoMpItem("MP.Paraclinic", "MP.Paraclinic.CTScan", "EncCur", 32, 0);
    protected void DoThalliumScan() => GotoMpItem("MP.Paraclinic", "MP.Paraclinic.Thallium", "EncCur", 33, 0);
    protected void DoSonography() => GotoMpItem("MP.Paraclinic", "MP.Paraclinic.Sonography", "EncCur", 34, 0);
    protected void DoRadiology() => GotoMpItem("MP.Paraclinic", "MP.Paraclinic.Radiology", "EncCur", 35, 0);
    protected void DoGammaScan() => GoEncCurByMod(36, 0);
    protected void DoBoneDensity() => GoEncCurByMod(37, 0);
    protected void DoHERPPersonnel() => GoEncCurByMod(100, 0);
    protected void DoPayroll() => GoEncCurByMod(101, 0);
    protected void DoKaraneh() => GoEncCurByMod(102, 0);
    protected void DoLoanFund() => GoEncCurByMod(104, 0);
    protected void DoTimex() => GoEncCurByMod(105, 0);
    protected void DoGuaranteeManagement() => GoEncCurByMod(106, 0);
    protected void DoInsuranceDisk() => GoEncCurByMod(97, 0);

    // موارد مدیریتی و گزارش‌ها صفحه اختصاصی خودشان را حفظ می‌کنند.
    protected void DoSch() => GotoMpItem("MP.Clinic", "MP.Clinic.Sch", "Sch", 29, 0);
    protected void DoDrDesk() => GotoMpItem("MP.Clinic", "MP.Clinic.DrDesk", "DrDesk1", 9, 1);
    protected void DoStorage() => GotoMpItem("MP.Financial", "MP.Financial.Storage", "InvHome", 4, 0);
    protected void DoCashHome() => GotoMpItem("MP.Financial", "MP.Financial.Cash", "CashHome", 2, 0);
    protected void DoReport() => GotoMpItem("MP.DashboardTools", "MP.DashboardTools.ReportRun", "ReportRun", 98, 0);
    protected void DoCalendar() => GotoMpItem("MP.DashboardTools", "MP.DashboardTools.Calendar", "Calendar", 107, 0);
    protected void DoDefMain() => GotoMpItem("MP.Management", "MP.Management.DefMain", "DefMain", 25, 0);
    protected void DoErpDefMain() => GotoMod("DefMain", 103, 0);
    protected void DoHisDefinitions() => GotoMod("DefMain", 25, 0);
    protected void DoErpDefinitions() => GotoMod("DefMain", 103, 0);
    protected void DoSACHome() => GotoMpItem("MP.Management", "MP.Management.UserPermission", "SACHome", 26, 0);
    protected void DoDash() => GotoMpItem("MP.DashboardTools", "MP.DashboardTools.DashHome", "DashHome", 99, 0);
    protected void DoDrDash() => GotoMpItem("MP.DashboardTools", "MP.DashboardTools.DrDash", "DrDash", 1001, 0);

    #region inject

    [Inject] protected NavigationManager NavigationManager { get; set; }
    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}
