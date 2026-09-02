using BLL.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using UI.APK;

namespace UI.Components.Pages.Inpatient;

public partial class DayCare : ComponentBase
{
    private const int DayCareModID = 7;
    private const int DayCareDepID = 7;

    private readonly BLL.DayCareDashboard _bll = new();
    private readonly BLL.InpatientBedSetting _bedSettingBll = new();
    private readonly BLL.EncTeamBLL _bllEncTeam = new();
    private readonly BLL.Personnel _bllPersonnel = new();

    protected List<InpatientWardPatient> _waitingList = new();
    protected List<InpatientWardPatient> _admittedList = new();
    protected InpatientWardPatient? _selectedWaiting;
    protected InpatientWardPatient? _selectedAdmitted;

    protected List<InpWard> _wardList = new();
    protected List<InpRoom> _roomList = new();
    protected List<InpBed> _bedList = new();
    protected List<BLL.Models.Personnel> _nurseList = new();
    protected BLL.Models.EncTeam _encTeam = new();
    protected bool _nurseTeamPopupVisible;
    protected bool _dischargePopupVisible;

    protected string _searchText = "";
    protected string _message = "";
    protected bool _messageIsError;
    private int _messageVersion;
    protected bool _admitPopupVisible;
    protected int _admitWardID;
    protected int _admitRoomID;
    protected int _admitBedID;

    private bool IsDayCareWard(InpWard ward)
    {
        if (ward == null || !ward.IsActive) return false;
        if (ward.DepID == DayCareDepID) return true;
        if (ward.WardType == 10) return true; // ADR: InpatientWardType = مراقبت روزانه / Day Care

        var name = (ward.WardName ?? string.Empty).Trim();
        return name.Contains("Day", StringComparison.OrdinalIgnoreCase)
               || name.Contains("Care", StringComparison.OrdinalIgnoreCase)
               || name.Contains("دی", StringComparison.OrdinalIgnoreCase)
               || name.Contains("روزانه", StringComparison.OrdinalIgnoreCase)
               || name.Contains("مراقبت", StringComparison.OrdinalIgnoreCase);
    }

    protected IEnumerable<InpWard> ActiveDayCareWardList => _wardList
        .Where(IsDayCareWard)
        .OrderBy(x => x.SortID).ThenBy(x => x.WardName);

    protected IEnumerable<InpRoom> FilteredRoomList => _roomList
        .Where(x => x.IsActive && (_admitWardID <= 0 || x.WardID == _admitWardID))
        .OrderBy(x => x.SortID).ThenBy(x => x.RoomNo);

    protected IEnumerable<InpBed> FilteredFreeBedList => _bedList
        .Where(x => x.IsActive && x.BedStatus == 0 && (_admitRoomID <= 0 || x.RoomID == _admitRoomID))
        .OrderBy(x => x.SortID).ThenBy(x => x.BedNo);

    protected int FreeDayCareBeds => _bedList.Count(x => x.IsActive && x.BedStatus == 0 && ActiveDayCareWardList.Any(w => w.WardID == x.WardID));
    protected int OccupiedDayCareBeds => _bedList.Count(x => x.IsActive && x.BedStatus == 1 && ActiveDayCareWardList.Any(w => w.WardID == x.WardID));

    protected bool Can(string permissionKey) => _AppDataState.HasPermission(permissionKey);
    protected bool CanSaveNurseTeam => _selectedAdmitted != null
                                      && Can("DayCare.NurseTeam.Save")
                                      && _selectedAdmitted.EncStatus <= 2;
    protected bool CanSendToDischarge => _selectedAdmitted != null
                                         && Can("DayCare.Discharge.Save")
                                         && _selectedAdmitted.EncStatus < 3;

    protected override void OnInitialized()
    {
        _AppDataState.DS.ModID = DayCareModID;
        _AppDataState.DS.DepID = DayCareDepID;
        _AppDataState.NotifyStateChanged();
        LoadNurses();
        LoadBedDefinitions();
        LoadData();
    }

    protected void LoadData()
    {
        try
        {
            _waitingList = _bll.GetWaitingList(DayCareDepID, _searchText)
                .Where(x => _AppDataState.HasEncDepAccess(DayCareDepID))
                .ToList();
            _admittedList = _bll.GetAdmittedList(DayCareDepID, _searchText)
                .Where(x => _AppDataState.HasEncDepAccess(DayCareDepID))
                .ToList();
            LoadBedDefinitions();
            if (_wardList.Count == 0)
                ShowMessage("برای DayCare هنوز بخش/اتاق/تخت فعال تعریف نشده است. در تنظیمات تخت، بخش مراقبت روزانه را با DepID=7 یا WardType=DayCare تعریف کنید.", true);
            else
                ClearMessage();
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در بارگذاری DayCare: " + ex.Message, true);
        }
    }

    protected void OpenNewAdmission()
    {
        _AppDataState.DS.ModID = DayCareModID;
        _AppDataState.DS.DepID = DayCareDepID;
        _AppDataState.EncState = new EncState();
        _AppDataState.EncCur = new BLL.Models.Enc();
        _AppDataState.NotifyStateChanged();
        NavigationManager.NavigateTo("./EncDayCare");
    }

    protected void SelectWaiting(InpatientWardPatient patient)
    {
        _selectedWaiting = patient;
        _selectedAdmitted = null;
    }

    protected void SelectAdmitted(InpatientWardPatient patient)
    {
        _selectedAdmitted = patient;
        _selectedWaiting = null;
    }

    protected void ShowAdmitPopup()
    {
        if (_selectedWaiting == null)
        {
            ShowMessage("ابتدا بیمار لیست انتظار را انتخاب کنید.", true);
            return;
        }

        _admitWardID = ActiveDayCareWardList.FirstOrDefault()?.WardID ?? 0;
        _admitRoomID = FilteredRoomList.FirstOrDefault()?.RoomID ?? 0;
        _admitBedID = FilteredFreeBedList.FirstOrDefault()?.BedID ?? 0;
        _admitPopupVisible = true;
    }

    protected void CloseAdmitPopup()
    {
        _admitPopupVisible = false;
    }

    protected void OnWardChanged(int value)
    {
        _admitWardID = value;
        _admitRoomID = 0;
        _admitBedID = 0;
    }

    protected void OnRoomChanged(int value)
    {
        _admitRoomID = value;
        _admitBedID = 0;
    }

    protected void OnBedChanged(int value)
    {
        _admitBedID = value;
    }

    protected void AdmitSelectedToBed()
    {
        if (_selectedWaiting == null)
        {
            ShowMessage("بیمار انتخاب نشده است.", true);
            return;
        }

        if (_admitWardID <= 0 || _admitRoomID <= 0 || _admitBedID <= 0)
        {
            ShowMessage("بخش، اتاق و تخت/صندلی DayCare را انتخاب کنید.", true);
            return;
        }

        try
        {
            var result = _bll.AdmitToBed(_selectedWaiting.EncID, _admitWardID, _admitRoomID, _admitBedID, _AppDataState.Oper.OperPersID);
            _admitPopupVisible = false;
            _selectedWaiting = null;
            ShowMessage(result, false);
            LoadData();
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در پذیرش بخش DayCare: " + ex.Message, true);
        }
    }

    protected void ShowDischargePopup()
    {
        if (_selectedAdmitted == null)
        {
            ShowMessage("ابتدا بیمار پذیرش‌شده را انتخاب کنید.", true);
            return;
        }

        _dischargePopupVisible = true;
    }

    protected void CloseDischargePopup()
    {
        _dischargePopupVisible = false;
    }

    protected void SendSelectedToDischargeQueue()
    {
        if (_selectedAdmitted == null)
        {
            ShowMessage("بیمار انتخاب نشده است.", true);
            return;
        }

        if (!CanSendToDischarge)
        {
            ShowMessage("برای ارسال بیمار به صف ترخیص دسترسی ندارید یا وضعیت بیمار اجازه این عملیات را نمی‌دهد.", true);
            return;
        }

        try
        {
            var result = _bll.SendToDischargeQueue(_selectedAdmitted.EncID, _AppDataState.Oper.OperPersID);
            _dischargePopupVisible = false;
            _selectedAdmitted = null;
            ShowMessage(result, false);
            LoadData();
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در ارسال بیمار به صف ترخیص: " + ex.Message, true);
        }
    }

    protected string ServiceBadgeTitle(InpatientWardPatient p)
    {
        var last = string.IsNullOrWhiteSpace(p.LastServiceName) ? "ثبت نشده" : p.LastServiceName;
        var date = string.IsNullOrWhiteSpace(p.LastServiceDate) ? "-" : p.LastServiceDate;
        return $"تعداد خدمات: {p.ServiceRegCount}\nآخرین خدمت: {last}\nتاریخ آخرین خدمت: {date}\nجمع مبلغ خدمات/برگه‌ها: {p.PageTotalAmount:N0}";
    }

    protected string CashBadgeTitle(InpatientWardPatient p)
    {
        var payType = string.IsNullOrWhiteSpace(p.LastCashPayTypeName) ? "-" : p.LastCashPayTypeName;
        var date = string.IsNullOrWhiteSpace(p.LastCashDate) ? "-" : p.LastCashDate;
        return $"تعداد قبض‌ها: {p.CashCount}\nجمع پرداختی: {p.CashAmount:N0}\nآخرین پرداخت: {p.LastCashAmount:N0}\nنحوه آخرین پرداخت: {payType}\nتاریخ آخرین پرداخت: {date}";
    }

    protected string NurseBadgeTitle(InpatientWardPatient p)
    {
        var day = string.IsNullOrWhiteSpace(p.NurseDayName) ? "ثبت نشده" : p.NurseDayName;
        var evening = string.IsNullOrWhiteSpace(p.NurseEveningName) ? "ثبت نشده" : p.NurseEveningName;
        var night = string.IsNullOrWhiteSpace(p.NurseNightName) ? "ثبت نشده" : p.NurseNightName;
        return $"وضعیت ثبت پرستاران شیفت: {p.NurseTeamStatus}\nتعداد ثبت‌شده: {p.NurseTeamCount} از 3\nروز: {day}\nعصر: {evening}\nشب: {night}";
    }

    protected string RemainBadgeTitle(InpatientWardPatient p)
        => $"خلاصه مالی\nجمع کل: {p.PageTotalAmount:N0}\nپرداخت‌شده: {p.CashAmount:N0}\nتخفیف: {p.DiscountAmount:N0}\nمانده مالی برگه‌ها: {p.PageRemainAmount:N0}";

    protected void ShowNurseTeamPopup()
    {
        if (_selectedAdmitted == null)
        {
            ShowMessage("ابتدا بیمار پذیرش‌شده را انتخاب کنید.", true);
            return;
        }

        try
        {
            _encTeam = _bllEncTeam.Load(_selectedAdmitted.EncID);
            _encTeam.EncID = _selectedAdmitted.EncID;
            _nurseTeamPopupVisible = true;
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در خواندن تیم پرستاری: " + ex.Message, true);
        }
    }

    protected void SaveNurseTeam()
    {
        if (_selectedAdmitted == null || _encTeam.EncID <= 0)
        {
            ShowMessage("بیمار انتخاب نشده است.", true);
            return;
        }

        if (!CanSaveNurseTeam)
        {
            ShowMessage("برای ذخیره تیم پرستاری دسترسی ندارید یا وضعیت بیمار اجازه ویرایش نمی‌دهد.", true);
            return;
        }

        try
        {
            _bllEncTeam.SaveNurseTeam(_encTeam.EncID, _encTeam.NurseDay, _encTeam.NurseEvening, _encTeam.NurseNight, _AppDataState.Oper.OperPersID);
            var nurseCount = new[] { _encTeam.NurseDay, _encTeam.NurseEvening, _encTeam.NurseNight }.Count(x => x > 0);
            var nurseDayName = _nurseList.FirstOrDefault(x => x.PersID == _encTeam.NurseDay)?.Name ?? "";
            var nurseEveningName = _nurseList.FirstOrDefault(x => x.PersID == _encTeam.NurseEvening)?.Name ?? "";
            var nurseNightName = _nurseList.FirstOrDefault(x => x.PersID == _encTeam.NurseNight)?.Name ?? "";

            if (_selectedAdmitted != null)
            {
                _selectedAdmitted.NurseTeamCount = nurseCount;
                _selectedAdmitted.NurseTeamStatus = nurseCount >= 3 ? "کامل" : (nurseCount > 0 ? "ناقص" : "ثبت نشده");
                _selectedAdmitted.NurseDayName = nurseDayName;
                _selectedAdmitted.NurseEveningName = nurseEveningName;
                _selectedAdmitted.NurseNightName = nurseNightName;
            }
            var row = _admittedList.FirstOrDefault(x => x.EncID == _encTeam.EncID);
            if (row != null)
            {
                row.NurseTeamCount = nurseCount;
                row.NurseTeamStatus = nurseCount >= 3 ? "کامل" : (nurseCount > 0 ? "ناقص" : "ثبت نشده");
                row.NurseDayName = nurseDayName;
                row.NurseEveningName = nurseEveningName;
                row.NurseNightName = nurseNightName;
            }
            _nurseTeamPopupVisible = false;
            ShowMessage("تیم پرستاری بیمار با موفقیت ذخیره شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در ذخیره تیم پرستاری: " + ex.Message, true);
        }
    }

    protected void CloseNurseTeamPopup()
    {
        _nurseTeamPopupVisible = false;
    }

    protected void OpenHistoryPage()
    {
        _AppDataState.DS.ModID = DayCareModID;
        _AppDataState.DS.DepID = DayCareDepID;
        _AppDataState.NotifyStateChanged();
        NavigationManager.NavigateTo("./DayCareHistory");
    }

    protected void OpenServicePage()
    {
        if (_selectedAdmitted == null)
        {
            ShowMessage("ابتدا بیمار پذیرش‌شده را انتخاب کنید.", true);
            return;
        }

        SetSelectedPatientContext(_selectedAdmitted);
        _AppDataState.PageCur = new BLL.Models.Page();
        NavigationManager.NavigateTo("./Page");
    }

    protected void OpenPatientProfile()
    {
        var patient = _selectedAdmitted ?? _selectedWaiting;
        if (patient == null)
        {
            ShowMessage("ابتدا بیمار را انتخاب کنید.", true);
            return;
        }

        SetSelectedPatientContext(patient);
        NavigationManager.NavigateTo("./EncCur");
    }

    protected void SearchChanged(ChangeEventArgs e)
    {
        _searchText = e.Value?.ToString() ?? "";
        LoadData();
    }

    private void LoadNurses()
    {
        try
        {
            _nurseList = _bllPersonnel.GetPersList("PersType = 4 AND IsDisable = 0", "Name");
        }
        catch
        {
            _nurseList = new List<BLL.Models.Personnel>();
        }
    }

    private void LoadBedDefinitions()
    {
        try
        {
            var allWards = _bedSettingBll.WardCRUD(new InpWard { CRUD = 1 });
            _wardList = allWards.Where(IsDayCareWard).ToList();

            // اگر در تنظیمات، نوع/بخش DayCare روی Ward ثبت نشده باشد، برای اینکه کاربر بتواند همان داده تعریف‌شده را ببیند
            // همه بخش‌های فعال را به عنوان fallback نشان می‌دهیم؛ بعد از انتخاب و ذخیره، بهتر است WardType=DayCare یا DepID=7 اصلاح شود.
            if (_wardList.Count == 0)
                _wardList = allWards.Where(w => w.IsActive).ToList();

            var wardIds = _wardList.Select(w => w.WardID).ToHashSet();
            _roomList = _bedSettingBll.RoomCRUD(new InpRoom { CRUD = 1 })
                .Where(r => wardIds.Contains(r.WardID))
                .ToList();
            var roomIds = _roomList.Select(r => r.RoomID).ToHashSet();
            _bedList = _bedSettingBll.BedCRUD(new InpBed { CRUD = 1 })
                .Where(b => roomIds.Contains(b.RoomID))
                .ToList();
        }
        catch
        {
            _wardList = new();
            _roomList = new();
            _bedList = new();
        }
    }

    private void SetSelectedPatientContext(InpatientWardPatient patient)
    {
        _AppDataState.DS.ModID = DayCareModID;
        _AppDataState.DS.DepID = DayCareDepID;
        _AppDataState.EncCur = new BLL.Models.Enc
        {
            EncID = patient.EncID,
            PatientID = patient.PatientID,
            FirstName = patient.FirstName,
            LastName = patient.LastName,
            FatherName = patient.FatherName,
            NationalCode = patient.NationalCode,
            Age = patient.Age,
            Gender = patient.Gender,
            GenderName = patient.GenderName,
            Mobile = patient.Mobile,
            StartDate = patient.StartDate,
            EncType = 1,
            ModID = DayCareModID,
            DepID = DayCareDepID,
            DepName = string.IsNullOrWhiteSpace(patient.WardName) ? "مراقبت روزانه" : patient.WardName,
            EncStatus = patient.EncStatus,
            EncStatusName = patient.EncStatusName
        };
        _AppDataState.NotifyStateChanged();
    }

    protected string WaitingRowClass(InpatientWardPatient p) => _selectedWaiting?.EncID == p.EncID ? "table-primary" : "";

    protected string AdmittedRowClass(InpatientWardPatient p) => _selectedAdmitted?.EncID == p.EncID ? "table-primary" : "";


    protected string ServiceBadgeClass(InpatientWardPatient p) => p.ServiceRegCount > 0 ? "bg-success" : "bg-secondary";

    protected string CashBadgeClass(InpatientWardPatient p) => p.CashCount > 0 ? "bg-success" : "bg-secondary";

    protected string RemainBadgeClass(InpatientWardPatient p) => p.PageRemainAmount > 0 ? "bg-danger" : "bg-success";

    protected string NurseTeamBadgeClass(InpatientWardPatient p) => p.NurseTeamCount >= 3 ? "bg-success" : (p.NurseTeamCount > 0 ? "bg-warning text-dark" : "bg-secondary");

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

    [Inject] protected NavigationManager NavigationManager { get; set; }
    [Inject] protected AppDataState _AppDataState { get; set; }
}
