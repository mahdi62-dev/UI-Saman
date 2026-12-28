using System.Data;
using System.Text.Json;
using API.APP.HTML;
using APP;
using BLL;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Pages.Cash;

public partial class CashPage : ComponentBase
{
    protected string PageTitle = "/ صندوق سرپائی";
    private IReadOnlyList<object> SelectedGridRows { get; set; }

    private IGrid MyGrid { get; set; }
    private IGrid GridCashWait { get; set; }


    #region Enc

    protected BLL.Enc _bllEnc = new();
    protected AppDataState _bllUser = new();

    private readonly BLL.Enc _bllEncList = new();
    private BLL.Models.Enc enc = new();

    protected int _SelectedValueEnc;

    [Parameter] public bool Enabled { get; set; } = true;

    [Parameter] public bool IsPage { get; set; }

    [Parameter] public bool IsDrDesk1 { get; set; }

    [Parameter] public bool IsEncCur { get; set; }

    [Parameter] public BLL.Models.Enc Enc { get; set; }

    [Parameter] public EventCallback<BLL.Models.Enc> EncChanged { get; set; }


    protected override void OnInitialized()
    {
        if (_AppDataState.EncCur.EncID == 0) EncNavigate(100); //EncLast
        LoadCashWaitLiast();

        AdrPayTypeList = _bllADR.GetAdrList("PayType", null);
        AdrBankList = _bllADR.GetAdrList("Bank", "IsDisable=0");
        AdrPayGroupList = _bllADR.GetAdrList("PayGroup", null);

        PageList(_AppDataState.PageCur.PageCode);
    }

    protected void EncID_keyup(KeyboardEventArgs e)
    {
        if (e.Key == "Enter")
            EncSearch(0);
    }

    public void EncSearch(int encID)
    {
        if (!Enabled) return;

        var pageCode = 0;

        if (encID > 0) pageCode = _AppDataState.PageCur.PageCode;

        if (encID == 0) encID = _AppDataState.EncCur.EncID;

        _AppDataState.EncCur = new BLL.Models.Enc();

        _AppDataState.EncCur.CRUD = 1;
        _AppDataState.EncCur.EncID = encID;
        _AppDataState.EncCur = _bllEncList.EncCRUD(_AppDataState.EncCur);


        if (_AppDataState.EncCur.EncID == 0) EncNavigate(100); //EncLast

        PageList(pageCode);
    }

    public void EncNavigate(int FuncType)
    {
        if (!Enabled) return;

        var encIdOld = _AppDataState.EncCur.EncID;

        _AppDataState.EncCur = new BLL.Models.Enc();

        _AppDataState.EncCur.EncID = encIdOld;

        _AppDataState.EncCur.CRUD = 1;
        //_AppDataState.EncCur.ModID = _AppDataState.DS.ModID;
        _AppDataState.EncCur.FuncType = FuncType;

        _AppDataState.EncCur = _bllEnc.EncCRUD(_AppDataState.EncCur);

        _AppDataState.PageCur = new BLL.Models.Page();
        PageList(_AppDataState.PageCur.PageCode);
    }

    #endregion

    #region Page

    private List<BLL.Models.Page> _pageList = new();
    private int _pageRecNo;

    public void PageList(int PageCode)
    {
        _AppDataState.PageCur = new BLL.Models.Page();

        _AppDataState.PageCur.EncID = _AppDataState.EncCur.EncID;

        _pageList = _bllPage.PageList(_AppDataState.PageCur);

        if (_pageList.Count > 0)
        {
            if (PageCode == 0)
            {
                _pageRecNo = _pageList.Count - 1;
                PageNavigate(100); // PageLast
            }

            else
            {
                if (_pageList.Where(Page => Page.PageCode == PageCode).FirstOrDefault() != null)
                {
                    _AppDataState.PageCur = _pageList.Where(Page => Page.PageCode == PageCode).FirstOrDefault();
                    _pageRecNo = _pageList.FindIndex(p => p.PageID == _AppDataState.PageCur.PageID);
                }
                else
                {
                    _pageRecNo = _pageList.Count - 1;
                    PageNavigate(100); // PageLast
                }
            }
        }
        else
        {
            _AppDataState.PageCur = new BLL.Models.Page();
        }
    }

    protected void PageCode_keyup(KeyboardEventArgs e)
    {
        if (e.Key == "Enter")
            PageSearch();
    }

    protected void PageSearch()
    {
        if (!Enabled) return;

        var pageCodeOld = _AppDataState.PageCur.PageCode; //For Search by PageCode
        if (pageCodeOld == 0) return;

        _AppDataState.PageCur = new BLL.Models.Page();

        _AppDataState.PageCur.PageCode = pageCodeOld;

        _AppDataState.PageCur.ModID = _AppDataState.DS.ModID;
        _AppDataState.PageCur.DepID = _AppDataState.DS.DepID;

        _pageList = _bllPage.PageList(_AppDataState.PageCur);

        if (_pageList.Count == 0 && pageCodeOld > 0)
        {
            _PopupBodyMassage = "برگه ای پیدا نشد";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "OK";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;

            return;
        }

        if (_pageList.Count > 0)
        {
            _pageRecNo = _pageList.Count - 1;
            PageNavigate(100); // PageLast

            EncSearch(_AppDataState.PageCur.EncID);
        }
    }

    private void PageNavigate(int FuncType)
    {
        if (!Enabled) return;


        if (FuncType == 100) //PageLast
        {
            _pageRecNo = _pageList.Count - 1;
            _AppDataState.PageCur = _pageList[_pageRecNo];
            CashPageDataLoad();
            return;
        }

        if (FuncType == 103) //PageFirst
        {
            _pageRecNo = 0;
            _AppDataState.PageCur = _pageList[_pageRecNo];
            CashPageDataLoad();
            return;
        }

        if (FuncType == 101 && _pageRecNo + 1 <= _pageList.Count - 1) //PageNext
        {
            _pageRecNo = _pageRecNo + 1;
            _AppDataState.PageCur = _pageList[_pageRecNo];
            CashPageDataLoad();
            return;
        }

        if (FuncType == 102 && _pageRecNo - 1 >= 0) //PagePre
        {
            _pageRecNo = _pageRecNo - 1;
            _AppDataState.PageCur = _pageList[_pageRecNo];
            CashPageDataLoad();
        }
    }

    #endregion

    #region Cash

    protected BLL.Page _bllPage = new();
    protected HTML _appHtml = new();
    protected Dep _bllDep = new();
    protected ADR _bllADR = new();

    protected BLL.Models.Page _page = new();
    protected string _doctorDiscountSuggestion = "";
    protected string _doctorSuggestionLoadWarning = "";

    private List<BLL.Models.ADR> AdrPayTypeList = new();
    private List<BLL.Models.ADR> AdrBankList = new();
    private List<BLL.Models.ADR> AdrPayGroupList = new();


    protected BLL.Models.Cash _Cash = new();
    protected List<BLL.Models.Cash> _CashList = new();
    protected List<BLL.Models.Discount> _DiscountList = new();

    protected BLL.Cash _bllCash = new();

    protected int _CashType = 1;
    protected bool _OtherDays;
    protected DataTable _dtCashWait, _dtCashSelectPage;
    protected long _totalAmountEnc;

    private void LoadCashWaitLiast()
    {
        _dtCashWait = new DataTable();
        _dtCashWait = _bllCash.CashWaitListLoad(1, _CashType, _OtherDays);
    }

    protected void CheckedOtherDays(bool value)
    {
        _OtherDays = value;
        LoadCashWaitLiast();
    }

    protected void DoRefresh()
    {
        LoadCashWaitLiast();
    }

    private void OnRowClickGridCashWait(GridRowClickEventArgs e)
    {
        _AppDataState.PageCur = new BLL.Models.Page();

        EncSearch(Convert.ToInt32(e.Grid.GetRowValue(e.VisibleIndex, "EncID")));
        _AppDataState.PageCur.PageID = Convert.ToInt32(e.Grid.GetRowValue(e.VisibleIndex, "PageID"));
        _AppDataState.PageCur.DepID = Convert.ToInt32(e.Grid.GetRowValue(e.VisibleIndex, "DepID"));
        _AppDataState.PageCur.PageCode = Convert.ToInt32(e.Grid.GetRowValue(e.VisibleIndex, "PageCode"));

        _totalAmountEnc = 0;
        _PopupBodyMassage = "";

        _dtCashSelectPage = _dtCashWait.Select("EncID = " + _AppDataState.EncCur.EncID).CopyToDataTable();

        if (_dtCashSelectPage.Rows.Count >= 2)
        {
            foreach (var v in _dtCashSelectPage.Rows)
                _totalAmountEnc += Convert.ToInt64(_dtCashSelectPage.Rows[0]["TotalAmount"]);

            _PopupBodyMassage = _AppDataState.EncCur.FirstName + " " + _AppDataState.EncCur.LastName + " " + "تعداد :" +
                                " " + _dtCashSelectPage.Rows.Count + " " +
                                "برگه به مبلغ :" + " " + _totalAmountEnc.ToString("N0") + " " + "ریال بدهکار می باشد." +
                                "\n  تمام وجه دریافت گردد؟";

            _PopupHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _ButtonText2 = "انصراف";
            _IsWarningMessage = false;
            _PopupDialogVisible = true;
        }
        else
        {
            _PopupDialogVisible = false;

            CashPageDataLoad();
        }
    }

    private void PopupClosed()
    {
        _PopupDialogVisible = false;

        if (!_PopupResult) CashPageDataLoad();
        //_EncCashDataList = _bllCash.GetCashDataPage(_AppDataState.EncCur.EncID, _AppDataState.PageCur.PageID);
        //grdEncCashData.DataSource = _EncCashDataList;
        //PageLoad(_PageID);
        //EncSearch(_EncID);
        //_CashID = 0;
        //CheckReadOnly();
    }

    private void LoadDoctorDiscountSuggestion()
    {
        _doctorDiscountSuggestion = "";
        _doctorSuggestionLoadWarning = "";
        if (_page?.EncID <= 0 || _page.PageID <= 0) return;
        try
        {
            var visit = new BLL.DrVisit().DrVisitCRUD(new BLL.Models.DrVisit { CRUD = 1, EncID = _page.EncID });
            if (string.IsNullOrWhiteSpace(visit?.F1)) return;
            var info = JsonSerializer.Deserialize<BLL.Models.VisitItem>(visit.F1);
            if (info == null) return;
            _doctorDiscountSuggestion = info.DiscountSuggestionCode ?? "";
        }
        catch (Exception ex)
        {
            // خطا را در UI نشان می‌دهیم، اما عملیات مالی فعلی را متوقف نمی‌کنیم.
            _doctorSuggestionLoadWarning = "خواندن پیشنهاد پزشک انجام نشد: " + ex.Message;
        }
    }

    private void CashPageDataLoad()
    {
        _Cash = new BLL.Models.Cash();

        CheckReadOnly();

        _page = _bllPage.PageCashLoad(0, _AppDataState.PageCur.DepID, _AppDataState.PageCur.PageCode);
        LoadDoctorDiscountSuggestion();

        _Cash.CRUD = 1;
        _Cash.EncID = _page.EncID;
        _Cash.PageID = _page.PageID;
        _CashList = _bllCash.CashListCRUD(_Cash);
    }

    protected BLL.Report _bllReportRun = new();
    protected readonly Stimul _appStimul = new();

    protected void DoSave()
    {
        if (!CheckValidation()) return;


        if (_Cash.CashID > 0) _Cash.CRUD = 2;

        _Cash.CRUD = 0;
        _Cash.CashType = 1;
        _Cash.EncID = _page.EncID;
        _Cash.PageID = _page.PageID;

        _Cash.ModID = _page.ModID;
        _Cash.DepID = _page.DepID;

        _Cash.PayAmount = _page.RemainAmount;


        _CashList = _bllCash.CashListCRUD(_Cash);


        //Stimulsoft.Report.StiReport report = _bllReportRun.RepRptStmFileLoad(100003);
        //_appStimul.PrintReport(CSet.cnStringHIS, report, "CashID", _Cash.PageID.ToString());

        _page = _bllPage.PageCashLoad(_Cash.PageID, 0, 0);
        CashPageDataLoad();

        //  DoRefresh();
    }

    protected void DoPrint()
    {
    }

    #endregion

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion

    #region FormSetting

    private readonly int _FormID = 2;
    private readonly FormSetting _bllFormSetting = new();
    private DataTable _dtFormSetting = new();

    protected string _ClassCaptionError = "badge bg-danger";


    protected bool uiDiscountReferTypeRequired,
        uiDiscountActionTakenRequired,
        uiDiscountTypeRequired,
        uiDiscountAmountRequired;

    private void FormSetting()
    {
        _dtFormSetting = _bllFormSetting.FormSettingLoad(_FormID);
        FormSettingUI();
    }


    private void FormSettingUI()
    {
        string UiName, UiCaption, UiTypePrefix, UiVisiblestr = "";
        int UiType = 0, FormSubID = 0, UiRecNo = 0;
        bool UiRequired, UiVisible, UiEnable;

        var drFormSetting = _dtFormSetting.Select("IsUI=1");

        foreach (var row in drFormSetting)
        {
            FormSubID = Convert.ToInt32(row["FormSubID"]);
            UiName = row["UiName"].ToString();
            UiType = Convert.ToInt32(row["Uitype"]);
            UiTypePrefix = row["UiTypePrefix"].ToString();

            UiCaption = row["UiCaption"].ToString();
            UiRecNo = Convert.ToInt32(row["RecNo"]);
            UiRequired = Convert.ToBoolean(row["IsRequired"]);
            UiVisible = Convert.ToBoolean(row["Visible"]);


            if (UiName == "DiscountReferType") uiDiscountReferTypeRequired = UiRequired;

            if (UiName == "DiscountActionTaken") uiDiscountActionTakenRequired = UiRequired;

            if (UiName == "DiscountType") uiDiscountTypeRequired = UiRequired;

            if (UiName == "DiscountAmount") uiDiscountAmountRequired = UiRequired;
        }
    }

    #endregion

    #region Validation

    protected string CaptionPayGroupCss,
        CaptionPayTypeCss,
        CaptionBankCss;

    protected string _PopupBodyMassage { get; set; }
    protected string _PopupHeaderText { get; set; }
    protected string _ButtonText1 { get; set; }
    protected string _ButtonText2 { get; set; }
    protected bool _PopupDialogVisible { get; set; }
    protected bool _IsWarningMessage { get; set; }
    protected bool _PopupResult { get; set; }
    public bool _enabled { get; set; } = true;

    private void CheckReadOnly()
    {
        _enabled = true;
        if (_AppDataState.EncCur.EncStatus >= 4) _enabled = false;
    }

    protected bool CheckValidation()
    {
        var isValid = true;

        CaptionPayGroupCss = "";
        CaptionPayTypeCss = "";
        CaptionBankCss = "";


        if (_Cash.PayGroup == 0)
        {
            CaptionPayGroupCss = _appHtml.ClassChange(CaptionPayGroupCss, _ClassCaptionError, true);
            isValid = false;
        }

        if (_Cash.PayType == 0)
        {
            CaptionPayTypeCss = _appHtml.ClassChange(CaptionPayTypeCss, _ClassCaptionError, true);
            isValid = false;
        }

        if (_Cash.Bank == 0)
        {
            CaptionBankCss = _appHtml.ClassChange(CaptionBankCss, _ClassCaptionError, true);
            isValid = false;
        }


        return isValid;
    }

    #endregion
}