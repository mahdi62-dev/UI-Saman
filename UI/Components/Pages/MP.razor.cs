using Microsoft.AspNetCore.Components;
using UI.APK;

namespace UI.Components.Pages;

public class MPCode : ComponentBase
{
    protected string PageTitle = "صفحه اصلی";

    protected int ActiveTabIndex { get; set; }

    public void GotoMod(string modName, int modID, int depID = 0)
    {
        // MP فقط Context واحد را ست می‌کند؛ ورود عملیاتی واحدها از EncCur انجام می‌شود.
        _AppDataState.DS.ModID = modID;
        _AppDataState.DS.DepID = depID;
        _AppDataState.NotifyStateChanged();

        if (!string.IsNullOrWhiteSpace(modName))
            NavigationManager.NavigateTo(modName);
    }

    protected void GoEncCurByMod(int modID, int depID = 0) => GotoMod("EncCur", modID, depID);

    protected void DoEncCur() => GoEncCurByMod(9, 1);

    // مسیر پذیرش بستری:
    // MP > تب پذیرش و مدارک پزشکی > پذیرش بستری
    // ابتدا وارد EncCur با فیلتر بیماران بستری می‌شود؛ از تولبار، پذیرش بستری جدید باز می‌شود.
    protected void DoClinicEnc() => GoEncCurByMod(1, 0);

    protected void DoDischarge() => GoEncCurByMod(6, 0);
    protected void DoSur() => GoEncCurByMod(3, 0);
    protected void DoLab() => GoEncCurByMod(10, 0);
    protected void DoPathology() => GoEncCurByMod(11, 0);
    protected void DoPhysiotherapy() => GoEncCurByMod(12, 0);
    protected void DoImaging() => GoEncCurByMod(13, 0);
    protected void DoDentistry() => GoEncCurByMod(14, 0);
    protected void DoDialysis() => GoEncCurByMod(15, 0);
    protected void DoDrugManagement() => GoEncCurByMod(16, 0);
    protected void DoDiscountSocialWork() => GoEncCurByMod(17, 0);
    protected void DoIncomeInsurance() => GoEncCurByMod(18, 0);
    protected void DoEmergency() => GoEncCurByMod(20, 0);
    protected void DoDayCare() => GoEncCurByMod(7, 0);
    protected void DoInpatientWard() => GotoMod("InpatientWard", 8, 0);
    protected void DoNutrition() => GoEncCurByMod(21, 0);
    protected void DoMedicalRecords() => GoEncCurByMod(22, 0);
    protected void DoNursingOffice() => GoEncCurByMod(23, 0);
    protected void DoBedSupervisor() => GoEncCurByMod(24, 0);
    protected void DoOperatingRoomServices() => GoEncCurByMod(27, 0);
    protected void DoOperatingRoomPharmacy() => GoEncCurByMod(28, 0);
    protected void DoPetScan() => GoEncCurByMod(30, 0);
    protected void DoMRI() => GoEncCurByMod(31, 0);
    protected void DoCTScan() => GoEncCurByMod(32, 0);
    protected void DoThalliumScan() => GoEncCurByMod(33, 0);
    protected void DoSonography() => GoEncCurByMod(34, 0);
    protected void DoRadiology() => GoEncCurByMod(35, 0);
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
    protected void DoSch() => GotoMod("Sch", 29, 0);
    protected void DoDrDesk() => GotoMod("DrDesk1", 9, 1);
    protected void DoStorage() => GotoMod("InvHome", 4, 0);
    protected void DoCashHome() => GotoMod("CashHome", 2, 0);
    protected void DoReport() => GotoMod("ReportRun", 98, 0);
    protected void DoCalendar() => GotoMod("Calendar", 107, 0);
    protected void DoDefMain() => GotoMod("DefMain", 25, 0);
    protected void DoErpDefMain() => GotoMod("DefMain", 103, 0);
    protected void DoHisDefinitions() => GotoMod("DefMain", 25, 0);
    protected void DoErpDefinitions() => GotoMod("DefMain", 103, 0);
    protected void DoSACHome() => GotoMod("SACHome", 26, 0);
    protected void DoDash() => GotoMod("DashHome", 99, 0);
    protected void DoDrDash() => GotoMod("DrDash", 1001, 0);

    #region inject

    [Inject] protected NavigationManager NavigationManager { get; set; }
    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}
