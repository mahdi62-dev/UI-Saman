using Microsoft.AspNetCore.Components;
using UI.APK;

namespace UI.Components.Pages;

public class MPCode : ComponentBase
{
    protected string PageTitle = "صفحه اصلی";

    protected int ActiveTabIndex { get; set; }
    public void GotoMod(string modName, int ModID, int DepID)
    {
        _AppDataState.DS.ModID = ModID;
        _AppDataState.DS.DepID = DepID;

        NavigationManager.NavigateTo(modName);
    }

    protected void DoEncCur()
    {
        GotoMod("EncCur", 9, 1);
    }

    protected void DoClinicEnc()
    {
        GotoMod("Enc", 9, 1);
    }

    protected void DoSch()
    {
        GotoMod("Sch", 9, 1);
    }

    protected void DoDrDesk()
    {
        GotoMod("DrDesk1", 9, 1);
    }

    protected void DoStorage()
    {
        GotoMod("InvHome", 4, 4);
    }

    protected void DoCashHome()
    {
        GotoMod("CashHome", 2, 3);
    }

    protected void DoReport()
    {
        GotoMod("ReportRun", 98, 1);
    }

    protected void DoCalendar()
    {
        GotoMod("Calendar", 107, 1);
    }

    protected void DoDefMain()
    {
        GotoMod("DefMain", 25, 1);
    }

    protected void DoSACHome()
    {
        GotoMod("SACHome", 26, 1);
    }

    protected void DoDash()
    {
        GotoMod("DashHome", 99, 1);
    }

    protected void DoDrDash()
    {
        GotoMod("DrDash", 1001, 1);
    }

    #region inject

    [Inject] protected NavigationManager NavigationManager { get; set; }
    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}