using API.APP.HTML;
using BLL;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Shared.UC.Dr;

public partial class DrPrescHistory : ComponentBase
{
    protected ADR _bllADR = new();
    protected DrPrescriptionHistory _bllDrPrescriptionHistory = new();
    protected BLL.Models.DrPrescriptionHistory _DrPrescriptionHistory = new();
    protected List<BLL.Models.DrPrescriptionHistory> _drPrescriptionHistoryList = new();

    protected BLL.Models.ADR _Item = new();

    protected int _PrescType = 1, _RecNO;
    protected BLL.Models.ADR _UseDose = new();
    protected BLL.Models.ADR _UseTime = new();
    protected List<BLL.Models.ADR> AdrDDrPresctionUseTime = new();

    protected List<BLL.Models.ADR> AdrDrPrescList = new();
    protected List<BLL.Models.ADR> AdrDrPrescriptionItem = new();
    protected string AdrDrPrescriptionName = "سوابق نسخ دارو", _Caption = "تعداد";
    protected List<BLL.Models.ADR> AdrDrPrescriptionUseDose = new();

    private IReadOnlyList<object> SelectedGridRows { get; set; }
    private IGrid MyGrid { get; set; }
    private int ActiveTabIndexDrPresc { get; set; } = -1;
    [Parameter] public EventCallback<string> OnLoad { get; set; }

    protected bool ShowAdrPopup { get; set; }

    public Task OnSaveLoad()
    {
        return OnLoad.InvokeAsync();
    }

    protected override void OnInitialized()
    {
        Load();

        AdrDrPrescList = _bllADR.GetAdrList("DrPrescriptionType", "isDisable=0");
        AdrDrPrescriptionItem = _bllADR.GetAdrList("DrPrescriptionItem", "Val1=1");
        AdrDDrPresctionUseTime = _bllADR.GetAdrList("DrPresctionUseTime", null);
        AdrDrPrescriptionUseDose = _bllADR.GetAdrList("DrPrescriptionUseDose", null);
    }

    protected void Load()
    {
        _DrPrescriptionHistory.PrescType = _PrescType;
        _drPrescriptionHistoryList =
            _bllDrPrescriptionHistory.DrPrescriptionHistoryItemLoad(1, _AppDataState.EncCur.EncID, _PrescType);

        _DrPrescriptionHistory.Date2 = _AppDataState.EncCur.StartDate;
    }

    protected void FormNull()
    {
        _DrPrescriptionHistory = new BLL.Models.DrPrescriptionHistory();
        _drPrescriptionHistoryList = new List<BLL.Models.DrPrescriptionHistory>();
        _Item = new BLL.Models.ADR();
        _UseTime = new BLL.Models.ADR();
        _UseDose = new BLL.Models.ADR();
    }

    private void OnTabClick(TabClickEventArgs e)
    {
        var i = e.TabIndex;
        FormNull();

        switch (e.TabIndex)
        {
            case 0:
                AdrDrPrescriptionItem = _bllADR.GetAdrList("DrPrescriptionItem", "Val1=1");
                AdrDrPrescriptionName = "سوابق نسخ دارو";
                _PrescType = 1;
                _Caption = "تعداد";
                break;
            case 1:
                AdrDrPrescriptionItem = _bllADR.GetAdrList("DrPrescriptionItem", "Val1=2");
                AdrDrPrescriptionName = "سوابق نسخ آزمایشگاه";
                _PrescType = 2;
                _Caption = "Result";
                break;
            case 2:
                AdrDrPrescriptionItem = _bllADR.GetAdrList("DrPrescriptionItem", "Val1=3");
                AdrDrPrescriptionName = "سوابق نسخ تصویربرداری";
                _PrescType = 3;
                _Caption = "تعداد";
                break;
            case 3:
                AdrDrPrescriptionItem = _bllADR.GetAdrList("DrPrescriptionItem", "Val1=4");
                AdrDrPrescriptionName = "سوابق نسخ فیزیوتراپی";
                _PrescType = 4;
                _Caption = "تعداد";
                break;
        }

        Load();
    }

    protected void DoAdd()
    {
        if (!CheckValidation()) return;


        if (_DrPrescriptionHistory == null) return;


        _DrPrescriptionHistory.ItemID = _Item.ID;
        _DrPrescriptionHistory.ItemName = _Item.Name;

        _DrPrescriptionHistory.UseTime = _UseTime.ID;
        _DrPrescriptionHistory.UseTimeName = _UseTime.Name;

        _DrPrescriptionHistory.UseDose = _UseDose.ID;
        _DrPrescriptionHistory.UseDoseName = _UseDose.Name;


        _DrPrescriptionHistory.RecNO = _drPrescriptionHistoryList.Count + 1;

        _drPrescriptionHistoryList.Add(_DrPrescriptionHistory);


        // _DrPrescriptionHistory = new BLL.Models.DrPrescriptionHistory();
        _Item = new BLL.Models.ADR();
        _UseTime = new BLL.Models.ADR();
        _UseDose = new BLL.Models.ADR();

        DoSave();
    }

    protected void DoDel()
    {
        if (SelectedGridRows != null)
            foreach (BLL.Models.DrPrescriptionHistory dpl in SelectedGridRows)
                _drPrescriptionHistoryList.Where(w => w.RecNO == dpl.RecNO).ToList().ForEach(i => i.CRUD = 3);

        DoSave();
    }

    protected void DoSave()
    {
        var DrPrescriptionHistoryListSave = _drPrescriptionHistoryList
            .Where(DrPrescriptionHistory => DrPrescriptionHistory.CRUD != 1).ToList();

        if (_drPrescriptionHistoryList.Count == 0)
            return;

        foreach (var dpl in DrPrescriptionHistoryListSave)
            _bllDrPrescriptionHistory.DrPrescriptionHistoryCRUD(dpl, _AppDataState.EncCur.EncID);


        Load();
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
    private readonly string _ClassCaptionError = "badge badge-opacity-danger";
    protected HTML _appHtml = new();

    protected bool CheckValidation()
    {
        var isValid = true;

        CaptionDrPrescriptionDate2Css = "";
        CaptionDrPrescriptionItemCss = "";

        if (string.IsNullOrEmpty(_DrPrescriptionHistory.Date2))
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

        return isValid;
    }

    #endregion
}