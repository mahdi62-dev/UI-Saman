using API.APP;
using BLL.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using UI.APK;

namespace UI.Components.Pages.Opr;

public partial class OperationRoom : ComponentBase
{
    private readonly BLL.OperationRoomDashboard _bll = new();
    private readonly BLL.ADR _bllADR = new();
    private readonly BLL.Dr _bllDr = new();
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
    protected List<OperationRoomPage> _operationPages = new();
    protected OperationRoomPage? _selectedOperationPage;
    protected OperationRoomPageOpr _pageOpr = new();

    protected List<BLL.Models.Service> _oprServiceList = new();
    protected List<BLL.Models.ADR> _oprCategoryList = new();
    protected List<BLL.Models.ADR> _oprCategory2List = new();
    protected List<BLL.Models.ADR> _anesTypeList = new();
    protected List<BLL.Models.Dr> _anesDrList = new();

    protected bool CanCreateOperationPage => _selectedPatient != null && _selectedPatient.EncStatus <= 2 && Can("OperationRoom.Page.New");
    protected bool CanSavePageOpr => _selectedOperationPage != null && _selectedOperationPage.PageID > 0 && _selectedPatient != null && _selectedPatient.EncStatus <= 2 && Can("OperationRoom.PageOpr.Save");
    protected string NewPageTooltip => _selectedPatient == null ? "برگه عمل جدید: ابتدا بیمار را انتخاب کنید" : (_selectedPatient.EncStatus > 2 ? "برگه عمل جدید: وضعیت بیمار اجازه ایجاد برگه جدید نمی‌دهد" : "برگه عمل جدید");
    protected string SavePageOprTooltip => _selectedOperationPage == null ? "ذخیره اطلاعات پایه عمل: ابتدا برگه عمل را انتخاب یا ایجاد کنید" : "ذخیره اطلاعات پایه عمل";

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

        LoadLookups();
        var today = _sDate.ShamsiDate().Substring(0, 10);
        _date2 = today;
        _date1 = today.Length >= 8 ? today.Substring(0, 8) + "01" : today;
        Search();
    }

    private void LoadLookups()
    {
        try
        {
            _oprCategoryList = _bllADR.GetAdrListHIS("OprCategory");
            _oprCategory2List = _bllADR.GetAdrListHIS("OprCategory1");
            _anesTypeList = _bllADR.GetAdrListHIS("AnesType");
            _anesDrList = _bllDr.GetDrList("(DrRoleType=2 OR DrID=0) AND IsDisable=0");
            _oprServiceList = _bll.GetOprServiceList();
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در بارگذاری داده‌های پایه اتاق عمل: " + ex.Message, true);
        }
    }

    protected bool Can(string permissionKey) => _AppDataState.HasPermission(permissionKey);

    protected void Search()
    {
        try
        {
            _selectedPatient = null;
            _operationPages = new();
            _selectedOperationPage = null;
            _pageOpr = new();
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
        LoadOperationPages(patient.EncID);
    }

    private void LoadOperationPages(int encID)
    {
        try
        {
            _operationPages = _bll.GetOperationPages(encID);
            _selectedOperationPage = _operationPages.FirstOrDefault();
            if (_selectedOperationPage != null) LoadPageOpr(_selectedOperationPage.PageID);
            else _pageOpr = new OperationRoomPageOpr();
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در خواندن برگه‌های عمل: " + ex.Message, true);
        }
    }

    protected void CreateOperationPage()
    {
        if (_selectedPatient == null) return;
        if (!CanCreateOperationPage)
        {
            ShowMessage("وضعیت بیمار اجازه ایجاد برگه عمل جدید را نمی‌دهد.", true);
            return;
        }

        try
        {
            var page = _bll.CreateOperationPage(_selectedPatient.EncID, _AppDataState.Oper.OperPersID);
            LoadOperationPages(_selectedPatient.EncID);
            _selectedOperationPage = _operationPages.FirstOrDefault(x => x.PageID == page.PageID) ?? _operationPages.FirstOrDefault();
            if (_selectedOperationPage != null) LoadPageOpr(_selectedOperationPage.PageID);
            ShowMessage("برگه عمل جدید ایجاد شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در ایجاد برگه عمل: " + ex.Message, true);
        }
    }

    protected void SelectOperationPage(OperationRoomPage page)
    {
        _selectedOperationPage = page;
        LoadPageOpr(page.PageID);
    }

    private void LoadPageOpr(int pageID)
    {
        _pageOpr = _bll.LoadPageOpr(pageID);
        if (_pageOpr.PageID <= 0) _pageOpr.PageID = pageID;
        if (string.IsNullOrWhiteSpace(_pageOpr.OprStartTime)) _pageOpr.OprStartTime = _selectedOperationPage?.Date ?? _sDate.ShamsiDate();
        if (string.IsNullOrWhiteSpace(_pageOpr.OprEndTime)) _pageOpr.OprEndTime = _pageOpr.OprStartTime;
    }

    protected void SavePageOpr()
    {
        if (!CanSavePageOpr)
        {
            ShowMessage("ابتدا بیمار و برگه عمل را انتخاب کنید.", true);
            return;
        }

        try
        {
            var result = _bll.SavePageOpr(_pageOpr, _AppDataState.Oper.OperPersID);
            ShowMessage(result, result.Contains("الزامی") || result.Contains("انتخاب نشده") || result.Contains("خطا"));
            if (_selectedPatient != null) LoadOperationPages(_selectedPatient.EncID);
            SearchKeepSelected();
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در ذخیره اطلاعات پایه عمل: " + ex.Message, true);
        }
    }

    private void SearchKeepSelected()
    {
        var encID = _selectedPatient?.EncID ?? 0;
        _patientList = _bll.GetWorklist(_date1, _date2, _searchText, _statusFilter);
        var p = _patientList.FirstOrDefault(x => x.EncID == encID);
        if (p != null)
        {
            _selectedPatient = p;
            LoadOperationPages(encID);
        }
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
    protected string OperationPageRowClass(OperationRoomPage page) => _selectedOperationPage?.PageID == page.PageID ? "table-primary" : string.Empty;
    protected string ProfileTooltip => _selectedPatient == null ? "پرونده بیمار: ابتدا بیمار را انتخاب کنید" : "پرونده بیمار";
    protected string CashEncTooltip => _selectedPatient == null ? "صندوق بستری/DayCare: ابتدا بیمار را انتخاب کنید" : "صندوق بستری/DayCare";
    protected string DischargeTooltip => _selectedPatient == null ? "ترخیص: ابتدا بیمار را انتخاب کنید" : "ترخیص";
    protected string OperationSourceBadgeClass(OperationRoomPatient patient)
    {
        if (patient == null) return "bg-secondary";
        if (patient.QueueSource.Contains("DayCare") || patient.QueueSource.Contains("رزرو")) return "bg-info text-dark";
        if (patient.QueueSource.Contains("مستقیم")) return "bg-primary";
        if (patient.QueueSource.Contains("برگه")) return "bg-success";
        return "bg-secondary";
    }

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
