using BLL.Models;
using Microsoft.AspNetCore.Components;
using UI.APK;

namespace UI.Components.Pages.Inpatient;

public partial class InpatientWard : ComponentBase
{
    private readonly BLL.InpatientWardDashboard _bll = new();
    private readonly BLL.EncToolbarAccessBLL _toolbarAccessBll = new();

    protected List<InpatientWardSummary> _summaryList = new();
    protected List<InpatientWardPatient> _patientList = new();
    protected InpatientWardSummary? _selectedWard;
    protected InpatientWardPatient? _selectedPatient;

    protected string _searchText = "";
    protected string _wardSearchText = "";
    protected string _message = "";
    protected bool _messageIsError;
    protected bool _showOnlyRiskPatients;

    protected int TotalPatients => _patientList.Count;
    protected int TotalFreeBeds => _summaryList.Sum(x => x.FreeBedCount);
    protected int TotalOccupiedBeds => _summaryList.Sum(x => x.OccupiedBedCount);
    protected int TotalBlockedBeds => _summaryList.Sum(x => x.BlockedBedCount);
    protected decimal TotalOccupancy => _summaryList.Sum(x => x.BedCount) == 0
        ? 0
        : Math.Round((decimal)TotalOccupiedBeds * 100 / _summaryList.Sum(x => x.BedCount), 2);

    private readonly BLL.EncInpatient _bllEncInpatient = new();

    protected bool CanWardToolbar(string permissionKey)
    {
        if (!_AppDataState.HasPermission(permissionKey)) return false;

        try
        {
            var depID = _selectedWard?.DepID ?? _AppDataState.DS.DepID;
            return _toolbarAccessBll.IsAllowed(8, depID, permissionKey);
        }
        catch
        {
            return true;
        }
    }

    protected bool CanClinicalOperations => _selectedPatient != null && _selectedPatient.EncStatus >= 23 && _selectedPatient.EncStatus is not 27 and not 28 and not 5;

    protected IEnumerable<InpatientWardSummary> FilteredSummaryList => string.IsNullOrWhiteSpace(_wardSearchText)
        ? _summaryList
        : _summaryList.Where(x =>
            (!string.IsNullOrWhiteSpace(x.WardName) && x.WardName.Contains(_wardSearchText, StringComparison.OrdinalIgnoreCase)) ||
            x.WardID.ToString().Contains(_wardSearchText));

    protected IEnumerable<InpatientWardPatient> FilteredPatients => _showOnlyRiskPatients
        ? _patientList.Where(x => x.IsolationRequired || x.FallRisk || x.PressureUlcerRisk || x.InfectionRisk)
        : _patientList;

    protected override void OnInitialized()
    {
        _AppDataState.DS.ModID = 8;
        _AppDataState.NotifyStateChanged();
        LoadData();
    }

    protected void LoadData()
    {
        try
        {
            var allSummary = _bll.GetSummary();
            _summaryList = allSummary
                .Where(w => _AppDataState.HasEncDepAccess(w.DepID))
                .ToList();

            var wardID = _selectedWard?.WardID ?? 0;
            // وقتی بخش مشخص انتخاب شده، فقط با WardID فیلتر می‌کنیم.
            // فیلتر همزمان DepID ممکن است به خاطر داده‌های قدیمی/اتصال ناقص Ward.DepID باعث خالی شدن لیست بیمار شود.
            var depID = wardID > 0 ? 0 : (_selectedWard?.DepID ?? 0);

            var patients = _bll.GetPatients(wardID, depID, _searchText);
            _patientList = patients
                .Where(p => _AppDataState.HasEncDepAccess(p.WardDepID))
                .ToList();

            _message = "";
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در بارگذاری بخش بستری: " + ex.Message, true);
        }
    }

    protected void SelectWard(InpatientWardSummary? ward)
    {
        _selectedWard = ward;
        _selectedPatient = null;

        // وقتی کاربر روی بخش کلیک می‌کند، انتظار دارد همه بیماران همان بخش را ببیند.
        // اگر قبلاً فیلتر «بیماران ریسکی» فعال مانده باشد، ممکن است بیمارهای عادی مخفی شوند.
        _showOnlyRiskPatients = false;

        _AppDataState.DS.DepID = ward?.DepID ?? 0;
        _AppDataState.NotifyStateChanged();
        LoadData();
    }

    protected void SelectPatient(InpatientWardPatient patient)
    {
        _selectedPatient = patient;
    }

    protected void WardSearchChanged(ChangeEventArgs e)
    {
        _wardSearchText = e.Value?.ToString() ?? "";
    }

    protected void SearchChanged(ChangeEventArgs e)
    {
        _searchText = e.Value?.ToString() ?? "";
        LoadData();
    }

    protected void ToggleRiskPatients()
    {
        _showOnlyRiskPatients = !_showOnlyRiskPatients;
    }

    protected void FinalizeAdmission()
    {
        if (_selectedPatient == null)
        {
            ShowMessage("ابتدا بیمار مورد نظر را انتخاب کنید.", true);
            return;
        }

        try
        {
            var result = _bllEncInpatient.FinalizeAdmission(_selectedPatient.EncID, _AppDataState.Oper.OperPersID);
            ShowMessage(result, false);
            LoadData();
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, true);
        }
    }

    protected void OpenServicePage()
    {
        if (_selectedPatient == null)
        {
            ShowMessage("ابتدا بیمار مورد نظر را انتخاب کنید.", true);
            return;
        }
        if (!CanClinicalOperations)
        {
            ShowMessage("بیمار هنوز پذیرش نهایی بستری نشده است؛ عملیات بالینی بعد از پذیرش نهایی مجاز است.", true);
            return;
        }

        SetSelectedPatientContext();
        NavigationManager.NavigateTo("./Page");
    }

    protected void OpenDrugPage()
    {
        if (_selectedPatient == null)
        {
            ShowMessage("ابتدا بیمار مورد نظر را انتخاب کنید.", true);
            return;
        }
        if (!CanClinicalOperations)
        {
            ShowMessage("بیمار هنوز پذیرش نهایی بستری نشده است؛ دارو و لوازم بعد از پذیرش نهایی مجاز است.", true);
            return;
        }

        SetSelectedPatientContext();
        NavigationManager.NavigateTo("./Drug");
    }

    protected void OpenPatientProfile()
    {
        if (_selectedPatient == null)
        {
            ShowMessage("ابتدا بیمار مورد نظر را انتخاب کنید.", true);
            return;
        }

        SetSelectedPatientContext();
        NavigationManager.NavigateTo("./EncCur");
    }

    protected void ShowComingSoon(string actionName)
    {
        if (_selectedPatient == null)
        {
            ShowMessage("ابتدا بیمار مورد نظر را انتخاب کنید.", true);
            return;
        }

        ShowMessage($"عملیات «{actionName}» در فاز بعدی تکمیل می‌شود.", false);
    }

    private void SetSelectedPatientContext()
    {
        if (_selectedPatient == null) return;

        _AppDataState.DS.ModID = 8;
        _AppDataState.DS.DepID = _selectedPatient.WardDepID;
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
            ModID = _selectedPatient.ModID,
            DepID = _selectedPatient.WardDepID,
            DepName = _selectedPatient.WardName,
            EncStatus = _selectedPatient.EncStatus,
            EncStatusName = _selectedPatient.EncStatusName
        };
        _AppDataState.NotifyStateChanged();
    }

    private void ShowMessage(string message, bool isError)
    {
        _message = message;
        _messageIsError = isError;
    }

    protected string PatientRowClass(InpatientWardPatient p)
    {
        if (_selectedPatient?.EncID == p.EncID) return "table-primary";
        if (p.IsolationRequired || p.InfectionRisk) return "table-danger-subtle";
        if (p.FallRisk || p.PressureUlcerRisk) return "table-warning-subtle";
        return "";
    }

    [Inject] protected NavigationManager NavigationManager { get; set; }
    [Inject] protected AppDataState _AppDataState { get; set; }
}
