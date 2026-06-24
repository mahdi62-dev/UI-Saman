using System.Data;
using API.APP.HTML;
using BLL;
using DAL;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using UI.APK;

namespace UI.Components.Pages.Cash;

public partial class CashOther : ComponentBase
{
    protected string PageTitle = "/ صندوق متفرقه";
    private IGrid MyGrid { get; set; }

    #region Cash

    protected HTML _appHtml = new();
    protected Dep _bllDep = new();
    protected ADR _bllADR = new();
    protected BLL.Dr _bllDr = new();
    protected BLL.Models.Cash _Cash = new();
    protected BLL.Cash _bllCash = new();

    protected List<BLL.Models.ADR> _AdrTransTypeList = new();
    protected List<BLL.Models.ADR> _AdrPayTypeList = new();
    protected List<BLL.Models.ADR> _AdrPayGroupList = new();
    protected List<BLL.Models.ADR> _AdrBankList = new();
    protected List<BLL.Models.ADR> _AdrAboutList = new();
    protected List<BLL.Models.Dr> _DrList = new();
    protected List<BLL.Models.Cash> _CashList = new();

    protected bool _enabled;
    protected bool _PopupReportDialogVisible { get; set; }
    protected string _PopupReportHeaderText { get; set; }
    protected string _RepID { get; set; } = "";
    protected string _var1 { get; set; }
    protected string _Connstr { get; set; }
    protected bool ShowAdrPopup { get; set; }

    protected override void OnInitialized()
    {
        CashNavigate(100);

        _AdrTransTypeList = _bllADR.GetAdrList("TransType", null);
        _AdrPayTypeList = _bllADR.GetAdrList("PayType", null);
        _AdrPayGroupList = _bllADR.GetAdrList("PayGroup", null);
        _DrList = _bllDr.GetDrList(null);
        _AdrBankList = _bllADR.GetAdrList("Bank", "IsDisable=0");
        _AdrAboutList = _bllADR.GetAdrList("CashAboutType", null);
    }

    public void CashNavigate(int FuncType)
    {
        _Cash.CRUD = 1;
        _Cash.CashType = 4;
        _Cash.FuncType = FuncType;
        _CashList = _bllCash.CashModelCRUD(_Cash);

        _Cash = _CashList.FirstOrDefault();
        _enabled = false;
    }

    protected void PageCode_keyup(KeyboardEventArgs e)
    {
        if (e.Key == "Enter")
            CashNavigate(0);
    }

    protected void DoSave()
    {
        if (!CheckValidation()) return;

        if (_Cash.CashID > 0) _Cash.CRUD = 2;

        _Cash.CRUD = 0;
        _Cash.CashType = 4;
        _Cash.ModID = _AppDataState.DS.ModID;
        _Cash.DepID = _AppDataState.DS.DepID;
        _Cash.UserPersID = _AppDataState.Oper.OperPersID;

        _bllCash.CashListCRUD(_Cash);
        CashNavigate(100);

        _enabled = false;
    }

    protected void DoNew()
    {
        _Cash = new BLL.Models.Cash();
        _CashList = new List<BLL.Models.Cash>();
        _enabled = true;
    }

    protected void DoPrint()
    {
        _PopupReportHeaderText = "ریپورت قبض متفرقه";
        _RepID = "100004";
        _Connstr = CSet.cnStringHIS;
        _var1 = _Cash.CashID.ToString();
        _PopupReportDialogVisible = true;
    }

    private void PopupReportClosed()
    {
        _PopupReportDialogVisible = false;
    }

    private void PopupAdrClosed()
    {
        ShowAdrPopup = false;
    }

    #endregion

    #region Inject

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