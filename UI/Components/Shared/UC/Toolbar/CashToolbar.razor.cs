using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Shared.UC.Toolbar;

public partial class CashToolbar : ComponentBase
{
    protected bool Can(string permissionKey) => _AppDataState.HasPermission(permissionKey);

    protected override void OnInitialized()
    {
    }

    protected void DoCashHome()
    {
        NavigationManager.NavigateTo("./CashHome");
    }

    protected void DoCashPage()
    {
        NavigationManager.NavigateTo("./CashPage");
    }

    protected void DoCashEnc()
    {
        _AppDataState.DS.ModID = 2;
        _AppDataState.DS.DepID = 0;
        _AppDataState.NotifyStateChanged();
        NavigationManager.NavigateTo("./CashEnc");
    }

    protected void DoDiscountInpatient()
    {
        // برای اینکه Header در صفحه تخفیف بستری/DayCare Toolbar صندوق را نشان دهد، Route هم در Header کنترل شده است.
        _AppDataState.DS.ModID = 17;
        _AppDataState.DS.DepID = 0;
        _AppDataState.NotifyStateChanged();
        NavigationManager.NavigateTo("./Discount/Inpatient");
    }

    protected void DoDischarge()
    {
        _AppDataState.DS.ModID = 6;
        _AppDataState.DS.DepID = 6;
        _AppDataState.NotifyStateChanged();
        NavigationManager.NavigateTo("./Discharge");
    }

    protected void DoCashOther()
    {
        NavigationManager.NavigateTo("./CashOther");
    }

    protected void DoCashReceiptSearch()
    {
        NavigationManager.NavigateTo("./CashReceiptSearch");
    }

    protected void DoCashReport()
    {
        NavigationManager.NavigateTo("./CashReport");
    }

    protected void DoCashSearch()
    {
        NavigationManager.NavigateTo("./CashSearch");
    }

    #region inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}