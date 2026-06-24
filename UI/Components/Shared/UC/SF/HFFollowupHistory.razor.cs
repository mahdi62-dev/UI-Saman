using BLL;
using BLL.Models;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Shared.UC.SF;

public partial class HFFollowupHistory : ComponentBase
{
    protected HeartFailureFollowup _bllHeartFailureFollowup = new();
    protected List<HeartFailureFollowupHistoryItem> _HeartFailureFollowupHistoryItemList1 = new();
    [Parameter] public EventCallback<string> OnLoad { get; set; }
    [Parameter] public EventCallback OnClose { get; set; }
    private IGrid MyGrid { get; set; }

    protected override void OnInitialized()
    {
        Load();
    }

    protected void Load()
    {
        _HeartFailureFollowupHistoryItemList1 =
            _bllHeartFailureFollowup.DrPrescriptionItemListLoadByEncID(1, 2, _AppDataState.EncCur.EncID, null);
    }

    private async Task DoCancel()
    {
        await OnClose.InvokeAsync();
    }

    public Task OnSaveLoad()
    {
        return OnLoad.InvokeAsync();
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}