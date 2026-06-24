using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Shared.UC.Toolbar;

public partial class SACReportToolbar : ComponentBase
{
    protected override void OnInitialized()
    {
    }

    protected void DoSACHome()
    {
        NavigationManager.NavigateTo("./SACHome");
    }

    protected void DoSACHIS()
    {
        NavigationManager.NavigateTo("./SACHIS");
    }

    protected void DoSACERP()
    {
        NavigationManager.NavigateTo("./SACERP");
    }

    protected void DoSACReport()
    {
        NavigationManager.NavigateTo("./SACReport");
    }

    #region inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}