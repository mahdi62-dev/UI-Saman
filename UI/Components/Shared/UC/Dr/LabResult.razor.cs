using API.APP.HTML;
using BLL;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Shared.UC.Dr;

public partial class LabResult : ComponentBase
{
    protected ADR _bllADR = new();
    protected DrPrescriptionHistory _bllDrPrescriptionHistory = new();
    protected List<BLL.Models.DrPrescriptionHistory> _drPrescriptionHistoryList = new();
    protected List<BLL.Models.ADR> _labItemList = new();
    protected string LoadingPanelText;
    private Toast MyToast = new();
    protected bool PanelVisible;
    protected BLL.Models.DrPrescriptionHistory presItem = new();
    protected string val;
    protected bool ShowAdrPopup { get; set; }

    protected override void OnInitialized()
    {
        Load();
    }

    protected void Load()
    {
        _labItemList = _bllADR.GetAdrList("DrPrescriptionItem", "ID > 0 AND Val1=2 AND isDisable = 0", "SortID");
        presItem.Date2 = _AppDataState.EncCur.StartDate;

        LoadTable();
    }

    protected void LoadTable()
    {
        _drPrescriptionHistoryList =
            _bllDrPrescriptionHistory.DrPrescriptionHistoryItemLoad(1, _AppDataState.EncCur.EncID, 2);
        if (_drPrescriptionHistoryList.Count != 0) presItem.Date2 = _drPrescriptionHistoryList.FirstOrDefault().Date2;

        foreach (var item in _drPrescriptionHistoryList)
            _labItemList.Find(r => r.ID == item.ItemID).ValStr1 = item.Note;
    }

    private async Task AsyncSave()
    {
        LoadingPanelText = "در حال ذخیره ...";
        PanelVisible = true;

        await Task.Run(() => DoSave());

        PanelVisible = false;
    }

    protected void DoSave()
    {
        if (!CheckValidation()) return;

        presItem.CRUD = 30;
        presItem.PrescType = 2;
        _bllDrPrescriptionHistory.DrPrescriptionHistoryCRUD(presItem, _AppDataState.EncCur.EncID);

        foreach (var item in _labItemList.Where(r => r.ValStr1 != null))
        {
            presItem.CRUD = 0;
            presItem.PrescType = 2;
            presItem.ItemID = item.ID;
            presItem.Note = item.ValStr1;

            _bllDrPrescriptionHistory.DrPrescriptionHistoryCRUD(presItem, _AppDataState.EncCur.EncID);
        }

        MyToast.ToastShow("ذخیره گردید", null);

        Load();
    }

    private void PopupAdrClosed()
    {
        ShowAdrPopup = false;
    }

    private async Task OnEditModelSaving(GridEditModelSavingEventArgs e)
    {
        if (!e.IsNew)
        {
            var item = (BLL.Models.ADR)e.EditModel;
            e.CopyChangesToDataItem();
        }
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion

    #region Validation

    protected string CaptionDrPrescriptionDate2Css, CaptionDrPrescriptionItemCss;
    private readonly string _ClassCaptionError = "badge badge-opacity-danger";
    protected HTML _appHtml = new();

    protected bool CheckValidation()
    {
        var isValid = true;

        CaptionDrPrescriptionDate2Css = "";
        CaptionDrPrescriptionItemCss = "";

        if (string.IsNullOrEmpty(presItem.Date2))
        {
            CaptionDrPrescriptionDate2Css =
                _appHtml.ClassChange(CaptionDrPrescriptionDate2Css, _ClassCaptionError, true);
            isValid = false;
        }


        //if (_Item.ID == 0)
        //{
        //    CaptionDrPrescriptionItemCss =
        //        _appHtml.ClassChange(CaptionDrPrescriptionItemCss, _ClassCaptionError, true);
        //    isValid = false;
        //}

        return isValid;
    }

    #endregion
}