using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Shared.UC.Toolbar;

public partial class EncToolbar : ComponentBase
{
    protected void DoEncCur()
    {
        NavigationManager.NavigateTo("./EncCur");
    }

    protected void DoEncNew()
    {
        _AppDataState.EncState.Sch = null;
        NavigationManager.NavigateTo("./Enc/data");
    }

    protected void DoEncSearch()
    {
        NavigationManager.NavigateTo("./EncSearch");
    }

    protected void DoSch()
    {
        _AppDataState.EncState.Sch = null;

        NavigationManager.NavigateTo("./Sch");
    }

    protected void DoPage()
    {
        if (_AppDataState.EncCur.EncID == 0) return;

        NavigationManager.NavigateTo("./Page");
    }

    protected void DoDrug()
    {
        if (_AppDataState.EncCur.EncID == 0) return;

        NavigationManager.NavigateTo("./Drug");
    }

    protected void DoDrDesk()
    {
        NavigationManager.NavigateTo("./DrDesk1");
    }

    protected void DoWebPanel()
    {
        NavigationManager.NavigateTo("./WebPanel");
    }

    protected void DoAttach()
    {
        NavigationManager.NavigateTo("./Attach");
    }

    #region inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}