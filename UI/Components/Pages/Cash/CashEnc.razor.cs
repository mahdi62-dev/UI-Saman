using System.Text.Json;
using API.APP;
using BLL.Models;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Pages.Cash;

public partial class CashEnc : ComponentBase
{
    private readonly BLL.Cash _bllCash = new();
    private readonly BLL.ADR _bllADR = new();
    private readonly BLL.CashReceiptTemplateSettingBLL _bllReceiptTemplate = new();
    private readonly SDate _sDate = new();

    protected string PageTitle = "/ صندوق بستری";
    protected string _date1 = "";
    protected string _date2 = "";
    protected string _searchText = "";
    protected string _message = "";
    protected bool _messageIsError;
    protected bool _showSettled;
    protected int _paymentMode = 0; // 0=همه، 1=بیماران/قبض‌ها، 2=ودیعه‌های در انتظار
    private int _messageVersion;

    protected List<CashEncPatient> _patientList = new();
    protected CashEncPatient? _selectedPatient;
    protected List<CashEncPage> _pageList = new();
    protected List<BLL.Models.Cash> _cashList = new();
    protected List<CashEncReceiptGroup> _receiptGroupList = new();
    protected BLL.Models.Cash _cash = new();
    protected BLL.Models.CashReceiptTemplateSetting _receiptTemplate = new();
    protected CashEncReceiptGroup? _selectedReceiptGroup;
    protected bool _receiptPopupVisible;

    protected List<ADR> AdrPayTypeList = new();
    protected List<ADR> AdrBankList = new();
    protected List<ADR> AdrPayGroupList = new();
    protected List<ADR> PaymentModeList = new()
    {
        new ADR { ID = 0, Name = "همه" },
        new ADR { ID = 1, Name = "بیماران و سوابق قبض" },
        new ADR { ID = 2, Name = "ودیعه‌های در انتظار" }
    };

    protected bool IsAllMode => _paymentMode == 0;
    protected bool IsDepositMode => _paymentMode == 2;
    protected bool IsRefundMode => _paymentMode == 3;
    protected bool IsDepositWorkMode => IsDepositMode || (IsAllMode && _selectedPatient?.DepositRequired == true && (_selectedPatient?.DepositRemainAmount ?? 0) > 0 && (_selectedPatient?.PageCount ?? 0) == 0);
    protected string SavePaymentButtonText => IsRefundMode ? "ثبت استرداد" : (IsDepositWorkMode ? "ثبت ودیعه" : "ثبت پرداخت");
    protected bool HasValidPaymentLookup => _cash.PayGroup > 0 && _cash.PayType > 0 && (_cash.Bank ?? 0) > 0;
    protected bool CanSaveCash => _selectedPatient != null
                                 && HasValidPaymentLookup
                                 && _cash.PayAmount > 0
                                 && Can(IsRefundMode ? "Cash.Enc.Refund.Save" : (IsDepositWorkMode ? "Cash.Enc.Deposit.Save" : "Cash.Enc.Save"))
                                 && (IsRefundMode ? _selectedPatient.RefundableAmount > 0 : (IsDepositWorkMode ? _selectedPatient.DepositRemainAmount > 0 : SelectedRemainAmount > 0));
    // مبالغ صندوق از دیتابیس/SP/Viewهای موجود خوانده می‌شود؛ محاسبه مالی در سورس انجام نمی‌دهیم.
    protected long SelectedRemainAmount => IsRefundMode
        ? (_selectedPatient?.RefundableAmount ?? 0)
        : (IsDepositWorkMode ? (_selectedPatient?.DepositRemainAmount ?? 0) : (_selectedPatient?.RemainAmount ?? 0));
    protected long TotalRemainAmount => IsDepositWorkMode || IsRefundMode ? 0 : (_selectedPatient?.RemainAmount ?? _pageList.Sum(x => x.RemainAmount));
    protected long TotalAmount => _selectedPatient?.TotalAmount ?? _pageList.Sum(x => x.TotalAmount);
    protected long TotalPayAmount => IsDepositWorkMode || IsRefundMode ? 0 : (_selectedPatient?.NetCashAmount ?? 0);
    protected long TotalDiscountAmount => _selectedPatient?.DiscountAmount ?? _pageList.Sum(x => x.DiscountAmount);
    protected long TotalPatientAmount => _selectedPatient?.PatientAmount ?? _pageList.Sum(x => x.PatientAmount);

    protected string SelectAllPagesTooltip => _selectedPatient == null
        ? "انتخاب همه برگه‌های مانده‌دار: ابتدا بیمار را انتخاب کنید"
        : (IsDepositWorkMode ? "انتخاب همه برگه‌های مانده‌دار: بیمار در حالت ودیعه است" : (IsRefundMode ? "انتخاب همه برگه‌های مانده‌دار: در حالت استرداد مجاز نیست" : "انتخاب همه برگه‌های مانده‌دار"));
    protected string ClearPagesTooltip => _selectedPatient == null
        ? "حذف انتخاب برگه‌ها: ابتدا بیمار را انتخاب کنید"
        : (IsDepositWorkMode ? "حذف انتخاب برگه‌ها: بیمار در حالت ودیعه است" : (IsRefundMode ? "حذف انتخاب برگه‌ها: در حالت استرداد مجاز نیست" : "حذف انتخاب برگه‌ها"));
    protected string SavePaymentTooltip
    {
        get
        {
            var title = IsRefundMode ? "ثبت استرداد" : (IsDepositWorkMode ? "ثبت ودیعه" : "ثبت پرداخت");
            if (_selectedPatient == null) return title + ": ابتدا بیمار را انتخاب کنید";
            if (!HasValidPaymentLookup) return title + ": گروه، نحوه پرداخت و بانک/صندوق را انتخاب کنید";
            if (_cash.PayAmount <= 0) return title + ": مبلغ معتبر نیست";
            if (IsRefundMode && _selectedPatient.RefundableAmount <= 0) return title + ": مبلغ قابل استرداد وجود ندارد";
            if (IsDepositWorkMode && _selectedPatient.DepositRemainAmount <= 0) return title + ": مانده ودیعه وجود ندارد";
            if (!IsDepositWorkMode && !IsRefundMode && SelectedRemainAmount <= 0) return title + ": مانده قابل دریافت وجود ندارد";
            return title;
        }
    }

    protected long EffectivePageRemain(CashEncPage page) => page?.RemainAmount ?? 0;

    protected string EffectivePageStatus(CashEncPage page) => EffectivePageRemain(page) <= 0 ? "تسویه" : "مانده‌دار";

    private IGrid GridPatients { get; set; }
    private IGrid GridPages { get; set; }
    private IGrid GridReceipts { get; set; }

    protected override void OnInitialized()
    {
        if (!Can("Page.CashEnc.View") && _AppDataState.Oper.OperPersID != 1)
        {
            ShowMessage("شما دسترسی مشاهده صندوق بستری را ندارید.", true);
            return;
        }

        _AppDataState.DS.ModID = 2;
        _AppDataState.DS.DepID = 0;
        _AppDataState.NotifyStateChanged();

        var today = _sDate.ShamsiDate().Substring(0, 10);
        _date2 = today;
        _date1 = today.Length >= 8 ? today.Substring(0, 8) + "01" : today;

        AdrPayTypeList = _bllADR.GetAdrList("PayType", null);
        AdrBankList = _bllADR.GetAdrList("Bank", "IsDisable=0");
        AdrPayGroupList = _bllADR.GetAdrList("PayGroup", "IsDisable=0");
        LoadReceiptTemplate();

        NewCash();
        Search();
    }

    protected bool Can(string permissionKey) => _AppDataState.HasPermission(permissionKey);

    protected void Search()
    {
        try
        {
            _selectedPatient = null;
            _pageList = new();
            _cashList = new();
            _patientList = IsAllMode
                ? _bllCash.CashEncAllPatientList(_date1, _date2, _searchText)
                : (IsRefundMode
                    ? _bllCash.CashEncRefundPatientList(_date1, _date2, _searchText, _showSettled)
                    : (IsDepositMode
                        ? _bllCash.CashEncDepositRequestList(_date1, _date2, _searchText, _showSettled)
                        : _bllCash.CashEncPatientList(_date1, _date2, _searchText, _showSettled)));
            if (_patientList.Count == 0) ShowMessage(IsAllMode ? "بیمار بستری/DayCare دارای برگه یا قبض برای نمایش یافت نشد." : (IsRefundMode ? "بیمار دارای مبلغ قابل استرداد یافت نشد." : (IsDepositMode ? "درخواست ودیعه‌ای برای نمایش یافت نشد." : "بیمار مانده‌دار بستری/DayCare برای نمایش یافت نشد.")), false);
            else ClearMessage();
        }
        catch (Exception ex)
        {
            _patientList = new();
            ShowMessage("خطا در خواندن لیست صندوق بستری: " + ex.Message, true);
        }
    }

    protected void SelectPatient(CashEncPatient patient)
    {
        _selectedPatient = patient;
        LoadSelectedPatientData();
    }

    private void LoadSelectedPatientData()
    {
        if (_selectedPatient == null) return;
        try
        {
            // قبل از نمایش جزئیات صندوق، Summary بیمار را با پروسیجر موجود دیتابیس تازه می‌کنیم؛
            // محاسبه‌ای در سورس انجام نمی‌شود.
            _bllCash.RecalculateEncBillSummary(_selectedPatient.EncID, _AppDataState.Oper.OperPersID);
            RefreshSelectedPatientFinancialSnapshot();
            _pageList = (IsDepositWorkMode || IsRefundMode) ? new List<CashEncPage>() : _bllCash.CashEncPageList(_selectedPatient.EncID);
            LoadDoctorDiscountSuggestions();
            _cashList = _bllCash.CashEncReceiptList(_selectedPatient.EncID);
            _receiptGroupList = _bllCash.CashEncReceiptGroupList(_selectedPatient.EncID);
            NewCash();
            _cash.PayAmount = SelectedRemainAmount;
            GridPages?.Reload();
            GridReceipts?.Reload();
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در خواندن برگه‌ها/قبض‌های بیمار: " + ex.Message, true);
        }
    }

    private void LoadDoctorDiscountSuggestions()
    {
        if (_selectedPatient == null || _pageList.Count == 0) return;

        try
        {
            var visit = new BLL.DrVisit().DrVisitCRUD(new BLL.Models.DrVisit
            {
                CRUD = 1,
                EncID = _selectedPatient.EncID
            });
            if (string.IsNullOrWhiteSpace(visit?.F1)) return;

            var visitInfo = JsonSerializer.Deserialize<VisitItem>(visit.F1);
            if (visitInfo == null) return;
            foreach (var page in _pageList)
                page.DiscountSuggestionCode = visitInfo.DiscountSuggestionCode ?? "";
        }
        catch (Exception ex)
        {
            // اختیاری است: پیشنهاد پزشک نباید مانع مشاهده یا دریافت وجه در صندوق شود.
            ShowMessage("پیشنهاد پزشک برای تخفیف بارگذاری نشد: " + ex.Message, true);
        }
    }

    private void RefreshSelectedPatientFinancialSnapshot()
    {
        if (_selectedPatient == null) return;
        try
        {
            var refreshed = IsAllMode
                ? _bllCash.CashEncAllPatientList(_date1, _date2, _selectedPatient.EncID.ToString()).FirstOrDefault(x => x.EncID == _selectedPatient.EncID)
                : (IsDepositMode
                    ? _bllCash.CashEncDepositRequestList(_date1, _date2, _selectedPatient.EncID.ToString(), true).FirstOrDefault(x => x.EncID == _selectedPatient.EncID)
                    : _bllCash.CashEncPatientList(_date1, _date2, _selectedPatient.EncID.ToString(), true).FirstOrDefault(x => x.EncID == _selectedPatient.EncID));
            if (refreshed != null)
                _selectedPatient = refreshed;
        }
        catch
        {
            // اگر Refresh Snapshot انجام نشد، همان انتخاب قبلی حفظ می‌شود.
        }
    }

    protected void TogglePage(CashEncPage row, bool value)
    {
        row.Selected = value;
        _cash.PayAmount = SelectedRemainAmount;
    }

    protected void SelectAllRemainPages()
    {
        foreach (var p in _pageList)
            p.Selected = p.RemainAmount > 0;
        _cash.PayAmount = SelectedRemainAmount;
    }

    protected void ClearPageSelection()
    {
        foreach (var p in _pageList)
            p.Selected = false;
        _cash.PayAmount = 0;
    }

    private void LoadReceiptTemplate()
    {
        try
        {
            _receiptTemplate = _bllReceiptTemplate.LoadDefault("CashEnc");
        }
        catch
        {
            _receiptTemplate = new BLL.Models.CashReceiptTemplateSetting
            {
                TemplateName = "قبض صندوق بستری",
                PaperSize = "Thermal80",
                WidthMm = 80,
                MarginTopMm = 2,
                MarginRightMm = 2,
                MarginBottomMm = 2,
                MarginLeftMm = 2,
                FontName = "Tahoma",
                FontSize = 11,
                ShowLogo = true,
                LogoPath = "images/logo-mini.png",
                LogoWidthMm = 16,
                CenterName = "سامان سلامت",
                FooterText = "با تشکر از مراجعه شما",
                ShowPageDetails = true,
                ShowOperatorName = true,
                ShowPrintDate = true,
                Copies = 1
            };
        }
    }

    protected string ReceiptStyle => $"width:{Math.Max(_receiptTemplate.WidthMm, 40)}mm;min-height:{(_receiptTemplate.HeightMm > 0 ? _receiptTemplate.HeightMm + "mm" : "auto")};font-family:{_receiptTemplate.FontName};font-size:{_receiptTemplate.FontSize}px;padding:{_receiptTemplate.MarginTopMm}mm {_receiptTemplate.MarginRightMm}mm {_receiptTemplate.MarginBottomMm}mm {_receiptTemplate.MarginLeftMm}mm;";

    protected string ReceiptPopupWidth => _receiptTemplate.PaperSize switch
    {
        "Thermal58" => "520px",
        "Thermal80" => "620px",
        "A5" => "82vw",
        "A4" => "94vw",
        _ => _receiptTemplate.WidthMm >= 140 ? "94vw" : "70vw"
    };

    protected string ReceiptPopupHeight => _receiptTemplate.PaperSize is "A5" or "A4" ? "92vh" : "78vh";

    protected string ReceiptPrintPageSize => _receiptTemplate.PaperSize switch
    {
        "Thermal58" => "58mm auto",
        "Thermal80" => "80mm auto",
        "A5" => "A5 portrait",
        "A4" => "A4 portrait",
        _ => $"{Math.Max(_receiptTemplate.WidthMm, 40)}mm {(_receiptTemplate.HeightMm > 0 ? _receiptTemplate.HeightMm + "mm" : "auto")}"
    };

    protected MarkupString ReceiptPrintStyleMarkup => new($"<style>@media print {{ @page {{ size: {ReceiptPrintPageSize}; margin: 0; }} body * {{ visibility:hidden; }} #cashEncReceiptPrint, #cashEncReceiptPrint * {{ visibility:visible; }} #cashEncReceiptPrint {{ position:absolute; top:0; right:0; left:0; width:{Math.Max(_receiptTemplate.WidthMm, 40)}mm; box-shadow:none; }} }}</style>");

    protected void NewCash()
    {
        _cash = new BLL.Models.Cash
        {
            CashDate = _sDate.ShamsiDate(),
            PayType = 0,
            PayGroup = IsDepositWorkMode ? GetDefaultDepositPayGroupID() : 0,
            Bank = 0,
            PayAmount = SelectedRemainAmount,
            Note = IsRefundMode ? "استرداد/عودت وجه به بیمار" : (IsDepositWorkMode ? "دریافت ودیعه بستری/DayCare" : "دریافت صندوق بستری")
        };
    }

    private int GetDefaultDepositPayGroupID()
    {
        // فقط برای روال ودیعه، گروه پرداخت به صورت پیش‌فرض روی گزینه‌ای با عنوان «ودیعه» قرار می‌گیرد.
        // اگر چنین گزینه‌ای در ADR/PayGroup تعریف نشده باشد، مقدار صفر می‌ماند تا کاربر خودش انتخاب کند.
        return AdrPayGroupList
                   .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x.Name) && x.Name.Contains("ودیعه", StringComparison.OrdinalIgnoreCase))
                   ?.ID ?? 0;
    }

    protected void SavePayment()
    {
        if (_selectedPatient == null)
        {
            ShowMessage("ابتدا بیمار را انتخاب کنید.", true);
            return;
        }
        if (!HasValidPaymentLookup)
        {
            ShowMessage("قبل از ثبت، انتخاب گروه پرداخت، نحوه پرداخت و بانک/صندوق الزامی است.", true);
            return;
        }
        if (!Can(IsRefundMode ? "Cash.Enc.Refund.Save" : (IsDepositWorkMode ? "Cash.Enc.Deposit.Save" : "Cash.Enc.Save")))
        {
            ShowMessage(IsRefundMode ? "شما دسترسی ثبت استرداد/عودت وجه را ندارید." : (IsDepositWorkMode ? "شما دسترسی ثبت ودیعه را ندارید." : "شما دسترسی ثبت پرداخت صندوق بستری را ندارید."), true);
            return;
        }
        if (!CanSaveCash)
        {
            ShowMessage(IsRefundMode ? "مبلغ قابل استرداد/عودت برای بیمار انتخاب‌شده وجود ندارد یا مبلغ معتبر نیست." : (IsDepositWorkMode ? "ودیعه مانده‌دار برای ثبت انتخاب نشده است یا مبلغ معتبر نیست." : "برگه مانده‌دار انتخاب نشده است یا مبلغ معتبر نیست."), true);
            return;
        }
        if (_cash.PayAmount <= 0)
        {
            ShowMessage("مبلغ پرداخت معتبر نیست.", true);
            return;
        }
        if (_cash.PayAmount > SelectedRemainAmount)
        {
            ShowMessage(IsDepositWorkMode ? $"مبلغ پرداخت از مانده ودیعه بیشتر است. مانده ودیعه: {SelectedRemainAmount:N0}" : $"مبلغ پرداخت از مانده برگه‌های انتخاب‌شده بیشتر است. مانده انتخاب‌شده: {SelectedRemainAmount:N0}", true);
            return;
        }

        try
        {
            var encID = _selectedPatient.EncID;
            var oldGroupIDs = _receiptGroupList.Select(x => x.CashGroupID).ToHashSet();
            var ids = (IsDepositWorkMode || IsRefundMode) ? new List<int>() : _pageList.Where(x => x.Selected && x.RemainAmount > 0).Select(x => x.PageID).ToList();
            var result = IsRefundMode
                ? _bllCash.CashEncRefundSave(encID, _cash, _AppDataState.Oper.OperPersID)
                : (IsDepositWorkMode
                    ? _bllCash.CashEncDepositSave(encID, _cash, _AppDataState.Oper.OperPersID)
                    : _bllCash.CashEncPaymentSave(encID, ids, _cash, _AppDataState.Oper.OperPersID));
            var isSuccess = IsSuccessfulSaveResult(result);
            ShowMessage(result, !isSuccess);
            if (!isSuccess) return;

            LoadSelectedPatientData();
            SearchKeepSelected(encID);

            // بعد از ثبت موفق، قبض جدید را مستقیم برای پیش‌نمایش چاپ باز می‌کنیم.
            // اگر چند قبض جدا ایجاد شده باشد، جدیدترین قبض باز می‌شود و بقیه تا قبل از چاپ از ستون چاپ قابل دسترسی هستند.
            var newReceipt = _receiptGroupList
                .Where(x => !oldGroupIDs.Contains(x.CashGroupID))
                .OrderByDescending(x => x.CashID)
                .FirstOrDefault();

            if (newReceipt != null)
            {
                _selectedReceiptGroup = newReceipt;
                _receiptPopupVisible = true;
            }
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در ذخیره پرداخت صندوق بستری: " + ex.Message, true);
        }
    }

    private void SearchKeepSelected(int encID)
    {
        var oldSearch = _searchText;
        _patientList = IsAllMode
            ? _bllCash.CashEncAllPatientList(_date1, _date2, oldSearch)
            : (IsRefundMode
                ? _bllCash.CashEncRefundPatientList(_date1, _date2, oldSearch, _showSettled)
                : (IsDepositMode
                    ? _bllCash.CashEncDepositRequestList(_date1, _date2, oldSearch, _showSettled)
                    : _bllCash.CashEncPatientList(_date1, _date2, oldSearch, _showSettled)));
        var p = _patientList.FirstOrDefault(x => x.EncID == encID);
        if (p != null) SelectPatient(p);
    }

    private static bool IsSuccessfulSaveResult(string? result)
    {
        if (string.IsNullOrWhiteSpace(result)) return false;
        if (result.Contains("خطا")
            || result.Contains("نامعتبر")
            || result.Contains("بیشتر")
            || result.Contains("الزامی")
            || result.Contains("انتخاب نشده")
            || result.Contains("وجود ندارد")
            || result.Contains("دسترسی ندارید")
            || result.Contains("ثبت نشد")
            || result.Contains("باقی‌مانده"))
            return false;

        return result.Contains("موفقیت")
               || result.Contains("ثبت شد")
               || result.Contains("ثبت/تایید شد")
               || result.Contains("تأیید شد")
               || result.Contains("تایید شد");
    }

    protected void ShowSettledChanged(bool value)
    {
        _showSettled = value;
        Search();
    }

    protected void PaymentModeChanged(int mode)
    {
        if (mode != 0 && mode != 1 && mode != 2) mode = 0;
        _paymentMode = mode;
        _selectedPatient = null;
        _pageList = new();
        _cashList = new();
        _receiptGroupList = new();
        NewCash();
        Search();
    }

    protected void ShowReceiptPrint(CashEncReceiptGroup receipt)
    {
        if (receipt == null) return;
        if (receipt.PrintCount > 0 && _AppDataState.Oper.OperPersID != 1)
        {
            ShowMessage("این قبض قبلاً چاپ شده است؛ چاپ مجدد فقط برای Admin مجاز است.", true);
            return;
        }

        _selectedReceiptGroup = receipt;
        _receiptPopupVisible = true;
    }

    protected async Task PrintSelectedReceipt()
    {
        if (_selectedReceiptGroup == null) return;
        var result = _bllCash.CashEncRegisterPrint(_selectedReceiptGroup.CashGroupID, _AppDataState.Oper.OperPersID, _AppDataState.Oper.OperPersID == 1);
        if (!string.IsNullOrWhiteSpace(result))
        {
            ShowMessage(result, true);
            return;
        }

        if (_selectedPatient != null)
        {
            _receiptGroupList = _bllCash.CashEncReceiptGroupList(_selectedPatient.EncID);
            var updated = _receiptGroupList.FirstOrDefault(x => x.CashGroupID == _selectedReceiptGroup.CashGroupID);
            if (updated != null) _selectedReceiptGroup = updated;
        }

        await JSRuntime.InvokeVoidAsync("window.print");
    }

    protected void CloseReceiptPopup()
    {
        _receiptPopupVisible = false;
    }

    protected string ReceiptPrintTitle(CashEncReceiptGroup receipt)
    {
        if (receipt == null) return "چاپ قبض";
        return receipt.PrintCount > 0 ? "چاپ مجدد قبض" : "چاپ قبض";
    }

    protected bool CanPrintReceipt(CashEncReceiptGroup? receipt) => receipt != null && (receipt.PrintCount == 0 || _AppDataState.Oper.OperPersID == 1);

    protected bool CanShowReceiptPrintButton(CashEncReceiptGroup? receipt) => receipt != null && (receipt.PrintCount == 0 || _AppDataState.Oper.OperPersID == 1);

    protected bool CanEditReceiptRows => _AppDataState.Oper.OperPersID == 1 || Can("Cash.Enc.Receipt.Edit");

    protected bool CanEditReceiptAmount(CashEncReceiptGroup row) => CanEditReceiptRows && row != null && row.PageCount <= 1;

    protected void SaveReceiptRow(CashEncReceiptGroup row)
    {
        if (row == null || !CanEditReceiptRows) return;
        try
        {
            var result = _bllCash.CashEncReceiptGroupUpdate(row, _AppDataState.Oper.OperPersID, _AppDataState.Oper.OperPersID == 1 || Can("Cash.Enc.Receipt.Edit"));
            var isSuccess = IsSuccessfulSaveResult(result);
            ShowMessage(result, !isSuccess);
            if (_selectedPatient != null)
            {
                _receiptGroupList = _bllCash.CashEncReceiptGroupList(_selectedPatient.EncID);
                if (!IsDepositWorkMode && !IsRefundMode)
                    _pageList = _bllCash.CashEncPageList(_selectedPatient.EncID);
                GridPages?.Reload();
                GridReceipts?.Reload();
            }
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در ویرایش قبض صندوق بستری/DayCare: " + ex.Message, true);
        }
    }

    protected void SearchTextChanged(ChangeEventArgs e) => _searchText = e.Value?.ToString() ?? "";

    protected void SearchKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter") Search();
    }

    protected string PatientRowClass(CashEncPatient p) => _selectedPatient?.EncID == p.EncID ? "table-primary" : "";

    protected string PageRowClass(CashEncPage p) => p.Selected ? "table-primary" : (p.RemainAmount <= 0 ? "table-success-subtle" : "");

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

    [Inject] protected AppDataState _AppDataState { get; set; }
    [Inject] protected IJSRuntime JSRuntime { get; set; }
}
