using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Pages.Web;

public partial class WebPanel : ComponentBase
{
    private bool _ShowPage;

    protected string PageTitle = "/ WebPanel";
    private bool IsNavigationOpen { get; set; } = true;

    protected override void OnInitialized()
    {
        Load();
    }

    protected void Load()
    {
    }

    private void OnlineConsultationShow(bool show)
    {
        _ShowPage = true;
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}