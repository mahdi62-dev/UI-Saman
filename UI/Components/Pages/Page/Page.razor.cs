using System.Data;
using API.APP.HTML;
using BLL;
using BLL.Models;
using DAL;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;
using UI.Components.Shared.UC.Enc;
using ADR = BLL.ADR;
using Dep = BLL.Dep;
using DrPrescription = BLL.DrPrescription;
using InvStorage = BLL.InvStorage;
using Personnel = BLL.Personnel;
using Service = BLL.Service.Service;
using ServicePrice = BLL.ServicePrice;
using ServiceReg = BLL.ServiceReg;

namespace UI.Components.Pages.Page;

public partial class Page : ComponentBase
{
    private readonly ADR _bllADR = new();
    protected HTML _appHtml = new();
    protected BLL.Cash _bllCash = new();
    protected Dep _bllDep = new();
    protected BLL.Dr _bllDr = new();
    protected DrPrescription _bllDrPrescription = new();

    protected BLL.Page _bllPage = new();
    protected Personnel _bllPersonnel = new();
    protected BLL.Report _bllReport = new();
    protected Service _bllService = new();
    protected ServicePrice _bllServicePrice = new();
    protected ServiceReg _bllServiceReg = new();
    protected BLL.SAC.Permission _bllPermission = new();
    protected InvStorage _bllStorage = new();
    protected BLL.Models.Cash _cash = new();
    protected BLL.Models.Dep _dep = new();
    protected BLL.Models.Dr _dr = new();

    protected List<BLL.Models.Dr> _DrList = new();
    protected BLL.Models.DrPrescription _DrPrescription = new();
    protected DataTable _dtDrReportListSearch;
    protected DataTable _dtReportApp;
    protected EncSidebar _encSidebar;
    protected InvPage _InvPageInfo = new();
    protected bool _IsBool = false;
    protected bool _IsDrug;

    protected BLL.Models.Page _page = new();
    protected BLL.Models.Personnel _personnel = new();
    protected bool _PopupShowReport;
    protected BLL.Models.Service _selService = new();
    protected List<BLL.Models.Service> _ServiceList = new();

    protected List<BLL.Models.Service> _ServicePackageList = new();
    protected List<BLL.Models.Service> _ServicePackageList1 = new();
    protected BLL.Models.ServicePrice _servicePrice = new();
    protected BLL.Models.ServiceReg _serviceReg = new();
    protected List<BLL.Models.ServiceReg> _ServiceRegList = new();
    private string _sqlWhere;
    protected List<BLL.Models.Personnel> _TechPersList = new();

    private List<BLL.Models.ADR> AdrPageService = new();
    protected List<BLL.Models.Dep> PageDepList = new();
    private bool _pageServiceUserChanged;

    private static readonly HashSet<int> OutpatientServiceModIDs = new()
    {
        7, 9, 10, 11, 12, 13, 14, 15,
        29, 30, 31, 32, 33, 34, 35, 36, 37
    };

    protected bool IsOutpatientServicePage => OutpatientServiceModIDs.Contains(_AppDataState.DS.ModID);

    protected string InvInfo = "";
    protected string PageTitle = "/ ثبت سرویس";
    protected bool PopupDrReportList;
    private IReadOnlyList<object> SelectedGridRows { get; set; }
    private IGrid MyGrid { get; set; }
    protected bool IsNotManualPriceInput { get; set; } = true;
    protected string _PopupBodyMassage { get; set; }
    protected string _PopupHeaderText { get; set; }
    protected string _ButtonText1 { get; set; }
    protected string _ButtonText2 { get; set; } = null;
    protected bool _PopupDialogVisible { get; set; }
    protected bool _IsWarningMessage { get; set; }
    protected bool _PopupResult { get; set; }

    protected bool _PopupReportDialogVisible { get; set; }
    protected string _PopupReportHeaderText { get; set; }
    protected string _RepID { get; set; } = "";
    protected string _var1 { get; set; }
    protected string _var2 { get; set; }
    protected bool _IsVarRaplace { get; set; }
    protected bool _PageServiceEnabled { get; set; } = true;
    protected string _Connstr { get; set; }
    protected bool _IsEnableRepList { get; set; }
    protected bool ShowCashPagePopup { get; set; }
    protected string _HeaderCashText { get; set; } = "";
    protected string _PageServiceName { get; set; } = "";
    private bool _pageSelectionRestored;
    private int _departmentSyncedEncID;

    protected override void OnInitialized()
    {
        FormSetting();
        _DrList = _bllDr.GetDrList(null);
        _TechPersList = _bllPersonnel.GetPersList("PersType = 5 AND IsDisable=0", "SortID");
        AdrPageService = _bllADR.GetAdrListSP("PageService");
        PageDepListLoad();
        Load();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            var cleanUri = NavigationManager.GetUriWithQueryParameter("pageId", (int?)null);
            if (!string.Equals(cleanUri, NavigationManager.Uri, StringComparison.Ordinal))
                NavigationManager.NavigateTo(cleanUri, new NavigationOptions { ReplaceHistoryEntry = true });
        }

        var selectionJustRestored = false;

        if (!_pageSelectionRestored && _encSidebar != null &&
            _AppDataState.Oper.OperID > 0 && _AppDataState.EncCur.EncID > 0)
        {
            SyncDepartmentFromCurrentEncounter();

            var savedPageID = 0;
            try
            {
                savedPageID = await JSRuntime.InvokeAsync<int>(
                    "samanAppSession.getPageSelection",
                    _AppDataState.Oper.OperID,
                    _AppDataState.EncCur.EncID);
            }
            catch
            {
                // اگر حافظه مرورگر در دسترس نبود، انتخاب پیش‌فرض خود EncSidebar باقی می‌ماند.
            }

            _AppDataState.PageCur = new BLL.Models.Page();
            _page = new BLL.Models.Page();
            _pageServiceUserChanged = false;
            _encSidebar.PageList(0, savedPageID);

            _pageSelectionRestored = true;
            selectionJustRestored = true;
            await PersistPageSelectionAsync();
        }

        if (selectionJustRestored && _page.PageID > 0)
        {
            _PageServiceEnabled = false;
            StateHasChanged();
        }
    }

    private async Task PersistPageSelectionAsync()
    {
        try
        {
            var encID = _AppDataState.EncCur.EncID;
            var operID = _AppDataState.Oper.OperID;
            if (operID <= 0 || encID <= 0) return;

            var pageID = _AppDataState.PageCur?.PageID ?? 0;
            await JSRuntime.InvokeVoidAsync("samanAppSession.setPageSelection", operID, encID, pageID);
        }
        catch
        {
            // نبودن حافظه مرورگر نباید روند انتخاب برگه را متوقف کند.
        }
    }

    protected void Load()
    {
        LoadDepStorage();

        OnPageChanged();

        ComboBoxDefaultValue();

        ServiceListLoad();

        LoadReportApp();
    }

    public void LoadDepStorage()
    {
        var encDepID = _AppDataState.EncCur?.DepID ?? 0;
        _AppDataState.DS.DepID = encDepID;

        if (encDepID <= 0)
        {
            _AppDataState.DS.DepCur = new BLL.Models.Dep();
            _AppDataState.InvStorage.StorageID = 0;
            _AppDataState.InvStorage.StoragePeriodID = 0;
            return;
        }

        _AppDataState.DS.DepCur.DepID = encDepID;
        _AppDataState.DS.DepCur = _bllDep.DepCRUD(_AppDataState.DS.DepCur);
        _AppDataState.InvStorage.StorageID = _AppDataState.DS.DepCur.StorageID;
        _AppDataState.InvStorage.StoragePeriodID = _AppDataState.DS.DepCur.StoragePeriodID;
    }

    private bool SyncDepartmentFromCurrentEncounter()
    {
        var encounter = _AppDataState.EncCur;
        if (_AppDataState.Oper.OperID <= 0 || encounter.EncID <= 0 ||
            _departmentSyncedEncID == encounter.EncID)
            return false;

        _departmentSyncedEncID = encounter.EncID;
        LoadDepStorage();
        PageDepListLoad();

        // MainLayout مقدار اصلاح‌شده را در SamanAppContext و AppUserSession ذخیره می‌کند.
        _AppDataState.NotifyStateChanged();
        return true;
    }


    public void ComboBoxDefaultValue()
    {
        _dr.DrID = uiRegDrDefaultValue;

        if (IsOutpatientServicePage)
        {
            ApplyDefaultPageDepFromAdmission(force: _page.PageID <= 0 && !_pageServiceUserChanged);
            return;
        }

        _page.PageService = uiPageServiceDefaultValue;
    }

    private void ApplyDefaultPageDepFromAdmission(bool force = false)
    {
        if (!IsOutpatientServicePage) return;

        if (PageDepList == null || PageDepList.Count == 0)
        {
            _page.PageService = 0;
            _PageServiceName = string.Empty;
            _ServiceList = new List<BLL.Models.Service>();
            return;
        }

        // اگر مقدار فعلی بخش در لیست بخش‌های مجاز کاربر نیست، حتماً پاک شود؛
        // این بخش برای اعمال دقیق DepAccess.Page بعد از تغییر دسترسی‌ها مهم است.
        if (_page.PageService > 0 && !PageDepList.Any(d => d.DepID == _page.PageService))
            _page.PageService = 0;

        // برای برگه جدید، بخش پیش‌فرض از بخش پذیرش بیمار بیاید؛
        // بعد از تغییر دستی کاربر دیگر override نمی‌کنیم مگر مقدار فعلی غیرمجاز شده باشد.
        if (force || _page.PageService <= 0)
        {
            var encDepID = _AppDataState.EncCur.DepID;
            if (encDepID > 0 && PageDepList.Any(d => d.DepID == encDepID))
                _page.PageService = encDepID;
            else if (_AppDataState.DS.DepID > 0 && PageDepList.Any(d => d.DepID == _AppDataState.DS.DepID))
                _page.PageService = _AppDataState.DS.DepID;
            else
                _page.PageService = PageDepList.FirstOrDefault()?.DepID ?? 0;
        }

        var dep = PageDepList.FirstOrDefault(d => d.DepID == _page.PageService);
        _PageServiceName = dep?.Name ?? string.Empty;
    }

    public void PageDepListLoad()
    {
        if (!IsOutpatientServicePage)
        {
            PageDepList = new List<BLL.Models.Dep>();
            return;
        }

        // همان شرط ModID پذیرش سرپایی برای ثبت خدمت هم اعمال می‌شود؛
        // یعنی کاربر فقط بخش‌های مربوط به ماژول جاری را می‌بیند.
        var depList = _bllDep.GetDepList("ModID = " + _AppDataState.DS.ModID);

        // DayCare ممکن است در بعضی مراکز با DepID ثابت خودش یا بخش تعریف‌شده در Context کار کند.
        // اگر در vDep هنوز ModID=7 درست تنظیم نشده باشد، حداقل DepID جاری/بخش پذیرش به لیست اضافه می‌شود تا ثبت خدمت متوقف نشود.
        if (_AppDataState.DS.ModID == 7)
        {
            var candidateDepIDs = new[] { _AppDataState.DS.DepID, _AppDataState.EncCur.DepID, 7 }
                .Where(x => x > 0)
                .Distinct();

            foreach (var depID in candidateDepIDs)
            {
                if (depList.Any(d => d.DepID == depID)) continue;
                try
                {
                    var dep = _bllDep.DepCRUD(new BLL.Models.Dep { CRUD = 1, DepID = depID });
                    if (dep != null && dep.DepID > 0)
                        depList.Add(dep);
                }
                catch
                {
                    // نبودن Dep fallback نباید صفحه ثبت خدمت را از کار بیندازد.
                }
            }
        }

        // دسترسی بخش‌های ثبت خدمت از دیتابیس SACUserPermission خوانده می‌شود
        // تا بعد از تغییر دسترسی‌ها، Page دقیقاً همان دسترسی ذخیره‌شده را اعمال کند.
        var allowedDepIDs = _bllPermission.GetAllowedDepIDs(_AppDataState.Oper.OperID, "Page");

        if (allowedDepIDs.Count > 0)
        {
            PageDepList = depList
                .Where(d => allowedDepIDs.Contains(d.DepID))
                .OrderBy(d => d.Name)
                .ToList();
        }
        else
        {
            // اگر برای admin هنوز هیچ DepAccess.Page صریحی ثبت نشده باشد، مطابق روال قبلی همه بخش‌ها آزاد است.
            // برای کاربران عادی نبود دسترسی یعنی هیچ بخشی در ثبت خدمت نمایش داده نشود.
            PageDepList = _AppDataState.Oper.OperPersID == 1
                ? depList.OrderBy(d => d.Name).ToList()
                : new List<BLL.Models.Dep>();
        }

        ApplyDefaultPageDepFromAdmission(force: _page.PageID <= 0 && !_pageServiceUserChanged);
    }

    private int GetServiceLoadDepID()
    {
        if (IsOutpatientServicePage)
        {
            if (_page.PageService > 0 && PageDepList.Any(d => d.DepID == _page.PageService))
                return _page.PageService;

            // در حالت سرپایی اگر بخش مجاز انتخاب نشده باشد، نباید با DepID جاری سرویس لود شود.
            return 0;
        }

        var encounter = _AppDataState.EncCur;
        if (encounter.EncID <= 0 || encounter.DepID <= 0)
            return 0;

        return _departmentSyncedEncID == encounter.EncID && _AppDataState.DS.DepID > 0
            ? _AppDataState.DS.DepID
            : encounter.DepID;
    }

    public void ServiceListLoad()
    {
        var depID = GetServiceLoadDepID();
        if (depID <= 0)
        {
            _ServiceList = new List<BLL.Models.Service>();
            return;
        }

        BLL.Models.Service s = new();

        s.DepID = depID;
        s.FuncType = 2;
        _ServiceList = _bllService.ServiceCRUD(s);
    }

    public void LoadReportApp()
    {
        //_dtDrReportListSearch = _bllReport.GetReportAppList(_page.PageID);
        //if (_dtDrReportListSearch.Rows.Count > 0)
        //{
        //    PopupDrReportList = true;
        //}
    }

    protected void ServiceListTextChanged(ChangeEventArgs e)
    {
        BLL.Models.Service s = new();

        s.DepID = GetServiceLoadDepID();
        s.Name = e.Value.ToString();
        s.FuncType = 1; //Search

        if (s.Name.Length > 0)
            _ServiceList = _bllService.ServiceCRUD(s);
        else
            ServiceListLoad();
    }

    protected void SelectServiceChanged(BLL.Models.Service s)
    {
        _serviceReg = new BLL.Models.ServiceReg();

        if (s == null)
            return;

        var serviceType = s.ServiceType;

        if (s.ServiceID > 0 && serviceType > 0)
        {
            if (s.ServiceCategory == 41 || s.ServiceCategory == 51)
            {
                _IsDrug = true;

                _InvPageInfo = _bllStorage.GetItemData(_AppDataState.InvStorage.StorageID,
                    _AppDataState.InvStorage.StoragePeriodID,
                    s.ServiceCategory, s.ServiceCode);

                InvInfo = s.Name + " موجودی : " + _InvPageInfo.StockNum + " " + s.ServiceUnitName;
            }
            else
            {
                _IsDrug = false;
                InvInfo = "";
            }

            _serviceReg.ServiceID = s.ServiceID;
            _serviceReg.ServiceCode = s.ServiceCode;
            _serviceReg.ServiceName = s.Name;
            //_serviceReg.Num 
            _serviceReg.ServiceCategory = s.ServiceCategory;
            //_serviceReg.DrID 
            //_serviceReg.PersID
            //_serviceReg.PersID2
            //_serviceReg.IsOIC 
            _serviceReg.ServiceUnitName = s.ServiceUnitName;
            _serviceReg.IsManualPrice = s.IsManualPrice;

            _servicePrice = new BLL.Models.ServicePrice();
            _servicePrice.CRUD = 1;
            _servicePrice.FuncType = 100;
            _servicePrice.RegDate = _page.Date;
            _servicePrice.ServiceID = _serviceReg.ServiceID;
            _servicePrice.EncID = _AppDataState.EncCur.EncID;
            _servicePrice.DrID = _serviceReg.DrID;
            _servicePrice.IsOIC = _serviceReg.IsOIC;
            _servicePrice.ManualPrice = 0;
            _servicePrice.IsOpr = false;

            _servicePrice = _bllServicePrice.ServicePriceCRUD(_servicePrice);

            if (!_serviceReg.IsManualPrice)
                _serviceReg.TotalPrice = (long)_servicePrice.TotalPrice;


            _serviceReg.RecNO = _ServiceRegList.Count + 1;

            IsNotManualPriceInput = false;
            if (_serviceReg.IsManualPrice)
            {
                IsNotManualPriceInput = true;
                _serviceReg.TotalAmount = 0;
            }
        }

        // for ServicePackage
        // پکیج فقط انتخاب می‌شود؛ اضافه شدن آیتم‌های پکیج با دکمه «ثبت» انجام می‌شود.
        else if (s.ServiceID > 0 && serviceType < 0)
        {
            _IsDrug = false;
            InvInfo = "";
            _serviceReg = new BLL.Models.ServiceReg();
            _ServicePackageList1 = new List<BLL.Models.Service>();
            _ServicePackageList = new List<BLL.Models.Service>();
        }
    }

    protected void SelectPageDepChanged(BLL.Models.Dep dep)
    {
        if (!IsOutpatientServicePage) return;
        if (dep == null) return;
        if (!_AppDataState.HasPageDepAccess(dep.DepID)) return;

        _pageServiceUserChanged = true;
        _PageServiceName = dep.Name;
        _page.PageService = dep.DepID;
        _page.DepID = dep.DepID;
        _AppDataState.DS.DepID = _page.DepID;
        ServiceListLoad();
    }

    protected void SelectPageServiceChanged(BLL.Models.ADR ps)
    {
        if (IsOutpatientServicePage) return;
        if (ps == null) return;

        var depid = _AppDataState.DS.DepID;

        _PageServiceName = ps.Name;

        _AppDataState.DS.DepID = ps.Val1;

        ServiceListLoad();

        _AppDataState.DS.DepID = depid;
    }

    protected void ServicePackageItemLoad(int servicePackageID)
    {
        // پکیج باید به صورت یکجا و مستقل از DoAdd اضافه شود؛
        // DoAdd بعد از هر ثبت، state سرویس انتخابی را پاک می‌کند و باعث می‌شد فقط آیتم اول پکیج ثبت شود.
        var packageItems = _bllService.ServicePakageItem(servicePackageID)
            .Where(s => s != null && s.ServiceID > 0)
            .ToList();

        _ServicePackageList = packageItems;
        _ServicePackageList1 = new List<BLL.Models.Service>();

        if (packageItems.Count == 0)
        {
            _PopupBodyMassage = "برای این پکیج خدمت فعالی تعریف نشده است.";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;
            return;
        }

        var addedCount = 0;

        foreach (var s in packageItems)
        {
            var sr = new BLL.Models.ServiceReg
            {
                CRUD = 0,
                ServiceID = s.ServiceID,
                ServiceCode = s.ServiceCode,
                ServiceName = s.Name,
                ServiceCategory = s.ServiceCategory,
                ServiceUnitName = s.ServiceUnitName,
                IsManualPrice = s.IsManualPrice,
                Num = s.ServiceNum > 0 ? s.ServiceNum : 1,
                DrID = _dr.DrID,
                DrName = _dr.Name,
                PersID = _personnel.PersID,
                RecNO = _ServiceRegList.Count + 1
            };

            if (s.ServiceCategory == 41 || s.ServiceCategory == 51)
            {
                var invInfo = _bllStorage.GetItemData(_AppDataState.InvStorage.StorageID,
                    _AppDataState.InvStorage.StoragePeriodID,
                    s.ServiceCategory, s.ServiceCode);

                var stockAfter = invInfo.StockNum - sr.Num;
                if (stockAfter < 0)
                {
                    _PopupBodyMassage = $"موجودی خدمت/کالا «{s.Name}» کافی نیست. تعداد کسری: {Math.Abs(stockAfter)} از موجودی {invInfo.StockNum}";
                    _PopupHeaderText = "پیام";
                    _ButtonText1 = "تائید";
                    _IsWarningMessage = true;
                    _PopupDialogVisible = true;
                    continue;
                }
            }

            var price = new BLL.Models.ServicePrice
            {
                CRUD = 1,
                FuncType = 100,
                RegDate = _page.Date,
                ServiceID = sr.ServiceID,
                EncID = _AppDataState.EncCur.EncID,
                DrID = sr.DrID,
                IsOIC = sr.IsOIC,
                ManualPrice = 0,
                IsOpr = false
            };

            price = _bllServicePrice.ServicePriceCRUD(price);

            if (!sr.IsManualPrice)
                sr.TotalPrice = (long)price.TotalPrice;

            sr.TotalAmount = Convert.ToInt64(sr.TotalPrice * sr.Num);

            _ServiceRegList.Add(sr);
            addedCount++;
        }

        if (addedCount == 0) return;

        _serviceReg = new BLL.Models.ServiceReg();
        _selService = new BLL.Models.Service();
        InvInfo = "";
        IsNotManualPriceInput = false;

        DoPageSave();
        ServiceListLoad();
        _PageServiceEnabled = false;
    }

    protected void DoAdd()
    {
        if (!CheckValidation()) return;

        // اگر آیتم انتخاب‌شده پکیج باشد، با دکمه ثبت همه خدمات زیرمجموعه پکیج اضافه شوند.
        if (_selService.ServiceID > 0 && _selService.ServiceType < 0)
        {
            ServicePackageItemLoad(_selService.ServiceID);
            return;
        }

        if (_IsDrug)
        {
            double stokNumAfter = 0;
            stokNumAfter = _InvPageInfo.StockNum - double.Parse(_serviceReg.Num.ToString());
            if (stokNumAfter < 0)
            {
                _PopupBodyMassage = "تعداد ثبتی " + Math.Abs(stokNumAfter) + " از موجودی " + _InvPageInfo.StockNum +
                                    " بیشتر می باشد!!!";
                _PopupHeaderText = "پیام";
                _ButtonText1 = "تائید";
                _IsWarningMessage = true;
                _PopupDialogVisible = true;
                return;
            }

            //if (_ModID == 28)
            //{
            //    ServiceCategory += 1; //تبدیل به دارو و لوازم اتاق عمل
            //}
        }

        InvInfo = "";

        if (_serviceReg.ServiceID == 0) return;

        _serviceReg.DrID = _dr.DrID;
        _serviceReg.DrName = _dr.Name;
        _serviceReg.PersID = _personnel.PersID;
        _serviceReg.TotalAmount = Convert.ToInt64(_serviceReg.TotalPrice * _serviceReg.Num);

        _ServiceRegList.Add(_serviceReg);

        _serviceReg = new BLL.Models.ServiceReg();
        _selService = new BLL.Models.Service();

        DoPageSave();
        ServiceListLoad();

        _PageServiceEnabled = false;
    }

    protected void DoDel()
    {
        if (SelectedGridRows != null)
        {
            foreach (BLL.Models.ServiceReg sr in SelectedGridRows)
                _ServiceRegList.Where(w => w.RecNO == sr.RecNO).ToList().ForEach(i => i.CRUD = 4);

            DoPageSave();
        }
    }

    private void DoPageNew()
    {
        _page = new BLL.Models.Page();
        _page.EncID = _AppDataState.EncCur.EncID;
        _serviceReg = new BLL.Models.ServiceReg();
        _ServiceRegList = new List<BLL.Models.ServiceReg>();
        _pageServiceUserChanged = false;

        _encSidebar.PageNew(_page);

        DoChechIsEnableRepList();
        ComboBoxDefaultValue();

        _PageServiceEnabled = true;
    }

    private void DoReport()
    {
        _dtDrReportListSearch = _bllServiceReg.DrReportListSearch(_page.PageID);
        if (_dtDrReportListSearch.Rows.Count > 0) PopupDrReportList = true;
    }

    protected void DrReportListPopupClose()
    {
        PopupDrReportList = false;
        _AppDataState.PageState.PageID = _page.PageID;
        NavigationManager.NavigateTo("./DrReport");
    }

    protected void DoPageSave()
    {
        var crud = 0;
        if (_page.PageID > 0)
            crud = 2;

        _page.CRUD = crud;
        _page.EncID = _AppDataState.EncCur.EncID;

        _page.ModID = _AppDataState.DS.ModID;
        if (_page.PageID <= 0 || _page.DepID <= 0)
            _page.DepID = _AppDataState.DS.DepID;
        _page.StorageID = _AppDataState.InvStorage.StorageID;
        _page.StoragePeriodID = _AppDataState.InvStorage.StoragePeriodID;
        _page.UserPersID = _AppDataState.Oper.OperPersID;

        _page = _bllPage.PageCRUD(_page);

        ServiceRegSave();
        _bllPage.PageAmountSave(_page.PageID);
        // برای پذیرش‌های بستری/DayCare، بعد از ثبت خدمت مسیر محاسبه موجود ترخیص/صورتحساب دیتابیس اجرا می‌شود
        // تا EncBill و EncBillSummary از SPهای عملیاتی خود سیستم به‌روز شوند؛ برای سرپایی دست نمی‌زنیم.
        if (_AppDataState.EncCur.EncType is 1 or 2 || _AppDataState.DS.ModID is 1 or 7 or 3)
            _bllCash.RecalculateEncBillSummary(_page.EncID, _AppDataState.Oper.OperPersID);
        _encSidebar.PageList(_page.PageCode, _page.PageID);

        _ServiceRegList = _bllServiceReg.ServiceRegLoadList(1, _page.PageID);

        MyGrid.ClearSelection();
        MyGrid.Reload();

        if (_ServiceRegList.Count == 0)
            _PageServiceEnabled = true;
    }

    private void ServiceRegSave()
    {
        var serviceRegListSave =
            _ServiceRegList.Where(serviceReg => serviceReg.CRUD != 1).ToList();

        if (serviceRegListSave.Count == 0)
            return;

        foreach (var sr in serviceRegListSave)
        {
            if (sr.IsManualPrice)
                sr.TotalAmountManual = sr.TotalAmount;

            _bllServiceReg.ServiceRegSave(
                sr.CRUD,
                _page.PageID,
                _AppDataState.InvStorage.StorageID,
                _AppDataState.InvStorage.StoragePeriodID,
                _dr.DrID,
                _personnel.PersID,
                sr.SRID,
                sr.ServiceID,
                sr.Num,
                sr.ServiceCategory,
                sr.TotalAmountManual);
        }
    }


    protected void ServiceRegStaffChanged(BLL.Models.ServiceReg row, int drID, int persID)
    {
        if (!_AppDataState.IsPageUnlockedForEdit) return;
        if (row == null || row.SRID <= 0) return;

        row.DrID = drID;
        row.PersID = persID;
        row.DrName = _DrList.FirstOrDefault(x => x.DrID == drID)?.Name ?? row.DrName;
        row.PersName = _TechPersList.FirstOrDefault(x => x.PersID == persID)?.Name ?? row.PersName;

        _bllServiceReg.UpdateServiceRegStaff(row.SRID, row.DrID, row.PersID);
    }

    protected void DoDayCareBack()
    {
        _AppDataState.DS.ModID = 7;
        _AppDataState.DS.DepID = 7;
        _AppDataState.NotifyStateChanged();
        NavigationManager.NavigateTo("./DayCare");
    }

    protected void DoEncCur()
    {
        NavigationManager.NavigateTo(_AppDataState.DS.ModID == 7 ? "./DayCare" : "./EncCur");
    }

    private void OnPageChanged()
    {
        var encounterChanged = _AppDataState.EncCur.EncID > 0 &&
                               _departmentSyncedEncID != _AppDataState.EncCur.EncID;

        if (_AppDataState.PageCur != null && _AppDataState.PageCur.PageID > 0)
            _page = _AppDataState.PageCur;
        else if (encounterChanged)
        {
            _page = new BLL.Models.Page();
            _pageServiceUserChanged = false;
        }

        if (encounterChanged)
            SyncDepartmentFromCurrentEncounter();

        if (IsOutpatientServicePage && _page.PageID <= 0 && !_pageServiceUserChanged)
            ApplyDefaultPageDepFromAdmission(force: true);
        else if (IsOutpatientServicePage)
            ApplyDefaultPageDepFromAdmission();

        ServiceRegLoad(_page.PageID);
        ServiceListLoad();
        DoChechIsEnableRepList();

        if (_pageSelectionRestored)
            _ = PersistPageSelectionAsync();
    }

    private void ServiceRegLoad(int pageID)
    {
        _ServiceRegList = new List<BLL.Models.ServiceReg>();
        _ServiceRegList = _bllServiceReg.ServiceRegLoadList(1, _AppDataState.PageCur.PageID);

        if (_ServiceRegList.Count == 0)
            _PageServiceEnabled = true;
    }

    private void DoCash()
    {
        if (_AppDataState.Center.Name == "دکتر عبدالوهاب برادران")
        {
            _PopupBodyMassage = "به این آیتم دسترسی ندارید";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;
            return;
        }

        _cash = new BLL.Models.Cash();

        _cash.CRUD = 0;
        _cash.ModID = _AppDataState.DS.ModID;
        _cash.CashType = 1;
        _cash.EncID = _page.EncID;
        _cash.PageID = _page.PageID;
        _cash.PayType = 1;
        _cash.PayGroup = 1;
        _cash.TransType = 1;
        _cash.PayAmount = _page.ResultAmount;
        _cash.DepID = _page.DepID;
        _cash.UserPersID = _AppDataState.Oper.OperPersID;

        _cash = _bllCash.CashCRUD(_cash);

        DoPageListServiceRegListLoad();

        DoSms();

        MyGrid.ClearSelection();
        MyGrid.Reload();
    }

    private void DoPageListServiceRegListLoad()
    {
        _encSidebar.PageList(_page.PageCode, _page.PageID);
        _ServiceRegList = _bllServiceReg.ServiceRegLoadList(1, _page.PageID);

        if (_ServiceRegList.Count == 0)
            _PageServiceEnabled = true;
    }

    private void DoCashPage()
    {
        _HeaderCashText = _AppDataState.EncCur.EncID + " : " + _AppDataState.EncCur.FirstName + " " +
                          _AppDataState.EncCur.LastName;
        ShowCashPagePopup = true;
    }

    private void PopupCashPageClosed()
    {
        _HeaderCashText = "";
        ShowCashPagePopup = false;
    }

    protected void DoSms()
    {
        // ارسال پیامک
        _bllDrPrescription.DrPrescriptionCRUD(0, 1, _DrPrescription, _AppDataState.EncCur.EncID);

        //_PopupBodyMassage = "پیامک راهنمای دارو ارسال گردید";
        //_PopupHeaderText = "پیام";
        //_ButtonText1 = "تائید";
        //_IsWarningMessage = true;
        //_PopupDialogVisible = true;
    }


    private void DoDiscount()
    {
        NavigationManager.NavigateTo("./Discount");
    }

    protected void DoCashPrint()
    {
        _PopupReportHeaderText = "صورتحساب بیمار";
        _RepID = "100023";
        _Connstr = CSet.cnStringHIS;
        _var1 = _page.PageID.ToString();
        _var2 = string.Empty;
        _IsVarRaplace = true;
        _PopupReportDialogVisible = true;
    }

    protected void PopupShowReportClosed()
    {
        _PopupShowReport = false;
    }

    private void PopupReportClosed()
    {
        _PopupReportDialogVisible = false;
    }

    private void PopupClosed()
    {
        _PopupDialogVisible = false;

        if (!_PopupResult) return;
    }

    protected void DoPrintRepSurgDesc()
    {
        if (_AppDataState.PageCur.PageID > 0)
        {
            _PopupReportHeaderText = "فرم گزارش شرح عمل جراحی";
            _RepID = "100027";
            _Connstr = CSet.cnStringHIS;
            _var1 = _page.PageID.ToString();
            _var2 = string.Empty;
            _IsVarRaplace = true;
            _PopupReportDialogVisible = true;
        }
    }

    protected void DoPrintIns2Bill(string ReportID)
    {
        if (_AppDataState.PageCur.PageID > 0 && SelectedGridRows != null)
        {
            _PopupReportHeaderText = "صورتحساب بیمه تکمیلی";
            _RepID = ReportID;
            _Connstr = CSet.cnStringHIS;
            _var1 = _page.PageID.ToString();

            _var2 = string.Join(", ", SelectedGridRows.OfType<BLL.Models.ServiceReg>().Select(x => x.SRID));
          
            _IsVarRaplace = true;
            _PopupReportDialogVisible = true;
        }
    }

    protected void DoChechIsEnableRepList()
    {
        if (_AppDataState.PageCur.PageID > 0)
            _IsEnableRepList = true;
        else
            _IsEnableRepList = false;
    }

    public void ShowDetails(GridDataColumnCellDisplayTemplateContext context)
    {
        _AppDataState.DrState.SRID = (int)context.GetRowValue("SRID");

        _dtDrReportListSearch = _bllServiceReg.DrReportListSearch(_page.PageID);

        if (_dtDrReportListSearch.Rows.Count == 0 || _dtDrReportListSearch is null) return;

        _dtDrReportListSearch = _bllServiceReg.DrReportListSearch(_page.PageID);
        _AppDataState.DrState.DrReportID = _dtDrReportListSearch.Select("SRID = " + _AppDataState.DrState.SRID)
            .FirstOrDefault().Field<int>("ID");
        _AppDataState.PageState.PageID = _page.PageID;

        NavigationManager.NavigateTo("./DrReport");
    }


    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion

    #region HTML

    protected string _navMenuCssClass;

    protected async Task ToggleNavMenu()
    {
        _navMenuCssClass = await JSRuntime.InvokeAsync<string>("GetElementClassName", "body");

        if (_navMenuCssClass == "rtl")
            await JSRuntime.InvokeVoidAsync("addCssClassToBody", "sidebar-icon-only");
        else
            await JSRuntime.InvokeVoidAsync("setCssClassOfBody", "rtl");
    }

    protected string _navMenumdiCssClass = "sidebar sidebar-offcanvas";

    protected void TogglemdiNavMenu()
    {
        _navMenumdiCssClass = _navMenumdiCssClass == "sidebar sidebar-offcanvas active"
            ? "sidebar sidebar-offcanvas"
            : "sidebar sidebar-offcanvas active";
    }

    #endregion

    #region FormSetting

    private readonly int _FormID = 2;
    private readonly BLL.FormSetting _bllFormSetting = new();
    private DataTable _dtFormSetting = new();

    protected string uiPageTopCaption,
        uiPageDateCaption,
        uiPageDate2Caption,
        uiPageDate3Caption,
        uiPageIsEmergCaption,
        uiPageDrTechAssistCaption,
        uiPageServiceCaption,
        uiServiceRegDrCaption,
        uiServiceRegPersIDCaption,
        uiServiceRegPersID2Caption,
        uiServiceRegIsOICCaption;

    protected bool uiPageDateRequired,
        uiPageDate2Required,
        uiPageDate3Required,
        uiPageTechRequired,
        uiPageIsEmergRequired,
        uiPageDrAssistRequired,
        uiPageDrTechAssistRequired,
        uiPageServiceRequired,
        uiServiceRegDrRequired,
        uiServiceRegPersIDRequired,
        uiServiceRegPersID2Required,
        uiServiceRegIsOICRequired;

    protected bool uiPageDateVisible,
        uiPageDate2Visible,
        uiPageDate3Visible,
        uiPageIsEmergVisible,
        uiPageDrTechAssistVisible,
        uiPageServiceVisible,
        uiServiceRegDrVisible,
        uiServiceRegPersIDVisible,
        uiServiceRegPersID2Visible,
        uiServiceRegIsOICVisible;

    protected int uiPageServiceDefaultValue, uiRegDrDefaultValue, uiRegTechPersDefaultValue;

    private void FormSetting()
    {
        _dtFormSetting = _bllFormSetting.FormSettingLoad(_FormID);
        FormSettingUI();
    }

    private readonly string _ClassCaptionError = "badge bg-danger";

    private void FormSettingUI()
    {
        string UiName, UiCaption, UiTypePrefix, UiVisiblestr = "";
        int UiType = 0, FormSubID = 0, UiRecNo = 0, UiDefaultValue = 0;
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

            UiDefaultValue = 0;
            if (row["DefaultValue"] != DBNull.Value && int.TryParse(row["DefaultValue"]?.ToString(), out var defaultValue))
                UiDefaultValue = defaultValue;


            if (UiName == "DrTechAssist")
            {
                uiPageDrTechAssistCaption = UiCaption;
                uiPageDrTechAssistRequired = UiRequired;
                uiPageDateVisible = UiVisible;
                uiRegTechPersDefaultValue = UiDefaultValue;
            }

            if (UiName == "PageDate")
            {
                uiPageDateCaption = UiCaption;
                uiPageDateRequired = UiRequired;
                uiPageDateVisible = UiVisible;
            }

            if (UiName == "PageDate2")
            {
                uiPageDate2Caption = UiCaption;
                uiPageDate2Required = UiRequired;
                uiPageDate2Visible = UiVisible;
            }

            if (UiName == "PageDate3")
            {
                uiPageDate3Caption = UiCaption;
                uiPageDate3Required = UiRequired;
                uiPageDate3Visible = UiVisible;
            }

            if (UiName == "PageIsEmerg")
            {
                uiPageIsEmergCaption = UiCaption;
                uiPageIsEmergRequired = UiRequired;
                uiPageIsEmergVisible = UiVisible;
            }

            if (UiName == "PageService")
            {
                uiPageServiceCaption = UiCaption;
                uiPageServiceRequired = UiRequired;
                uiPageServiceVisible = UiVisible;
                uiPageServiceDefaultValue = UiDefaultValue;
            }

            if (UiName == "ServiceRegDr")
            {
                uiServiceRegDrCaption = UiCaption;
                uiServiceRegDrRequired = UiRequired;
                uiServiceRegDrVisible = UiVisible;
                uiRegDrDefaultValue = UiDefaultValue;
            }

            if (UiName == "ServiceRegPersID")
            {
                uiServiceRegPersIDCaption = UiCaption;
                uiServiceRegPersIDRequired = UiRequired;
                uiServiceRegPersIDVisible = UiVisible;
            }


            if (UiName == "ServiceRegPersID2")
            {
                uiServiceRegPersID2Caption = UiCaption;
                uiServiceRegPersID2Required = UiRequired;
                uiServiceRegPersID2Visible = UiVisible;
            }


            if (UiName == "ServiceRegIsOIC")
            {
                uiServiceRegIsOICCaption = UiCaption;
                uiServiceRegIsOICRequired = UiRequired;
                uiServiceRegIsOICVisible = UiVisible;
            }
        }
    }

    #endregion

    #region Validation

    protected string CaptionPageDateCss,
        CaptionPageDate2Css,
        CaptionPageDate3Css,
        CaptionPageTechCss,
        CaptionRegDrCss,
        CaptionPageDrTechAssistCss,
        CaptionPageIsEmergCss,
        CaptionServiceRegDrCss,
        CaptionServiceRegPersIDCss,
        CaptionServiceRegPersID2Css,
        CaptionServiceRegIsOICCss,
        CaptionServiceCss;

    protected bool CheckValidation()
    {
        var isValid = true;

        CaptionPageDateCss = "";
        CaptionPageDate2Css = "";
        CaptionPageDate3Css = "";
        CaptionPageTechCss = "";
        CaptionRegDrCss = "";
        CaptionPageDrTechAssistCss = "";
        CaptionPageIsEmergCss = "";
        CaptionServiceRegDrCss = "";
        CaptionServiceRegPersIDCss = "";
        CaptionServiceRegPersID2Css = "";
        CaptionServiceRegIsOICCss = "";
        CaptionServiceCss = "";

        if (!_IsDrug)
        {
            if (uiServiceRegDrRequired && _dr.DrID == 0)
            {
                CaptionRegDrCss = _appHtml.ClassChange(CaptionRegDrCss, _ClassCaptionError, true);
                isValid = false;
            }

            if (uiServiceRegPersIDRequired && _personnel.PersID == 0)
            {
                CaptionServiceRegPersIDCss = _appHtml.ClassChange(CaptionServiceRegPersIDCss, _ClassCaptionError, true);
                isValid = false;
            }
        }

        if (_selService.ServiceCode == 0)
        {
            CaptionServiceCss = _appHtml.ClassChange(CaptionServiceCss, _ClassCaptionError, true);
            isValid = false;
        }

        return isValid;
    }

    #endregion
}
