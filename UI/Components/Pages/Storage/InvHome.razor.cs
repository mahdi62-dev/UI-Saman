using BLL;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;
using UI.Components.Shared.UC.Toolbar;

namespace UI.Components.Pages.Storage;

public partial class InvHome : ComponentBase
{
    private readonly InvStorage _bllStorage = new();

    private readonly string strwhere = "StorageID > 0";

    protected bool _enabledItem = false;

    protected StorageToolbar? _storageToolbar;
    private List<BLL.Models.InvStorage> StorageList = new();

    [Parameter] public int Start { get; set; }

    protected override void OnInitialized()
    {
        StorageList = _bllStorage.GetStorageList(strwhere);
        if (Start != 0) StorageList = StorageList.Where(s => s.StorageID == Start).ToList();
    }


    private void SelectStorage(int sID, string sName)
    {
        //_AppDataState.InvStorage.Name = sName;
        //_AppDataState.InvStorage.StorageID = sID;

        //_enabledItem = true;

        //_AppDataState.InvStorage.StoragePeriodID = _bllStorage.StoragePeriodIDLoad(_AppDataState.InvStorage.StorageID);

        //NavigationManager.NavigateTo("InvInput");

        // _storageToolbar.SelectStorage(sID, sName,true);
    }

    #region inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}