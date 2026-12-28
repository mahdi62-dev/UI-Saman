using System.Data;
using System.Text.Json;
using API.APP.HTML;
using BLL;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using UI.APK;
using UI.Components.Shared.UC.Enc;

namespace UI.Components.Pages.Discount;

public partial class Discount : ComponentBase
{
    [Parameter] public string? Mode { get; set; }

    protected HTML _appHtml = new();
    protected ADR _bllADR = new();
    protected Dep _bllDep = new();
    protected BLL.Discount _bllDiscount = new();
    protected BLL.Cash _bllCash = new();

    protected BLL.Page _bllPage = new();
    protected BLL.Models.Discount _discount = new();

    protected List<BLL.Models.Discount> _DiscountList = new();

    //DxDataGrid<BLL.Models.Discount> MyGrid;
    protected EncSidebar _encSidebar;

    protected BLL.Models.Page _page = new();
    protected string _doctorDiscountSuggestion = "";
    protected string _doctorSuggestionLoadWarning = "";
    protected int _PercentDis;

    protected long _RemainAmount;
    private List<BLL.Models.ADR> AdrDiscountActionTakenList = new();

    private List<BLL.Models.ADR> AdrDiscountReferTypeList = new();
    private List<BLL.Models.ADR> AdrDiscountTypeList = new();

    protected string PageTitle = "/ ثبت تخفیف";
    protected bool IsInpatientDiscountMode => string.Equals(Mode, "Inpatient", StringComparison.OrdinalIgnoreCase) || string.Equals(Mode, "Enc", StringComparison.OrdinalIgnoreCase);
    private IReadOnlyList<object> SelectedGridRows { get; set; }

    private IGrid MyGrid { get; set; }

    protected bool Can(string permissionKey) => _AppDataState.HasPermission(permissionKey) || _AppDataState.Oper.OperPersID == 1;
    protected bool CanEditDiscountRows => _AppDataState.HasPermission("Discount.PageDiscount.Edit");
    protected bool CanEditInpatientDiscountRows => _AppDataState.HasPermission("Discount.Inpatient.Edit") || _AppDataState.Oper.OperPersID == 1;
    protected bool CanSaveInpatientDiscount => IsInpatientDiscountMode
                                               && CanEditInpatientDiscountRows
                                               && _selectedInpatientPatient != null
                                               && _selectedInpatientPage != null
                                               && _selectedInpatientPage.PageID > 0
                                               && _selectedInpatientPage.RemainAmount > 0
                                               && _discount.DiscountAmount > 0;
    protected string SaveInpatientDiscountTooltip => !CanEditInpatientDiscountRows
        ? "ثبت تخفیف برگه انتخاب‌شده: دسترسی ثبت تخفیف بستری/DayCare ندارید"
        : (_selectedInpatientPatient == null
            ? "ثبت تخفیف برگه انتخاب‌شده: ابتدا بیمار را انتخاب کنید"
            : (_selectedInpatientPage == null || _selectedInpatientPage.PageID <= 0
                ? "ثبت تخفیف برگه انتخاب‌شده: ابتدا برگه را انتخاب کنید"
                : (_selectedInpatientPage.RemainAmount <= 0
                    ? "ثبت تخفیف برگه انتخاب‌شده: برگه مانده ندارد"
                    : (_discount.DiscountAmount <= 0 ? "ثبت تخفیف برگه انتخاب‌شده: مبلغ تخفیف معتبر نیست" : "ثبت تخفیف برگه انتخاب‌شده"))));

    protected string _inpatientDate1 = "";
    protected string _inpatientDate2 = "";
    protected string _inpatientSearchText = "";
    protected int _inpatientEncTypeFilter = -1;
    protected List<BLL.Models.ADR> InpatientEncTypeFilterList = new()
    {
        new BLL.Models.ADR { ID = -1, Name = "همه بستری/DayCare" },
        new BLL.Models.ADR { ID = 1, Name = "DayCare / بستری موقت" },
        new BLL.Models.ADR { ID = 2, Name = "بستری" }
    };
    protected List<BLL.Models.CashEncPatient> _inpatientPatientList = new();
    protected BLL.Models.CashEncPatient? _selectedInpatientPatient;
    protected List<BLL.Models.CashEncPage> _inpatientPageList = new();
    protected BLL.Models.CashEncPage? _selectedInpatientPage;
    protected long InpatientTotalAmount => _inpatientPageList.Sum(x => x.TotalAmount);
    protected long InpatientPatientAmount => _inpatientPageList.Sum(x => x.PatientAmount);
    protected long InpatientDiscountAmount => _inpatientPageList.Sum(x => x.DiscountAmount);
    protected long InpatientPayAmount => _inpatientPageList.Sum(x => x.PayAmount);
    protected long InpatientRemainAmount => _inpatientPageList.Sum(x => x.RemainAmount);

    protected override void OnInitialized()
    {
        FormSetting();

        AdrDiscountReferTypeList = _bllADR.GetAdrList("DiscountReferType", null);
        AdrDiscountActionTakenList = _bllADR.GetAdrList("DiscountActionTaken", null);
        AdrDiscountTypeList = _bllADR.GetAdrList("DiscountType", null);

        if (IsInpatientDiscountMode)
        {
            PageTitle = "/ تخفیفات و مددکاری بستری";
            var today = new API.APP.SDate().ShamsiDate().Substring(0, 10);
            _inpatientDate2 = today;
            _inpatientDate1 = today.Length >= 8 ? today.Substring(0, 8) + "01" : today;
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        if (IsInpatientDiscountMode) SearchInpatientDiscountPatients();
        else Load();
    }

    protected void Load()
    {
        _DiscountList = new List<BLL.Models.Discount>();
        _discount = new BLL.Models.Discount();
        _discount.CRUD = 1;
        _discount.PageID = _AppDataState.PageCur.PageID;
        _DiscountList = _bllDiscount.DiscountCRUD(_discount);

        _RemainAmount = _AppDataState.PageCur.RemainAmount;
        LoadDoctorDiscountSuggestion();

        if (MyGrid != null)
        {
            MyGrid.ClearSelection();
            MyGrid.Reload();
        }
    }

    private void LoadDoctorDiscountSuggestion()
    {
        _doctorDiscountSuggestion = "";
        _doctorSuggestionLoadWarning = "";
        var encID = _AppDataState.PageCur?.EncID ?? 0;
        if (encID <= 0) return;

        try
        {
            var visit = new BLL.DrVisit().DrVisitCRUD(new BLL.Models.DrVisit
            {
                CRUD = 1,
                EncID = encID
            });
            if (string.IsNullOrWhiteSpace(visit?.F1)) return;
            var visitInfo = JsonSerializer.Deserialize<BLL.Models.VisitItem>(visit.F1);
            _doctorDiscountSuggestion = visitInfo?.DiscountSuggestionCode ?? "";
        }
        catch (Exception ex)
        {
            _doctorSuggestionLoadWarning = "خواندن پیشنهاد پزشک برای تخفیف انجام نشد: " + ex.Message;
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
        NavigationManager.NavigateTo(IsInpatientDiscountMode ? "./MP" : "./Page");
    }

    protected void SaveDiscountRow(BLL.Models.Discount row)
    {
        if (IsInpatientDiscountMode ? !CanEditInpatientDiscountRows : !CanEditDiscountRows) return;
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

            if (IsInpatientDiscountMode)
            {
                if (_selectedInpatientPatient != null)
                    SelectInpatientDiscountPatient(_selectedInpatientPatient);
            }
            else
            {
                _page = _bllPage.PageCashLoad(row.PageID, 0, 0);
                _AppDataState.PageCur = _page;
                _encSidebar?.PageList(_page.PageCode);
                Load();
                MyGrid?.Reload();
            }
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

    protected void SearchInpatientDiscountPatients()
    {
        _selectedInpatientPatient = null;
        _selectedInpatientPage = null;
        _inpatientPageList = new();
        _DiscountList = new();
        _discount = new BLL.Models.Discount();
        _PercentDis = 0;

        try
        {
            _inpatientPatientList = _bllCash.CashEncPatientList(_inpatientDate1, _inpatientDate2, _inpatientSearchText, true)
                .Where(x => x.EncType == 1 || x.EncType == 2)
                .Where(x => _inpatientEncTypeFilter < 0 || x.EncType == _inpatientEncTypeFilter)
                .ToList();
        }
        catch (Exception ex)
        {
            ShowPopup("خطا در خواندن بیماران بستری/DayCare", ex.Message, true);
        }
    }

    protected void SelectInpatientDiscountPatient(BLL.Models.CashEncPatient patient)
    {
        _selectedInpatientPatient = patient;
        _selectedInpatientPage = null;
        _discount = new BLL.Models.Discount();
        _PercentDis = 0;

        try
        {
            _inpatientPageList = _bllCash.CashEncPageList(patient.EncID);
            _selectedInpatientPage = _inpatientPageList.FirstOrDefault(x => x.RemainAmount > 0) ?? _inpatientPageList.FirstOrDefault();
            _DiscountList = LoadInpatientDiscountList(patient.EncID);
        }
        catch (Exception ex)
        {
            ShowPopup("خطا در خواندن برگه‌های بیمار", ex.Message, true);
        }
    }

    protected void SelectInpatientDiscountPage(BLL.Models.CashEncPage page)
    {
        _selectedInpatientPage = page;
        _discount = new BLL.Models.Discount();
        _PercentDis = 0;
    }

    protected void DoSaveInpatientDiscount()
    {
        if (_selectedInpatientPatient == null || _selectedInpatientPage == null)
        {
            ShowPopup("پیام", "ابتدا بیمار و برگه مورد نظر را انتخاب کنید.", true);
            return;
        }

        if (!CheckValidation()) return;

        try
        {
            _discount.CRUD = 0;
            _discount.ModID = _selectedInpatientPage.ModID;
            _discount.EncID = _selectedInpatientPatient.EncID;
            _discount.PageID = _selectedInpatientPage.PageID;
            _discount.IsDisable = false;
            // spDiscount فعلی فقط شاخه DiscountEncType=0 را برای ثبت/محاسبه Page اجرا می‌کند؛
            // نوع مراجعه بیمار جداگانه در Enc نگهداری می‌شود و برای فیلتر/نمایش استفاده شده است.
            _discount.DiscountEncType = 0;
            _discount.EncType = (byte)_selectedInpatientPatient.EncType;
            _discount.DepID = _selectedInpatientPage.DepID > 0 ? _selectedInpatientPage.DepID : _selectedInpatientPatient.DepID;
            _discount.Date = string.IsNullOrWhiteSpace(_discount.Date) ? new API.APP.SDate().ShamsiDate() : _discount.Date;
            _discount.UserPersID = _AppDataState.Oper.OperPersID;

            _bllDiscount.DiscountCRUD(_discount);
            RecalculateInpatientDiscountPage(_discount.PageID, _discount.EncID);
            ShowPopup("ثبت تخفیف", "تخفیف برگه انتخاب‌شده ثبت و محاسبات مالی بیمار به‌روزرسانی شد.", false);

            var encID = _selectedInpatientPatient.EncID;
            SelectInpatientDiscountPatient(_selectedInpatientPatient);
            _selectedInpatientPage = _inpatientPageList.FirstOrDefault(x => x.PageID == _discount.PageID) ?? _selectedInpatientPage;
            _discount = new BLL.Models.Discount();
            _PercentDis = 0;
        }
        catch (Exception ex)
        {
            ShowPopup("خطا در ثبت تخفیف", ex.Message, true);
        }
    }

    private List<BLL.Models.Discount> LoadInpatientDiscountList(int encID)
    {
        var result = new List<BLL.Models.Discount>();
        foreach (var page in _inpatientPageList.Where(x => x.EncID == encID || encID > 0))
        {
            var list = _bllDiscount.DiscountCRUD(new BLL.Models.Discount { CRUD = 1, PageID = page.PageID });
            if (list != null && list.Count > 0) result.AddRange(list);
        }
        return result
            .OrderByDescending(x => x.Date)
            .ThenByDescending(x => x.DiscountID)
            .ToList();
    }

    private void RecalculateInpatientDiscountPage(int pageID, int encID)
    {
        try
        {
            var rows = _bllDiscount.DiscountCRUD(new BLL.Models.Discount { CRUD = 1, PageID = pageID });
            foreach (var row in rows.Where(x => x.PageID == pageID))
            {
                row.UserPersID = _AppDataState.Oper.OperPersID;
                _bllDiscount.DiscountPageRowUpdate(row, _AppDataState.Oper.OperPersID);
            }
        }
        catch
        {
            // در نسخه قدیمی BLL، خود spDiscount بعد از Insert محاسبات Page را انجام می‌دهد.
        }
    }

    protected void InpatientSearchChanged(ChangeEventArgs e) => _inpatientSearchText = e.Value?.ToString() ?? "";

    protected void InpatientSearchKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter") SearchInpatientDiscountPatients();
    }

    protected string InpatientPatientRowClass(BLL.Models.CashEncPatient p) => _selectedInpatientPatient?.EncID == p.EncID ? "table-primary" : "";

    protected string InpatientPageRowClass(BLL.Models.CashEncPage p) => _selectedInpatientPage?.PageID == p.PageID ? "table-primary" : (p.RemainAmount <= 0 ? "table-success-subtle" : "");

    private void OnInpatientPercentChanged(string newValue)
    {
        if (_selectedInpatientPage == null) return;
        if (int.TryParse(newValue, out var percent) && percent > 0)
            _discount.DiscountAmount = (long)(_selectedInpatientPage.RemainAmount * (Convert.ToDouble(percent) / 100));
    }

    private void ShowPopup(string header, string message, bool warning)
    {
        _PopupHeaderText = header;
        _PopupBodyMassage = message;
        _ButtonText1 = "تائید";
        _IsWarningMessage = warning;
        _PopupDialogVisible = true;
    }


    private void OnEncChanged()
    {
        if (!IsInpatientDiscountMode) Load();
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

        var remainForValidation = IsInpatientDiscountMode ? (_selectedInpatientPage?.RemainAmount ?? 0) : _page.RemainAmount;
        if (Convert.ToInt64(_discount.DiscountAmount) > Convert.ToInt64(remainForValidation))
        {
            _PopupBodyMassage = "مبلغ تخفیف وارد شده از مانده بیمار/برگه بیشتر می باشد";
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