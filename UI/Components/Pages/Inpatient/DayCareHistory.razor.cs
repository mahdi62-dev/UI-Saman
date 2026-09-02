using API.APP;
using APP;
using BLL.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using UI.APK;

namespace UI.Components.Pages.Inpatient;

public partial class DayCareHistory : ComponentBase
{
    private const int DayCareModID = 7;
    private const int DayCareDepID = 7;

    private readonly BLL.DayCareDashboard _bll = new();
    private readonly SDate _sDate = new();

    protected string _date1 = "";
    protected string _date2 = "";
    protected string _searchText = "";
    protected string _message = "";
    protected bool _messageIsError;

    protected List<InpatientWardPatient> _historyList = new();
    protected InpatientWardPatient? _selectedPatient;
    protected List<DayCareHistoryPage> _pages = new();
    protected List<DayCareHistoryService> _services = new();
    protected List<DayCareHistoryCash> _cashList = new();
    protected List<DayCareHistoryDiscount> _discountList = new();
    protected int _detailTabIndex;

    protected override void OnInitialized()
    {
        if (!_AppDataState.HasPermission("Page.DayCareHistory.View"))
        {
            ShowMessage("شما دسترسی مشاهده سوابق مراقبت روزانه را ندارید.", true);
            return;
        }

        _AppDataState.DS.ModID = DayCareModID;
        _AppDataState.DS.DepID = DayCareDepID;
        _AppDataState.NotifyStateChanged();

        var today = _sDate.ShamsiDate().Substring(0, 10);
        _date2 = today;
        _date1 = today.Length >= 8 ? today.Substring(0, 8) + "01" : today;
        Search();
    }

    protected void Search()
    {
        try
        {
            _selectedPatient = null;
            ClearDetails();
            _historyList = _bll.SearchHistory(_date1, _date2, _searchText)
                .Where(x => _AppDataState.HasEncDepAccess(DayCareDepID) || _AppDataState.HasPageDepAccess(DayCareDepID))
                .ToList();
            _message = _historyList.Count == 0 ? "موردی با فیلترهای انتخاب‌شده پیدا نشد." : "";
            _messageIsError = false;
        }
        catch (Exception ex)
        {
            _historyList = new();
            ShowMessage("خطا در جستجوی سوابق DayCare: " + ex.Message, true);
        }
    }

    protected void SearchTextChanged(ChangeEventArgs e)
    {
        _searchText = e.Value?.ToString() ?? "";
    }

    protected void SearchKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter") Search();
    }

    protected void SelectDetailTab(int index)
    {
        _detailTabIndex = index;
    }

    protected void SelectPatient(InpatientWardPatient patient)
    {
        _selectedPatient = patient;
        LoadDetails(patient.EncID);
    }

    private void LoadDetails(int encID)
    {
        try
        {
            _pages = _bll.GetHistoryPages(encID);
            _services = _bll.GetHistoryServices(encID);
            _cashList = _bll.GetHistoryCash(encID);
            _discountList = _bll.GetHistoryDiscounts(encID);
            _message = "";
        }
        catch (Exception ex)
        {
            ClearDetails();
            ShowMessage("خطا در خواندن جزئیات مراجعه: " + ex.Message, true);
        }
    }

    private void ClearDetails()
    {
        _pages = new();
        _services = new();
        _cashList = new();
        _discountList = new();
    }

    protected void BackToDayCare()
    {
        _AppDataState.DS.ModID = DayCareModID;
        _AppDataState.DS.DepID = DayCareDepID;
        _AppDataState.NotifyStateChanged();
        NavigationManager.NavigateTo("./DayCare");
    }

    protected void OpenPatientProfile()
    {
        if (_selectedPatient == null) return;

        _AppDataState.DS.ModID = DayCareModID;
        _AppDataState.DS.DepID = DayCareDepID;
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
            EncType = 1,
            ModID = DayCareModID,
            DepID = DayCareDepID,
            DepName = string.IsNullOrWhiteSpace(_selectedPatient.WardName) ? "مراقبت روزانه" : _selectedPatient.WardName,
            EncStatus = _selectedPatient.EncStatus,
            EncStatusName = _selectedPatient.EncStatusName
        };
        _AppDataState.NotifyStateChanged();
        NavigationManager.NavigateTo("./EncCur");
    }

    protected string PatientRowClass(InpatientWardPatient p) => _selectedPatient?.EncID == p.EncID ? "table-primary" : "";

    private void ShowMessage(string message, bool isError)
    {
        _message = message;
        _messageIsError = isError;
    }

    [Inject] protected NavigationManager NavigationManager { get; set; }
    [Inject] protected AppDataState _AppDataState { get; set; }
}
