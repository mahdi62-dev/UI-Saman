using System.Data;
using System.Text.Json;
using API.APP.HTML;
using APP;
using BLL;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Shared.UC.Cash;

public partial class CashPagePopup : ComponentBase
{
    protected string PageTitle = "/ صندوق سرپائی";
    private IGrid MyGrid { get; set; }

    #region Cash

    [Parameter] public int DepID { get; set; }
    [Parameter] public int PageCode { get; set; }
    [Parameter] public EventCallback<string> OnLoad { get; set; }

    protected readonly Stimul _appStimul = new();
    protected HTML _appHtml = new();
    protected bool _enabledSave = true;

    protected BLL.Page _bllPage = new();
    protected BLL.Models.Page _page = new();
    protected string _doctorDiscountSuggestion = "";
    protected string _doctorSuggestionLoadWarning = "";
    protected BLL.Models.Cash _Cash = new();
    protected BLL.Cash _bllCash = new();
    protected Report _bllReportRun = new();
    protected ADR _bllADR = new();

    protected List<BLL.Models.ADR> AdrPayTypeList = new();
    protected List<BLL.Models.ADR> AdrBankList = new();
    protected List<BLL.Models.ADR> AdrPayGroupList = new();
    protected List<BLL.Models.Cash> _CashList = new();
    protected bool CanEditReceipts => _AppDataState.HasPermission("Cash.PageReceipt.Edit");
    protected bool _isMobileCashLayout;
    protected bool _cashRowEditorVisible;
    protected BLL.Models.Cash? _cashRowEdit;


    protected override void OnInitialized()
    {
        AdrPayTypeList = _bllADR.GetAdrList("PayType", null);
        AdrBankList = _bllADR.GetAdrList("Bank", "IsDisable=0");
        AdrPayGroupList = _bllADR.GetAdrList("PayGroup", "IsDisable=0");

        CashPageDataLoad();

        //if (_page.RemainAmount == 0)
        //{
        //    _enabledSave = false;
        //}
    }

    private void CashPageDataLoad()
    {
        _Cash = new BLL.Models.Cash();

        CheckReadOnly();

        _page = _bllPage.PageCashLoad(0, DepID, PageCode);
        LoadDoctorDiscountSuggestion();

        _Cash.CRUD = 1;
        _Cash.EncID = _page.EncID;
        _Cash.PageID = _page.PageID;

        _Cash.PayAmount = _page.RemainAmount;
        _CashList = _bllCash.CashListCRUD(_Cash);
        _bllCash.CashPageReceiptInfoLoad(_CashList);
    }

    private void LoadDoctorDiscountSuggestion()
    {
        _doctorDiscountSuggestion = "";
        _doctorSuggestionLoadWarning = "";
        if (_page.EncID <= 0) return;

        try
        {
            var visit = new BLL.DrVisit().DrVisitCRUD(new BLL.Models.DrVisit
            {
                CRUD = 1,
                EncID = _page.EncID
            });
            if (string.IsNullOrWhiteSpace(visit?.F1)) return;

            var visitInfo = JsonSerializer.Deserialize<BLL.Models.VisitItem>(visit.F1);
            _doctorDiscountSuggestion = visitInfo?.DiscountSuggestionCode ?? "";
        }
        catch (Exception ex)
        {
            _doctorSuggestionLoadWarning = "خواندن پیشنهاد پزشک انجام نشد: " + ex.Message;
        }
    }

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

        //_Cash.PayAmount = _page.RemainAmount;
        _Cash.UserPersID = _AppDataState.Oper.OperPersID;

        _CashList = _bllCash.CashListCRUD(_Cash);

        //Stimulsoft.Report.StiReport report = _bllReportRun.RepRptStmFileLoad(100003);
        //_appStimul.PrintReport(CSet.cnStringHIS, report, "CashID", _Cash.PageID.ToString());

        _page = _bllPage.PageCashLoad(_Cash.PageID, 0, 0);

        CashPageDataLoad();
        OnSaveLoad();
    }



    protected void SaveCashRow(BLL.Models.Cash row)
    {
        SaveCashRowCore(row);
    }

    protected void OpenCashRowEditor(BLL.Models.Cash row)
    {
        if (!CanEditReceipts || !_isMobileCashLayout || row == null || row.CashID <= 0) return;

        // Keep edits isolated until the user explicitly saves them.
        _cashRowEdit = new BLL.Models.Cash
        {
            CashID = row.CashID,
            PageID = row.PageID,
            CashDate = row.CashDate,
            PayType = row.PayType,
            PayGroup = row.PayGroup,
            Bank = row.Bank,
            PayAmount = row.PayAmount,
            Note = row.Note,
            BankNumber = row.BankNumber,
            BankDate = row.BankDate
        };
        _cashRowEditorVisible = true;
    }

    protected void CloseCashRowEditor()
    {
        _cashRowEditorVisible = false;
        _cashRowEdit = null;
    }

    protected void SaveMobileCashRow()
    {
        if (!CanEditReceipts || _cashRowEdit == null) return;

        if (SaveCashRowCore(_cashRowEdit))
            CloseCashRowEditor();
    }

    private bool SaveCashRowCore(BLL.Models.Cash row)
    {
        if (!CanEditReceipts || row == null || row.CashID <= 0) return false;

        if (row.PayGroup <= 0 || row.PayType <= 0 || (row.Bank ?? 0) <= 0)
        {
            _PopupHeaderText = "خطای اطلاعات قبض";
            _PopupBodyMassage = "گروه، نحوه پرداخت و بانک برای ذخیره قبض الزامی است.";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;
            return false;
        }

        try
        {
            row.UserPersID = _AppDataState.Oper.OperPersID;
            _bllCash.CashPageReceiptUpdate(row, _AppDataState.Oper.OperPersID);

            _page = _bllPage.PageCashLoad(row.PageID, 0, 0);
            CashPageDataLoad();
            OnSaveLoad();
            MyGrid?.Reload();
            return true;
        }
        catch (Exception ex)
        {
            _PopupHeaderText = "خطای ذخیره قبض";
            _PopupBodyMassage = ex.Message;
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;
            return false;
        }
    }

    protected void DoPrint()
    {
    }

    public Task OnSaveLoad()
    {
        return OnLoad.InvokeAsync();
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

        if (_Cash.PayAmount < 0 && _Cash.PayAmount * -1 > _page.PayAmount) //عودتی بیشتر از کل پرداختی
            isValid = false;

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
