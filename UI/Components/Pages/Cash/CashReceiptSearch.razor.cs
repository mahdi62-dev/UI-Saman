using System.Data;
using API.APP.HTML;
using BLL;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Pages.Cash;

public partial class CashReceiptSearch : ComponentBase
{
    protected bool _IsShowReport;

    protected string PageTitle = "/ گزارش دریافت پرداخت";
    private IGrid MyGrid { get; set; }

    #region Cash

    protected HTML _appHtml = new();
    protected Dep _bllDep = new();
    protected ADR _bllADR = new();
    protected BLL.Dr _bllDr = new();
    protected BLL.Models.Cash _Cash = new();
    protected BLL.Models.Cash _CashSidbar = new();

    protected BLL.Cash _bllCash = new();

    protected List<BLL.Models.ADR> _AdrTransTypeList = new();
    protected List<BLL.Models.ADR> _AdrPayTypeList = new();
    protected List<BLL.Models.ADR> _AdrPayGroupList = new();
    protected List<BLL.Models.ADR> _AdrBankList = new();
    protected List<BLL.Models.ADR> _AdrAboutList = new();
    protected List<BLL.Models.Dr> _DrList = new();
    protected List<BLL.Models.Cash> _CashList = new();

    protected override void OnInitialized()
    {
        _AdrTransTypeList = _bllADR.GetAdrList("TransType", null);
        _AdrPayTypeList = _bllADR.GetAdrList("PayType", null);
        _AdrPayGroupList = _bllADR.GetAdrList("PayGroup", null);
        _DrList = _bllDr.GetDrList(null);
        _AdrBankList = _bllADR.GetAdrList("Bank", "IsDisable=0");
        _AdrAboutList = _bllADR.GetAdrList("CashAboutType", null);
    }

    protected void DoSearch()
    {
        _CashList = _bllCash.CashSearch(_Cash);
    }

    protected void DoPrint()
    {
    }

    private void OnRowClickGridCash(GridRowClickEventArgs e)
    {
        var cashID = Convert.ToInt32(e.Grid.GetRowValue(e.VisibleIndex, "CashID"));
        _CashSidbar = _CashList.Where(cashid => cashid.CashID == cashID).FirstOrDefault();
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

    protected string
        CaptionPayAmountCss,
        CaptionPayGroupCss,
        CaptionPayTypeCss,
        CaptionBankCss,
        CaptionTransTypeCss,
        CaptionCashDateCss;

    protected bool CheckValidation()
    {
        var isValid = true;

        CaptionPayAmountCss = "";
        CaptionPayGroupCss = "";
        CaptionPayTypeCss = "";
        CaptionBankCss = "";
        CaptionTransTypeCss = "";
        CaptionCashDateCss = "";

        if (_Cash.PayGroup == 0)
        {
            CaptionPayGroupCss = _appHtml.ClassChange(CaptionPayGroupCss, _ClassCaptionError, true);
            isValid = false;
        }


        if (_Cash.PayAmount.ToString() == "0" || string.IsNullOrEmpty(_Cash.PayAmount.ToString()))
        {
            CaptionPayAmountCss = _appHtml.ClassChange(CaptionPayAmountCss, _ClassCaptionError, true);
            isValid = false;
        }

        if (_Cash.PayType == 0)
        {
            CaptionPayTypeCss = _appHtml.ClassChange(CaptionPayTypeCss, _ClassCaptionError, true);
            isValid = false;
        }

        if ((_Cash.PayType == 1 || _Cash.PayType == 3) && _Cash.Bank == 0)
        {
            CaptionBankCss = _appHtml.ClassChange(CaptionBankCss, _ClassCaptionError, true);
            isValid = false;
        }

        if (_Cash.PayGroup == 0)
        {
            CaptionPayGroupCss = _appHtml.ClassChange(CaptionPayGroupCss, _ClassCaptionError, true);
            isValid = false;
        }


        if (_Cash.TransType == 0)
        {
            CaptionTransTypeCss = _appHtml.ClassChange(CaptionTransTypeCss, _ClassCaptionError, true);
            isValid = false;
        }

        //if (string.IsNullOrEmpty(_Cash.CashDate.ToString()))
        //{
        //    CaptionCashDateCss = _appHtml.ClassChange(CaptionCashDateCss, _ClassCaptionError, true);
        //    isValid = false;
        //}


        return isValid;
    }

    #endregion
}