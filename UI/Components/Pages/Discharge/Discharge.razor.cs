using API.APP;
using APP;
using BLL.Models;
using DAL;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using UI.APK;

namespace UI.Components.Pages.Discharge;

public partial class Discharge : ComponentBase
{
    private readonly BLL.Discharge _bll = new();
    private readonly BLL.ADR _bllADR = new();
    private readonly SDate _sDate = new();

    protected string _date1 = "";
    protected string _date2 = "";
    protected string _searchText = "";
    protected int _statusFilter = 3;
    protected int _encTypeFilter = -1;

    protected List<OptionItem> _statusOptions = new()
    {
        new(-1, "همه"),
        new(3, "صف ترخیص"),
        new(4, "ترخیص نهایی / تسویه")
    };

    protected List<OptionItem> _encTypeOptions = new()
    {
        new(-1, "همه"),
        new(0, "سرپایی"),
        new(1, "بستری موقت / DayCare"),
        new(2, "بستری")
    };

    protected List<DischargePatient> _patientList = new();
    protected DischargePatient? _selectedPatient;
    protected DischargeSummary _summary = new();
    protected List<DischargeService> _services = new();
    protected List<DischargeCash> _cashList = new();
    protected List<DischargeBillDetail> _billDetails = new();
    protected List<BLL.Models.ADR> _acceptCostCategoryList = new();

    protected int _detailTabIndex;
    protected string _message = "";
    protected bool _messageIsError;
    protected string LoadingPanelText = "";
    protected bool PanelVisible;
    private int _messageVersion;

    protected bool _finalizePopupVisible;
    protected bool _returnPopupVisible;
    protected bool _endDatePopupVisible;
    protected bool _cancelPopupVisible;
    protected string _newEndDate = "";

    protected bool _reportPopupVisible;
    protected string _reportHeader = "";
    protected string _reportID = "";
    protected string _reportVar1 = "";
    protected string _reportConnstr = "";

    protected bool CanFinalizeWithDebtExplicit => HasExplicitPermission("Discharge.FinalizeWithDebt");
    protected bool CanFinalizeSelected => _selectedPatient != null
                                          && _selectedPatient.EncStatus == 3
                                          && Can("Discharge.Finalize.Save")
                                          && (_summary.RemainAmount <= 0 || CanFinalizeWithDebtExplicit);
    protected bool CanReturnSelected => _selectedPatient != null && _selectedPatient.EncStatus == 3 && Can("Discharge.Return.Save");
    protected bool CanCancelSelected => _selectedPatient != null && _selectedPatient.EncStatus != 4 && Can("Discharge.Cancel.Save");
    protected bool CanEditBillDiscount => _selectedPatient != null && _selectedPatient.EncStatus == 3 && Can("Discharge.BillDiscount.Edit");

    protected string CalculateTooltip => _selectedPatient == null ? "محاسبه مجدد صورتحساب: ابتدا بیمار را انتخاب کنید" : "محاسبه مجدد صورتحساب";
    protected string FinalizeTooltip => _selectedPatient == null
        ? "ترخیص نهایی: ابتدا بیمار را انتخاب کنید"
        : (_selectedPatient.EncStatus != 3
            ? "ترخیص نهایی: بیمار در صف ترخیص نیست"
            : (_summary.RemainAmount > 0 && !CanFinalizeWithDebtExplicit
                ? $"ترخیص نهایی: مانده بیمار صفر نیست ({_summary.RemainAmount:N0})"
                : "ترخیص نهایی"));
    protected string ReturnTooltip => _selectedPatient == null ? "بازگشت از صف ترخیص: ابتدا بیمار را انتخاب کنید" : (_selectedPatient.EncStatus != 3 ? "بازگشت از صف ترخیص: بیمار در صف ترخیص نیست" : "بازگشت از صف ترخیص");
    protected string ChangeEndDateTooltip => _selectedPatient == null ? "تغییر تاریخ ترخیص: ابتدا بیمار را انتخاب کنید" : "تغییر تاریخ ترخیص";
    protected string BillDiscountTooltip => _selectedPatient == null ? "ذخیره تخفیف‌های صورتحساب: ابتدا بیمار را انتخاب کنید" : (_selectedPatient.EncStatus != 3 ? "ذخیره تخفیف‌های صورتحساب: فقط در صف ترخیص مجاز است" : (!Can("Discharge.BillDiscount.Edit") ? "ذخیره تخفیف‌های صورتحساب: دسترسی ویرایش تخفیف ندارید" : "ذخیره تخفیف‌های صورتحساب"));
    protected string PrintBillTooltip => _selectedPatient == null ? "چاپ صورتحساب: ابتدا بیمار را انتخاب کنید" : "چاپ صورتحساب";
    protected string PrintDrugTooltip => _selectedPatient == null ? "چاپ دارو و لوازم: ابتدا بیمار را انتخاب کنید" : "چاپ دارو و لوازم";
    protected string CancelTooltip => _selectedPatient == null ? "کنسلی بیمار: ابتدا بیمار را انتخاب کنید" : (_selectedPatient.EncStatus == 4 ? "کنسلی بیمار: بیمار تسویه/ترخیص نهایی شده است" : "کنسلی بیمار");
    protected string ProfileTooltip => _selectedPatient == null ? "پرونده بیمار: ابتدا بیمار را انتخاب کنید" : "پرونده بیمار";

    protected override void OnInitialized()
    {
        if (!Can("Page.Discharge.View"))
        {
            ShowMessage("شما دسترسی مشاهده صفحه ترخیص را ندارید.", true);
            return;
        }

        _AppDataState.DS.ModID = 6;
        _AppDataState.DS.DepID = 6;
        _AppDataState.NotifyStateChanged();
        LoadLookupData();

        var today = _sDate.ShamsiDate().Substring(0, 10);
        _date2 = today;
        _date1 = today.Length >= 8 ? today.Substring(0, 8) + "01" : today;
        Search();
    }

    protected bool Can(string permissionKey) => _AppDataState.HasPermission(permissionKey);

    private bool HasExplicitPermission(string permissionKey)
    {
        // برای دسترسی‌های مالی پرریسک مثل ترخیص با بدهی، دسترسی implicit ادمین کافی نیست؛
        // باید خود Permission در لیست دسترسی کاربر/گروه نشسته باشد.
        if (string.IsNullOrWhiteSpace(permissionKey)) return false;
        var dt = _AppDataState.dtSACUserPermission;
        if (dt == null || dt.Rows.Count == 0 || !dt.Columns.Contains("ActionNameEn")) return false;
        var safeKey = permissionKey.Replace("'", "''");
        return dt.Select($"ActionNameEn = '{safeKey}'").Length > 0;
    }

    private void LoadLookupData()
    {
        try
        {
            _acceptCostCategoryList = _bllADR.GetAdrListSP("EncBillAmountCategory");
        }
        catch
        {
            _acceptCostCategoryList = new List<BLL.Models.ADR>();
        }
    }

    protected void Search()
    {
        if (!Can("Page.Discharge.View")) return;

        try
        {
            _selectedPatient = null;
            ClearDetails();
            _patientList = _bll.SearchPatients(_date1, _date2, _searchText, _statusFilter, _encTypeFilter);
            if (_patientList.Count == 0) ShowMessage("بیماری با فیلترهای انتخاب‌شده پیدا نشد.", false);
            else ClearMessage();
        }
        catch (Exception ex)
        {
            _patientList = new();
            ShowMessage("خطا در جستجوی بیماران ترخیص: " + ex.Message, true);
        }
    }

    protected void SelectPatient(DischargePatient patient)
    {
        _selectedPatient = patient;
        LoadDetails(patient.EncID);
    }

    private void LoadDetails(int encID)
    {
        try
        {
            _summary = _bll.GetSummary(encID);
            _services = _bll.GetServices(encID);
            _cashList = _bll.GetCash(encID);
            _billDetails = _bll.GetBillDetails(encID);
            ClearMessage();
        }
        catch (Exception ex)
        {
            ClearDetails();
            ShowMessage("خطا در خواندن جزئیات ترخیص: " + ex.Message, true);
        }
    }

    protected void CalculateSelected()
    {
        if (_selectedPatient == null) return;
        var result = _bll.Calculate(_selectedPatient.EncID, _AppDataState.Oper.OperPersID);
        var isError = result.StartsWith("خطا");
        ShowMessage(result, isError);
        LoadDetails(_selectedPatient.EncID);
        SearchKeepSelected(_selectedPatient.EncID);
    }

    protected void ShowFinalizePopup()
    {
        if (_selectedPatient == null) return;
        LoadDetails(_selectedPatient.EncID);
        if (_summary.RemainAmount > 0 && !CanFinalizeWithDebtExplicit)
        {
            ShowMessage($"امکان ترخیص نهایی وجود ندارد؛ مانده بیمار {_summary.RemainAmount:N0} است. ابتدا تسویه کامل صندوق انجام شود.", true);
            return;
        }
        _finalizePopupVisible = true;
    }

    protected void FinalizeSelected()
    {
        if (_selectedPatient == null) return;
        var encID = _selectedPatient.EncID;
        var allowWithDebt = CanFinalizeWithDebtExplicit;
        var result = _bll.FinalizeDischarge(encID, _AppDataState.Oper.OperPersID, allowWithDebt);
        _finalizePopupVisible = false;
        ShowMessage(result, result.Contains("امکان") || result.StartsWith("خطا"));
        Search();
    }

    protected void ShowReturnPopup()
    {
        if (_selectedPatient == null) return;
        _returnPopupVisible = true;
    }

    protected void ReturnSelected()
    {
        if (_selectedPatient == null) return;
        var result = _bll.ReturnFromDischarge(_selectedPatient.EncID, _AppDataState.Oper.OperPersID);
        _returnPopupVisible = false;
        ShowMessage(result, result.StartsWith("خطا"));
        Search();
    }

    protected void ShowCancelPopup()
    {
        if (_selectedPatient == null) return;
        _cancelPopupVisible = true;
    }

    protected void CancelSelected()
    {
        if (_selectedPatient == null) return;
        var result = _bll.CancelAdmission(_selectedPatient.EncID, _AppDataState.Oper.OperPersID);
        _cancelPopupVisible = false;
        ShowMessage(result, result.Contains("ابتدا") || result.StartsWith("خطا"));
        Search();
    }

    protected void SaveBillDiscounts()
    {
        if (_selectedPatient == null) return;
        if (!CanEditBillDiscount)
        {
            ShowMessage("شما دسترسی ویرایش تخفیف‌های صورتحساب را ندارید.", true);
            return;
        }

        var result = _bll.SaveBillDiscounts(_billDetails, _selectedPatient.EncID, _AppDataState.Oper.OperPersID);
        ShowMessage(result, result.StartsWith("خطا"));
        LoadDetails(_selectedPatient.EncID);
        SearchKeepSelected(_selectedPatient.EncID);
    }

    protected async Task AsyncPrintDrug()
    {
        if (_selectedPatient == null) return;

        LoadingPanelText = "در حال ایجاد گزارش ...";
        PanelVisible = true;
        await InvokeAsync(StateHasChanged);

        var canPrint = await Task.Run(() => PrepareSelectedReportData());
        string drugPrintMessage = "";
        if (canPrint)
            drugPrintMessage = await Task.Run(() => _bll.CheckDrugSupplyForPrint(_selectedPatient.EncID));

        if (!string.IsNullOrWhiteSpace(drugPrintMessage))
        {
            PanelVisible = false;
            ShowMessage(drugPrintMessage, true);
            return;
        }

        if (canPrint)
            DoPrintDrug();

        PanelVisible = false;
        if (canPrint)
            _reportPopupVisible = true;
    }

    private void DoPrintDrug()
    {
        if (_selectedPatient == null) return;
        _reportHeader = "گزارش دارو و لوازم بیمار";
        _reportID = "100002";
        _reportVar1 = _selectedPatient.EncID.ToString();
        _reportConnstr = CSet.cnStringHIS;
    }

    protected void CloseFinalizePopup() => _finalizePopupVisible = false;
    protected void CloseReturnPopup() => _returnPopupVisible = false;
    protected void CloseCancelPopup() => _cancelPopupVisible = false;
    protected void CloseEndDatePopup() => _endDatePopupVisible = false;
    protected void CloseReportPopup() => _reportPopupVisible = false;

    protected void ShowEndDatePopup()
    {
        if (_selectedPatient == null) return;
        _newEndDate = string.IsNullOrWhiteSpace(_selectedPatient.EndDate) ? _sDate.ShamsiDate() : _selectedPatient.EndDate;
        _endDatePopupVisible = true;
    }

    protected void ChangeEndDate()
    {
        if (_selectedPatient == null) return;
        if (!Can("Discharge.ChangeEndDate.Save"))
        {
            ShowMessage("شما دسترسی تغییر تاریخ ترخیص را ندارید.", true);
            return;
        }
        var encID = _selectedPatient.EncID;
        var result = _bll.ChangeEndDate(encID, _newEndDate, _AppDataState.Oper.OperPersID);
        _endDatePopupVisible = false;
        ShowMessage(result, result.Contains("نمی‌تواند") || result.StartsWith("خطا"));
        SearchKeepSelected(encID);
    }

    private bool PrepareSelectedReportData()
    {
        if (_selectedPatient == null) return false;

        // مطابق روال UcEncDis قبل از چاپ، صورتحساب باید محاسبه/به‌روزرسانی شود؛
        // اگر محاسبه خطا بدهد چاپ احتمالاً خالی خواهد بود، پس به کاربر پیام می‌دهیم.
        var result = _bll.Calculate(_selectedPatient.EncID, _AppDataState.Oper.OperPersID);
        if (result.StartsWith("خطا"))
        {
            ShowMessage(result, true);
            return false;
        }

        LoadDetails(_selectedPatient.EncID);
        return true;
    }

    protected async Task AsyncPrintBill()
    {
        if (_selectedPatient == null) return;

        LoadingPanelText = "در حال ایجاد گزارش ...";
        PanelVisible = true;
        await InvokeAsync(StateHasChanged);

        var canPrint = await Task.Run(() => PrepareSelectedReportData());
        if (canPrint)
            DoPrintBill();

        PanelVisible = false;
        if (canPrint)
            _reportPopupVisible = true;
    }

    private void DoPrintBill()
    {
        if (_selectedPatient == null) return;
        _reportHeader = "صورتحساب بیمار";
        _reportID = "100001";
        _reportVar1 = _selectedPatient.EncID.ToString();
        _reportConnstr = CSet.cnStringHIS;
    }

    protected void OpenPatientProfile()
    {
        if (_selectedPatient == null) return;
        _AppDataState.EncCur = new BLL.Models.Enc
        {
            EncID = _selectedPatient.EncID,
            PatientID = _selectedPatient.PatientID,
            FirstName = _selectedPatient.FirstName,
            LastName = _selectedPatient.LastName,
            FatherName = _selectedPatient.FatherName,
            NationalCode = _selectedPatient.NationalCode,
            Age = _selectedPatient.Age,
            Gender = _selectedPatient.Gender,
            GenderName = _selectedPatient.GenderName,
            Mobile = _selectedPatient.Mobile,
            StartDate = _selectedPatient.StartDate,
            EncType = (byte)_selectedPatient.EncType,
            ModID = _selectedPatient.ModID,
            DepID = _selectedPatient.DepID,
            DepName = _selectedPatient.DepName,
            EncStatus = (byte)_selectedPatient.EncStatus,
            EncStatusName = _selectedPatient.EncStatusName
        };
        _AppDataState.NotifyStateChanged();
        NavigationManager.NavigateTo("./EncCur");
    }

    protected void SearchTextChanged(ChangeEventArgs e) => _searchText = e.Value?.ToString() ?? "";

    protected void SearchKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter") Search();
    }

    protected void SelectDetailTab(int index) => _detailTabIndex = index;

    protected string PatientRowClass(DischargePatient p) => _selectedPatient?.EncID == p.EncID ? "table-primary" : "";

    private void SearchKeepSelected(int encID)
    {
        Search();
        var row = _patientList.FirstOrDefault(x => x.EncID == encID);
        if (row != null) SelectPatient(row);
    }

    private void ClearDetails()
    {
        _summary = new();
        _services = new();
        _cashList = new();
        _billDetails = new();
    }

    private void ClearMessage()
    {
        _messageVersion++;
        _message = "";
        _messageIsError = false;
    }

    private void ShowMessage(string message, bool isError)
    {
        _ = ShowMessageAsync(message, isError);
    }

    private async Task ShowMessageAsync(string message, bool isError)
    {
        var version = ++_messageVersion;
        _message = message;
        _messageIsError = isError;
        await InvokeAsync(StateHasChanged);
        await Task.Delay(5000);
        if (version != _messageVersion) return;
        _message = "";
        _messageIsError = false;
        await InvokeAsync(StateHasChanged);
    }

    protected record OptionItem(int Value, string Text);

    [Inject] protected NavigationManager NavigationManager { get; set; }
    [Inject] protected AppDataState _AppDataState { get; set; }
}
