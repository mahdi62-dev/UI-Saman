using System.Data;
using API.APP.HTML;
using BLL;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;
using UI.Components.Shared.UC.Enc;

namespace UI.Components.Pages.Discount;

public partial class Discount : ComponentBase
{
    protected HTML _appHtml = new();
    protected ADR _bllADR = new();
    protected Dep _bllDep = new();
    protected BLL.Discount _bllDiscount = new();

    protected BLL.Page _bllPage = new();
    protected BLL.Models.Discount _discount = new();

    protected List<BLL.Models.Discount> _DiscountList = new();

    //DxDataGrid<BLL.Models.Discount> MyGrid;
    protected EncSidebar _encSidebar;

    protected BLL.Models.Page _page = new();
    protected int _PercentDis;

    protected long _RemainAmount;
    private List<BLL.Models.ADR> AdrDiscountActionTakenList = new();

    private List<BLL.Models.ADR> AdrDiscountReferTypeList = new();
    private List<BLL.Models.ADR> AdrDiscountTypeList = new();

    protected string PageTitle = "/ ثبت تخفیف";
    private IReadOnlyList<object> SelectedGridRows { get; set; }

    private IGrid MyGrid { get; set; }

    protected bool CanEditDiscountRows => _AppDataState.HasPermission("Discount.PageDiscount.Edit");

    protected override void OnInitialized()
    {
        FormSetting();

        AdrDiscountReferTypeList = _bllADR.GetAdrList("DiscountReferType", null);
        AdrDiscountActionTakenList = _bllADR.GetAdrList("DiscountActionTaken", null);
        AdrDiscountTypeList = _bllADR.GetAdrList("DiscountType", null);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender) Load();
    }

    protected void Load()
    {
        _DiscountList = new List<BLL.Models.Discount>();
        _discount = new BLL.Models.Discount();
        _discount.CRUD = 1;
        _discount.PageID = _AppDataState.PageCur.PageID;
        _DiscountList = _bllDiscount.DiscountCRUD(_discount);

        _RemainAmount = _AppDataState.PageCur.RemainAmount;

        if (MyGrid != null)
        {
            MyGrid.ClearSelection();
            MyGrid.Reload();
        }
    }

    protected void DoSave()
    {
        if (!CheckValidation()) return;

        _discount.CRUD = 0;
        _discount.ModID = _AppDataState.DS.ModID;
        _discount.EncID = _AppDataState.PageCur.EncID;
        _discount.PageID = _AppDataState.PageCur.PageID;
        _discount.IsDisable = false;
        _discount.EncType = 1;
        _discount.DepID = _AppDataState.PageCur.DepID;
        _discount.UserPersID = _AppDataState.Oper.OperPersID;
        _bllDiscount.DiscountCRUD(_discount);

        _encSidebar.PageList(_AppDataState.PageCur.PageCode);
    }

    protected void DoCancel()
    {
        NavigationManager.NavigateTo("./Page");
    }

    protected void SaveDiscountRow(BLL.Models.Discount row)
    {
        if (!CanEditDiscountRows) return;
        if (row == null || row.DiscountID <= 0) return;

        if (!row.IsDisable && (row.DiscountReferType <= 0 || row.DiscountActionTaken <= 0 || row.DiscountType <= 0 || row.DiscountAmount <= 0))
        {
            _PopupHeaderText = "خطای اطلاعات تخفیف";
            _PopupBodyMassage = "برای ذخیره تخفیف فعال، دلیل مراجعه، اقدام انجام شده، گروه تخفیف و مبلغ تخفیف الزامی است.";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;
            return;
        }

        try
        {
            row.UserPersID = _AppDataState.Oper.OperPersID;
            _bllDiscount.DiscountPageRowUpdate(row, _AppDataState.Oper.OperPersID);

            _page = _bllPage.PageCashLoad(row.PageID, 0, 0);
            _AppDataState.PageCur = _page;
            _encSidebar.PageList(_page.PageCode);
            Load();
            MyGrid?.Reload();
        }
        catch (Exception ex)
        {
            _PopupHeaderText = "خطای ذخیره تخفیف";
            _PopupBodyMassage = ex.Message;
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;
        }
    }


    private void OnEncChanged()
    {
        Load();
    }

    private void PopupClosed()
    {
        _PopupDialogVisible = false;
    }

    private void OnTextChanged(string newValue)
    {
        if (Convert.ToInt32(newValue) > 0)
            _discount.DiscountAmount = (long)(_RemainAmount * (Convert.ToDouble(newValue) / 100));
    }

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

    protected string CaptionDiscountReferTypeCss,
        CaptionDiscountActionTakenCss,
        CaptionDiscountTypeCss,
        CaptionDiscountAmountCss;

    protected string _PopupBodyMassage { get; set; }
    protected string _PopupHeaderText { get; set; }
    protected string _ButtonText1 { get; set; }
    protected string _ButtonText2 { get; set; } = null;
    protected bool _PopupDialogVisible { get; set; }
    protected bool _IsWarningMessage { get; set; }

    protected bool CheckValidation()
    {
        var isValid = true;

        CaptionDiscountReferTypeCss = "";
        CaptionDiscountActionTakenCss = "";
        CaptionDiscountTypeCss = "";
        CaptionDiscountAmountCss = "";

        if (uiDiscountReferTypeRequired || _discount.DiscountReferType == 0)
        {
            CaptionDiscountReferTypeCss =
                _appHtml.ClassChange(CaptionDiscountReferTypeCss, _ClassCaptionError, true);
            isValid = false;
        }

        if (uiDiscountActionTakenRequired || _discount.DiscountActionTaken == 0)
        {
            CaptionDiscountActionTakenCss =
                _appHtml.ClassChange(CaptionDiscountActionTakenCss, _ClassCaptionError, true);
            isValid = false;
        }

        if (uiDiscountTypeRequired || _discount.DiscountType == 0)
        {
            CaptionDiscountTypeCss = _appHtml.ClassChange(CaptionDiscountTypeCss, _ClassCaptionError, true);
            isValid = false;
        }

        if (uiDiscountAmountRequired || _discount.DiscountAmount == 0)
        {
            CaptionDiscountAmountCss = _appHtml.ClassChange(CaptionDiscountAmountCss, _ClassCaptionError, true);
            isValid = false;
        }

        if (Convert.ToInt64(_discount.DiscountAmount) > Convert.ToInt64(_page.RemainAmount))
        {
            _PopupBodyMassage = "مبلغ تخفیف وارد شده از مانده بیمار بیشتر می باشد";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;
            CaptionDiscountAmountCss = _appHtml.ClassChange(CaptionDiscountAmountCss, _ClassCaptionError, true);
            isValid = false;
        }

        return isValid;
    }

    #endregion
}