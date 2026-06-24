using BLL;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Shared.UC.Toolbar;

public partial class StorageToolbar : ComponentBase
{
    private readonly InvStorage _bllStorage = new();

    protected bool _enabledItem;
    private List<BLL.Models.InvStorage> StorageList = new();

    //protected UI.Pages.Storage.InvHome? _invHomeSelect;


    protected override void OnInitialized()
    {
        StorageList = _bllStorage.GetStorageList(null);
        _AppDataState.InvStorage = new BLL.Models.InvStorage();
    }

    public void SelectStorage(int sID, string sName, bool enabledItem)
    {
        if (sID == 0) enabledItem = false;

        _AppDataState.InvStorage.Name = sName;
        _AppDataState.InvStorage.StorageID = sID;
        _AppDataState.InvStorage.StoragePeriodID = _bllStorage.StoragePeriodIDLoad(_AppDataState.InvStorage.StorageID);
        _enabledItem = enabledItem;

        NavigationManager.NavigateTo("./InvHome/" + sID);
    }

    protected void DoInvInput()
    {
        NavigationManager.NavigateTo("./InvInput");
    }

    protected void DoInvOutput()
    {
        NavigationManager.NavigateTo("./Empty");
    }

    protected void DoInvStock()
    {
        NavigationManager.NavigateTo("./Empty");
    }

    protected void DoInvFromServiceReg()
    {
        NavigationManager.NavigateTo("./Empty");
    }

    #region inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}