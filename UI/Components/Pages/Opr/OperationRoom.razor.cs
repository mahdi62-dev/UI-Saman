using API.APP;
using BLL.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using UI.APK;

namespace UI.Components.Pages.Opr;

public partial class OperationRoom : ComponentBase
{
    private readonly BLL.OperationRoomDashboard _bll = new();
    private readonly SDate _sDate = new();

    protected string _date1 = string.Empty;
    protected string _date2 = string.Empty;
    protected string _searchText = string.Empty;
    protected int _statusFilter = -1;
    protected string _message = string.Empty;
    protected bool _messageIsError;
    protected List<OptionItem> _statusList = new()
    {
        new(-1, "همه"),
        new(0, "در انتظار عمل"),
        new(1, "عمل ثبت‌شده")
    };

    protected List<OperationRoomPatient> _patientList = new();
    protected OperationRoomPatient? _selectedPatient;

    protected override void OnInitialized()
    {
        if (!Can("Page.OperationRoom.View") && _AppDataState.Oper.OperPersID != 1)
        {
            ShowMessage("شما دسترسی مشاهده صف اتاق عمل را ندارید.", true);
            return;
        }

        _AppDataState.DS.ModID = 3;
        _AppDataState.DS.DepID = 2;
        _AppDataState.NotifyStateChanged();

        var today = _sDate.ShamsiDate().Substring(0, 10);
        _date2 = today;
        _date1 = today.Length >= 8 ? today.Substring(0, 8) + "01" : today;
        Search();
    }

    protected bool Can(string permissionKey) => _AppDataState.HasPermission(permissionKey);

    protected void Search()
    {
        try
        {
            _selectedPatient = null;
            _patientList = _bll.GetWorklist(_date1, _date2, _searchText, _statusFilter);
            if (_patientList.Count == 0) ShowMessage("بیماری برای صف اتاق عمل یافت نشد.", false);
            else ClearMessage();
        }
        catch (Exception ex)
        {
            _patientList = new();
            ShowMessage("خطا در بارگذاری صف اتاق عمل: " + ex.Message, true);
        }
    }

    protected void SelectPatient(OperationRoomPatient patient)
    {
        _selectedPatient = patient;
    }

    protected void OpenPatientProfile()
    {
        if (_selectedPatient == null) return;
        _AppDataState.EncCur = new BLL.Models.Enc
        {
            EncID = _selectedPatient.EncID,
            PatientID = _selectedPatient.PatientID,
            FirstName = _selectedPatient.FullName,
            EncType = _selectedPatient.EncType,
            EncStatus = _selectedPatient.EncStatus,
            ModID = 3,
            DepID = 2
        };
        _AppDataState.DS.ModID = 3;
        _AppDataState.DS.DepID = 2;
        _AppDataState.NotifyStateChanged();
        NavigationManager.NavigateTo("./EncCur");
    }

    protected void OpenCashEnc()
    {
        _AppDataState.DS.ModID = 2;
        _AppDataState.DS.DepID = 0;
        _AppDataState.NotifyStateChanged();
        NavigationManager.NavigateTo("./CashEnc");
    }

    protected void OpenDischarge()
    {
        _AppDataState.DS.ModID = 6;
        _AppDataState.DS.DepID = 6;
        _AppDataState.NotifyStateChanged();
        NavigationManager.NavigateTo("./Discharge");
    }

    protected void SearchTextChanged(ChangeEventArgs e) => _searchText = e.Value?.ToString() ?? string.Empty;

    protected void SearchKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter") Search();
    }

    protected string PatientRowClass(OperationRoomPatient patient) => _selectedPatient?.EncID == patient.EncID ? "table-primary" : string.Empty;
    protected string ProfileTooltip => _selectedPatient == null ? "پرونده بیمار: ابتدا بیمار را انتخاب کنید" : "پرونده بیمار";
    protected string CashEncTooltip => _selectedPatient == null ? "صندوق بستری/DayCare: ابتدا بیمار را انتخاب کنید" : "صندوق بستری/DayCare";
    protected string DischargeTooltip => _selectedPatient == null ? "ترخیص: ابتدا بیمار را انتخاب کنید" : "ترخیص";

    protected record OptionItem(int ID, string Name);

    private void ShowMessage(string message, bool isError)
    {
        _message = message;
        _messageIsError = isError;
    }

    private void ClearMessage()
    {
        _message = string.Empty;
        _messageIsError = false;
    }

    [Inject] protected AppDataState _AppDataState { get; set; }
    [Inject] protected NavigationManager NavigationManager { get; set; }
}
