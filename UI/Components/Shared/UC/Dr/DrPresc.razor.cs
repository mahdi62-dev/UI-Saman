using API.APP.HTML;
using BLL;
using BLL.Models;
using DAL;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;
using ADR = BLL.ADR;
using DrPrescription = BLL.DrPrescription;

namespace UI.Components.Shared.UC.Dr;

public partial class DrPresc : ComponentBase
{
    protected ADR _bllADR = new();


    protected DrPrescription _bllDrPrescription = new();
    protected BLL.EPrescription _bllEPrescription = new();
    protected Report _bllReport = new();

    protected List<DrPrescriptionItem> _drPresciptionItemList = new();
    protected List<DrPrescriptionItem> _drPresciptionItemListPre = new();
    protected BLL.Models.DrPrescription _DrPrescription = new();
    protected DrPrescriptionItem _DrPrescriptionItem = new();
    protected BLL.Models.DrPrescription _DrPrescriptionPre = new();

    protected BLL.Models.ADR _Item = new();
    private bool _PopupShowReport;
    protected bool _EPrescPopupVisible;
    protected bool _EPrescCanMockSubmit;
    protected string _EPrescRequestJson = string.Empty;
    protected string _EPrescResponseJson = string.Empty;
    protected List<string> _EPrescErrors = new();
    protected List<string> _EPrescWarnings = new();


    protected int _PrescType = 1, _RecNO, _RecNOMax;
    protected BLL.Models.ADR _UseDose = new();
    protected BLL.Models.ADR _UseTime = new();
    protected List<BLL.Models.ADR> AdrDDrPresctionUseTime = new();

    protected List<BLL.Models.ADR> AdrDrPrescList = new();
    protected List<BLL.Models.ADR> AdrDrPrescriptionItem = new();
    protected string AdrDrPrescriptionName = "دارو", _Caption = "تعداد";
    protected List<BLL.Models.ADR> AdrDrPrescriptionUseDose = new();
    protected string PrescriptionCompleteItemsCss = "badge bg-light text-dark";
    protected string PrescriptionFatItemsCss = "badge bg-light text-dark";
    protected string PrescriptionItemCss = "badge badge-info badge-outlined";
    protected string PrescriptionNoneItemsCss = "badge bg-light text-dark";
    protected string PrescriptionSecondItemsCss = "badge bg-light text-dark";
    private IReadOnlyList<object> SelectedGridRows { get; set; }
    private IReadOnlyList<object> SelectedGridRowsPre { get; set; }

    private IGrid MyGrid { get; set; }
    private IGrid MyGridPre { get; set; }

    [Parameter] public string ReportName { get; set; }


    private int ActiveTabIndexDrPresc { get; set; } = -1;
    protected string _PopupBodyMassage { get; set; }
    protected string _PopupHeaderText { get; set; }
    protected string _ButtonText1 { get; set; }
    protected bool _PopupDialogVisible { get; set; }
    protected bool _IsWarningMessage { get; set; }
    protected bool _PopupReportDialogVisible { get; set; }
    protected string _PopupReportHeaderText { get; set; }

    [Parameter] public EventCallback<string> OnLoad { get; set; }

    protected string _RepID { get; set; } = "";
    protected string _var1 { get; set; }
    protected string _Connstr { get; set; }

    protected bool ShowAdrPopup { get; set; }

    public Task OnSaveLoad()
    {
        return OnLoad.InvokeAsync();
    }

    protected override void OnInitialized()
    {
        Load();

        AdrDrPrescList = _bllADR.GetAdrList("DrPrescriptionType", "isDisable=0");
        AdrDrPrescriptionItem = _bllADR.GetAdrList("DrPrescriptionItem", "Val1=" + _PrescType, "Name");
        AdrDDrPresctionUseTime = _bllADR.GetAdrList("DrPresctionUseTime", null);
        AdrDrPrescriptionUseDose = _bllADR.GetAdrList("DrPrescriptionUseDose", null);
    }

    protected void Load()
    {
        var CRUD = 1;
        var FuncType = 1;

        _DrPrescription.PrescType = _PrescType;
        _DrPrescription.UserPersID = _AppDataState.Oper.OperPersID;
        _DrPrescription =
            _bllDrPrescription.DrPrescriptionCRUD(CRUD, 0, _DrPrescription, _AppDataState.EncCur.EncID);

        if (_DrPrescription.RecNO > _RecNO) _RecNO = _DrPrescription.RecNO;

        _drPresciptionItemList = _bllDrPrescription.DrPrescriptionItemList(1, FuncType, _DrPrescription.DrPrescID);

        if (MyGrid != null)
        {
            MyGrid.ClearSelection();
            MyGrid.Reload();
        }

        _DrPrescription.Date2 = _AppDataState.EncCur.StartDate;
        LoadPre();
    }

    protected void LoadPre()
    {
        var CRUD = 5;
        var FuncType = 1;

        _DrPrescriptionPre.PrescType = _PrescType;
        _drPresciptionItemListPre =
            _bllDrPrescription.DrPrescriptionItemListPre(CRUD, FuncType, _AppDataState.EncCur.EncID, _PrescType);

        if (_DrPrescriptionPre.RecNO > _RecNO) _RecNO = _DrPrescriptionPre.RecNO;

        if (MyGridPre != null)
        {
            MyGridPre.ClearSelection();
            MyGridPre.Reload();
        }
    }

    private void OnTabClick(TabClickEventArgs e)
    {
        var i = e.TabIndex;
        FormNull();

        switch (e.TabIndex)
        {
            case 0:
                AdrDrPrescriptionItem = _bllADR.GetAdrList("DrPrescriptionItem", "Val1=" + _PrescType);
                AdrDrPrescriptionName = "دارو";
                _PrescType = 1;
                _Caption = "تعداد";
                break;
            case 1:
                AdrDrPrescriptionItem = _bllADR.GetAdrList("DrPrescriptionItem", "Val1=" + _PrescType, "Name");
                AdrDrPrescriptionName = "آزمایشگاه";
                _PrescType = 2;
                _Caption = "Result";
                break;
            case 2:
                AdrDrPrescriptionItem = _bllADR.GetAdrList("DrPrescriptionItem", "Val1=" + _PrescType);
                AdrDrPrescriptionName = "تصویربرداری";
                _PrescType = 3;
                _Caption = "تعداد";
                break;

            case 3:
                AdrDrPrescriptionItem = _bllADR.GetAdrList("DrPrescriptionItem", "Val1=" + _PrescType);
                AdrDrPrescriptionName = "فیزیوتراپی";
                _PrescType = 4;
                _Caption = "تعداد";
                break;
        }

        _DrPrescription = new BLL.Models.DrPrescription();
        _RecNO = 0;
        OnInitialized();
    }

    protected void FormNull()
    {
        _DrPrescription = new BLL.Models.DrPrescription();
        _drPresciptionItemList = new List<DrPrescriptionItem>();
        _DrPrescriptionItem = new DrPrescriptionItem();


        _Item = new BLL.Models.ADR();
        _UseTime = new BLL.Models.ADR();
        _UseDose = new BLL.Models.ADR();
    }

    private void DoDrPrescNew()
    {
        FormNull();
        _RecNO = _RecNO + 1;
    }

    protected void DoAdd(int itemid, string itemname)
    {
        if (itemid == 0)
        {
            if (!CheckValidation(0)) return;

            if (_DrPrescriptionItem == null) return;

            _DrPrescriptionItem.ItemID = _Item.ID;
            _DrPrescriptionItem.ItemName = _Item.Name;

            _DrPrescriptionItem.UseTime = _UseTime.ID;
            _DrPrescriptionItem.UseTimeName = _UseTime.Name;

            _DrPrescriptionItem.UseDose = _UseDose.ID;
            _DrPrescriptionItem.UseDoseName = _UseDose.Name;

            _DrPrescriptionItem.RecNO = _drPresciptionItemList.Count + 1;

            _drPresciptionItemList.Add(_DrPrescriptionItem);
        }
        else
        {
            if (!CheckValidation(1)) return;

            if (_DrPrescriptionItem == null) return;

            _DrPrescriptionItem.ItemID = itemid;
            _DrPrescriptionItem.ItemName = itemname;
            _DrPrescriptionItem.RecNO = _drPresciptionItemList.Count + 1;

            _drPresciptionItemList.Add(_DrPrescriptionItem);
        }

        _DrPrescriptionItem = new DrPrescriptionItem();
        _Item = new BLL.Models.ADR();
        _UseTime = new BLL.Models.ADR();
        _UseDose = new BLL.Models.ADR();

        DoSave();
    }

    protected void DoDel(int all)
    {
        if (all == 0)
            if (SelectedGridRows != null)
                foreach (DrPrescriptionItem dpl in SelectedGridRows)
                    _drPresciptionItemList.Where(w => w.RecNO == dpl.RecNO).ToList().ForEach(i => i.CRUD = 3);

        if (all == 1)
            foreach (var dpl in _drPresciptionItemList)
                _drPresciptionItemList.Where(w => w.RecNO == dpl.RecNO).ToList().ForEach(i => i.CRUD = 3);

        DoSave();
    }

    protected void DoSave()
    {
        if (_drPresciptionItemList.Count == 0)
            return;

        var CRUD = 0;
        if (_DrPrescription.DrPrescID > 0)
            CRUD = 2;

        _DrPrescription.PrescType = _PrescType;
        _DrPrescription.UserPersID = _AppDataState.Oper.OperPersID;
        _DrPrescription =
            _bllDrPrescription.DrPrescriptionCRUD(CRUD, 0, _DrPrescription, _AppDataState.EncCur.EncID);

        DrPresciptionItemSave();
        _drPresciptionItemList = _bllDrPrescription.DrPrescriptionItemList(1, 0, _DrPrescription.DrPrescID);

        MyGrid.ClearSelection();
        MyGrid.Reload();

        Load();
    }


    protected void ShowEPrescriptionPopup()
    {
        var build = _bllEPrescription.BuildTaminPrescriptionDraft(
            _AppDataState.EncCur,
            _DrPrescription,
            _drPresciptionItemList,
            _PrescType,
            _AppDataState.Oper.OperPersID);

        _EPrescRequestJson = build.RequestJson;
        _EPrescResponseJson = string.Empty;
        _EPrescErrors = build.Errors;
        _EPrescWarnings = build.Warnings;
        _EPrescCanMockSubmit = build.IsValid;
        _EPrescPopupVisible = true;
    }

    protected void MockSubmitEPrescription()
    {
        if (string.IsNullOrWhiteSpace(_EPrescRequestJson))
            ShowEPrescriptionPopup();

        if (!_EPrescCanMockSubmit) return;

        _EPrescResponseJson = _bllEPrescription.MockSubmit(
            _AppDataState.EncCur.EncID,
            _DrPrescription.DrPrescID,
            _AppDataState.EncCur.PatientID,
            _PrescType,
            _EPrescRequestJson,
            _AppDataState.Oper.OperPersID);
    }

    protected void DoSms()
    {
        // ارسال پیامک
        _bllDrPrescription.DrPrescriptionCRUD(0, 1, _DrPrescription, _AppDataState.EncCur.EncID);

        _PopupBodyMassage = "پیامک راهنمای دارو ارسال گردید";
        _PopupHeaderText = "پیام";
        _ButtonText1 = "تائید";
        _IsWarningMessage = true;
        _PopupDialogVisible = true;
    }

    private void DrPresciptionItemSave()
    {
        var DrPrescriptionListSave =
            _drPresciptionItemList.Where(DrPrescriptionItem => DrPrescriptionItem.CRUD != 1).ToList();

        if (DrPrescriptionListSave.Count == 0)
            return;

        foreach (var dpl in DrPrescriptionListSave)
            _bllDrPrescription.DrPrescriptionItemCRUD(dpl.CRUD, dpl.DrPrescItemID, _DrPrescription.DrPrescID,
                dpl.ItemID, dpl.Num,
                dpl.UseTime, dpl.UseDose, dpl.Note);
    }

    private void OnActivePageIndexChanged(int activePageIndex)
    {
        _DrPrescription.RecNO = activePageIndex + 1;
        Load();
    }

    protected void DoInsertPre()
    {
        if (SelectedGridRowsPre != null)
        {
            foreach (DrPrescriptionItem dpl in SelectedGridRowsPre)
            {
                dpl.CRUD = 0;
                // dpl.DrPrescItemID = 0;
                dpl.DrPrescID = _DrPrescription.DrPrescID;

                _drPresciptionItemList.Add(dpl);
            }

            DoSave();
        }
        else
        {
            _PopupBodyMassage = "آیتم را انتخاب نمائید";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;
        }
    }

    protected void DoPrescPrint()
    {
        _PopupReportHeaderText = "ریپورت نسخه دارو";
        _RepID = "100020";
        _Connstr = CSet.cnStringHIS;
        _var1 = _DrPrescription.DrPrescID.ToString();
        _PopupReportDialogVisible = true;
    }

    protected void PopupShowReportClosed()
    {
        _PopupShowReport = false;
    }

    private async Task Grid_EditModelSaving(GridEditModelSavingEventArgs e)
    {
        if (!e.IsNew)
        {
            var item = (DrPrescriptionItem)e.EditModel;

            _bllDrPrescription.DrPrescriptionItemCRUD(2, item.DrPrescItemID, _DrPrescription.DrPrescID, item.ItemID,
                item.Num,
                item.UseTime, item.UseDose, item.Note);

            Load();
        }
    }

    private async Task Grid_DataItemDeleting(GridDataItemDeletingEventArgs e)
    {
        var item = (DrPrescriptionItem)e.DataItem;

        _bllDrPrescription.DrPrescriptionItemCRUD(3, item.DrPrescItemID, _DrPrescription.DrPrescID, item.ItemID,
            item.Num,
            item.UseTime, item.UseDose, item.Note);

        Load();
    }

    private void PopupClosed()
    {
        _PopupDialogVisible = false;
    }

    private void PopupReportClosed()
    {
        _PopupReportDialogVisible = false;
    }

    protected void DoSelect(int id)
    {
        DoDel(1);

        PrescriptionNoneItemsCss = PrescriptionCompleteItemsCss =
            PrescriptionSecondItemsCss = PrescriptionFatItemsCss = "badge bg-light text-dark";
        AdrDrPrescriptionItem = _bllADR.GetAdrList("DrPrescriptionItem", "Val1=" + _PrescType, "Name");

        if (id == 0) PrescriptionNoneItemsCss = "badge bg-dark";

        if (id == 1)
        {
            PrescriptionCompleteItemsCss = "badge bg-dark";

            AdrDrPrescriptionItem = AdrDrPrescriptionItem.Where(r => r.Val2 == id).ToList();
            foreach (var item in AdrDrPrescriptionItem) DoAdd(item.ID, item.Name);
        }

        if (id == 2)
        {
            PrescriptionSecondItemsCss = "badge bg-dark";

            AdrDrPrescriptionItem = AdrDrPrescriptionItem.Where(r => r.Val2 == id).ToList();
            foreach (var item in AdrDrPrescriptionItem) DoAdd(item.ID, item.Name);
        }

        if (id == 3)
        {
            PrescriptionFatItemsCss = "badge bg-dark";

            AdrDrPrescriptionItem = AdrDrPrescriptionItem.Where(r => r.Val2 == id).ToList();
            foreach (var item in AdrDrPrescriptionItem) DoAdd(item.ID, item.Name);
        }
    }

    private void PopupAdrClosed()
    {
        ShowAdrPopup = false;
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion

    #region Validation

    protected string CaptionDrPrescriptionDate2Css, CaptionDrPrescriptionItemCss;
    private readonly string _ClassCaptionError = "badge bg-danger";
    protected HTML _appHtml = new();

    protected bool CheckValidation(int Islbl)
    {
        var isValid = true;

        CaptionDrPrescriptionDate2Css = "";
        CaptionDrPrescriptionItemCss = "";
        if (Islbl == 0)
        {
            if (string.IsNullOrEmpty(_DrPrescription.Date2))
            {
                CaptionDrPrescriptionDate2Css =
                    _appHtml.ClassChange(CaptionDrPrescriptionDate2Css, _ClassCaptionError, true);
                isValid = false;
            }

            if (_Item.ID == 0)
            {
                CaptionDrPrescriptionItemCss =
                    _appHtml.ClassChange(CaptionDrPrescriptionItemCss, _ClassCaptionError, true);
                isValid = false;
            }
        }

        if (Islbl == 1)
            if (string.IsNullOrEmpty(_DrPrescription.Date2))
            {
                CaptionDrPrescriptionDate2Css =
                    _appHtml.ClassChange(CaptionDrPrescriptionDate2Css, _ClassCaptionError, true);
                isValid = false;
            }

        return isValid;
    }

    #endregion
}