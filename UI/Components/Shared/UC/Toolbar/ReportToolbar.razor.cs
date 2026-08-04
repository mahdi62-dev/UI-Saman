using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Shared.UC.Toolbar;

public partial class ReportToolbar : ComponentBase
{
    protected void DoReportRun()
    {
        NavigationManager.NavigateTo("ReportRun");
    }

    protected void DoReportDef()
    {
        NavigationManager.NavigateTo("ReportDef");
    }

    protected void DoReportSqlEditor()
    {
        NavigationManager.NavigateTo("ReportSqlEditor");
    }

    #region inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}