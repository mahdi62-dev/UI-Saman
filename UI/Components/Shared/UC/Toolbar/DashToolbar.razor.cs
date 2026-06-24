using BLL;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Shared.UC.Toolbar;

public partial class DashToolbar : ComponentBase
{
    private readonly ADR _bllDash = new();
    private readonly BLL.Models.ADR AdrDash = new();
    protected string _DashName = "";
    private List<BLL.Models.ADR> AdrDashList = new();

    protected override void OnInitialized()
    {
        AdrDash.CRUD = 1;
        AdrDash.FuncType = 0;
        AdrDash.ADID = 103;
        AdrDash.Val1 = 0;

        AdrDashList = _bllDash.ADRCRUD(AdrDash);
    }

    public void SelectDash(int dashID)
    {
        switch (dashID)
        {
            case 1:
                NavigationManager.NavigateTo("./Clinic");
                break;
            case 2:
                NavigationManager.NavigateTo("./Empty");
                break;
            default:
                NavigationManager.NavigateTo("./DashHome");
                _DashName = "";
                break;
        }

        _DashName = AdrDashList.Where(r => r.ID == dashID).FirstOrDefault().Name;
    }

    public void DoDashHome()
    {
        NavigationManager.NavigateTo("./DashHome");
        _DashName = "";
    }

    #region inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}