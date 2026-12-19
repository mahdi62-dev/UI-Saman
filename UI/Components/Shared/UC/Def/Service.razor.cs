using System.Text.RegularExpressions;
using API.APP;
using APP;
using BLL;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Shared.UC.Def;

public partial class Service : ComponentBase
{
    private const string ExportFileName = "ExportResult";

    protected MaskValid _appMaskValid = new();
    protected BLL.ADR _bllADR = new();

    protected Dep _bllDep = new();
    protected BLL.Service.Service _bllService = new();

    protected bool _IsEnabled;
    protected bool _ServicePopupVisible;
    protected bool _VersionDatePopupVisible;
    protected string _VersionOldEndDate;
    protected string _VersionNewStartDate;
    protected string _VersionServiceName = "";
    protected string _ServicePopupHeader = "فرم تعریف خدمات";
    protected BLL.Models.Service _Ser = new();
    protected List<BLL.Models.Service> _ServiceList = new();

    private List<BLL.Models.ADR> AdrServiceTypeList = new();
    private List<BLL.Models.ADR> AdrServiceCategoryList = new();
    private List<BLL.Models.ADR> AdrServicePriceTypeList = new();
    private List<BLL.Models.ADR> AdrServiceStatusList = new();
    private List<BLL.Models.ADR> AdrServiceUnit2List = new();
    private List<BLL.Models.ADR> AdrServiceUnitList = new();

    protected string errorLClassLabel = "badge bg-danger";
    protected string PageTitle = "/ تعریف خدمات";
    protected string _ServiceMessage = "";
    protected bool _ServiceMessageIsError;
    private IGrid MyGrid { get; set; }
    protected ElementReference _gridHost;
    protected int _GridPageSize { get; set; } = 20;
    private bool _GridPageSizeUpdatePending = true;

    protected override void OnInitialized()
    {
        ServiceListLoad();
        AdrServiceTypeList = _bllADR.GetAdrListSP("ServiceType");
        AdrServiceCategoryList = _bllADR.GetAdrListSP("ServiceCategory");
        AdrServicePriceTypeList = _bllADR.GetAdrListSP("ServicePriceType");
        AdrServiceUnitList = _bllADR.GetAdrListSP("Unit");
        AdrServiceUnit2List = _bllADR.GetAdrListSP("Unit");
        AdrServiceStatusList = _bllADR.GetAdrListSP("ServiceStatus");
    }


    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender || _GridPageSizeUpdatePending)
        {
            _GridPageSizeUpdatePending = false;
            await Task.Delay(50);
            await UpdateGridPageSizeAsync();
        }
    }

    private async Task UpdateGridPageSizeAsync()
    {
        try
        {
            var newPageSize = await JSRuntime.InvokeAsync<int>("eval", @"
                (() => {
                    const el = document.querySelector('.service-grid-wrap');
                    if (!el) return 20;
                    const h = el.clientHeight || 0;
                    // فضای تقریبی toolbar داخلی گرید + header/filter/pager
                    const available = Math.max(0, h - 150);
                    const rowHeight = 28;
                    const rows = Math.floor(available / rowHeight);
                    return Math.max(5, Math.min(100, rows));
                })()");

            if (newPageSize > 0 && newPageSize != _GridPageSize)
            {
                _GridPageSize = newPageSize;
                StateHasChanged();
            }
        }
        catch
        {
            // اگر اندازه‌گیری JS انجام نشد، PageSize پیش‌فرض حفظ شود.
        }
    }

    private void RequestGridPageSizeUpdate()
    {
        _GridPageSizeUpdatePending = true;
    }

    public void ServiceListLoad()
    {
        BLL.Models.Service s = new();
        s.DepID = _AppDataState.DS.DepID;
        s.FuncType = 5;
        _ServiceList = _bllService.ServiceCRUD(s);
        RequestGridPageSizeUpdate();
    }

    private void OnRowClick(GridRowClickEventArgs e)
    {
        ClearMessage();
        var serviceID = (int)e.Grid.GetRowValue(e.VisibleIndex, "ServiceID");
        _Ser = _bllService.GetServiceByID(serviceID);
        NormalizeServiceDateTime();
        _IsEnabled = true;
    }



    protected void OnServiceTypeChanged(BLL.Models.ADR item)
    {
        if (item == null) return;
        _Ser.ServiceType = item.ID;
        TrySetNextServiceCode();
    }

    protected void OnServiceCategoryChanged(BLL.Models.ADR item)
    {
        if (item == null) return;
        _Ser.ServiceCategory = Convert.ToInt16(item.ID);
        TrySetNextServiceCode();
    }

    private void TrySetNextServiceCode()
    {
        if (_Ser.ServiceID > 0) return;
        if (_Ser.ServiceType <= 0 || _Ser.ServiceCategory <= 0) return;

        try
        {
            _Ser.ServiceCode = _bllService.GetNextServiceCode(_Ser.ServiceType, _Ser.ServiceCategory);
            _ServiceMessageIsError = false;
            _ServiceMessage = "کد خدمت بعدی بر اساس نوع و گروه سرویس محاسبه شد.";
        }
        catch (Exception ex)
        {
            _ServiceMessageIsError = true;
            _ServiceMessage = "خطا در محاسبه کد خدمت بعدی: " + ex.Message;
        }
    }

    private void NormalizeServiceDateTime()
    {
        if (_Ser == null) return;

        _Ser.StartDate = NormalizeDateTimeValue(_Ser.StartDate);
        _Ser.EndDate = NormalizeDateTimeValue(_Ser.EndDate);
    }

    private static string NormalizeDateTimeValue(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return value;

        var trimmed = value.Trim();
        if (trimmed.Length >= 16) return trimmed;
        if (trimmed.Length >= 10) return trimmed.Substring(0, 10) + " 00:00";

        return trimmed;
    }

    protected void DoNew()
    {
        ClearMessage();
        var now = DateTime.Now;
        var appSDate = new SDate();

        _Ser = new BLL.Models.Service
        {
            CenterID = _AppDataState.Center.CenterID > 0 ? _AppDataState.Center.CenterID : 1,
            StartDate = appSDate.ShamsiDate() + " " + now.ToString("HH:mm"),
            EndDate = null
        };

        _IsEnabled = true;
        _ServicePopupHeader = "خدمت جدید";
        _ServicePopupVisible = true;
    }

    protected void DoEditSelected()
    {
        ClearMessage();

        if (_Ser.ServiceID <= 0)
        {
            _ServiceMessageIsError = true;
            _ServiceMessage = "ابتدا خدمت مورد نظر را از لیست انتخاب نمائید.";
            return;
        }

        _IsEnabled = true;
        _ServicePopupHeader = "ویرایش خدمت";
        _ServicePopupVisible = true;
    }


    protected void DoNewVersion()
    {
        ClearMessage();

        if (_Ser.ServiceID <= 0)
        {
            _ServiceMessageIsError = true;
            _ServiceMessage = "ابتدا خدمت مورد نظر را از لیست انتخاب نمائید.";
            return;
        }

        // عملیات ساخت نسخه قبلاً تاریخ‌ها را فوراً روی دیتابیس ثبت می‌کرد.
        // ابتدا تاریخ پایان قدیم و شروع جدید را می‌گیریم؛ مقادیر پیش‌فرض همان زمان فعلی‌اند.
        _VersionServiceName = string.IsNullOrWhiteSpace(_Ser.Name)
            ? $"کد {_Ser.ServiceCode}"
            : $"{_Ser.Name} (کد: {_Ser.ServiceCode})";
        var now = DateTime.Now;
        var nowText = new SDate().ShamsiDate() + " " + now.ToString("HH:mm");
        _VersionOldEndDate = nowText;
        _VersionNewStartDate = nowText;
        _VersionDatePopupVisible = true;
    }

    protected void CancelNewVersion() => _VersionDatePopupVisible = false;

    protected void ConfirmNewVersion()
    {
        if (string.IsNullOrWhiteSpace(_VersionOldEndDate) || string.IsNullOrWhiteSpace(_VersionNewStartDate))
        {
            _ServiceMessageIsError = true;
            _ServiceMessage = "تاریخ پایان نسخهٔ قبلی و تاریخ شروع نسخهٔ جدید را وارد کنید.";
            return;
        }

        _VersionDatePopupVisible = false;
        CreateNewVersionWithDates();
    }

    private void CreateNewVersionWithDates()
    {
        try
        {
            var oldServiceCode = _Ser.ServiceCode;
            _Ser.UserPersID = _AppDataState.Oper.OperPersID;
            _Ser.EndDate = _VersionOldEndDate;
            _Ser.StartDate = _VersionNewStartDate;
            _ServiceList = _bllService.ServiceCreateNewVersion(_Ser);

            var newService = _ServiceList
                .Where(x => x.ServiceCode == oldServiceCode && string.IsNullOrWhiteSpace(x.EndDate))
                .OrderByDescending(x => x.ServiceID)
                .FirstOrDefault();

            _Ser = newService is null ? new BLL.Models.Service() : _bllService.GetServiceByID(newService.ServiceID);
            NormalizeServiceDateTime();

            _IsEnabled = true;
            _ServicePopupHeader = "ایجاد نسخه جدید خدمت";
            _ServicePopupVisible = true;
            _ServiceMessageIsError = false;
            _ServiceMessage = "نسخه جدید خدمت ایجاد شد. تاریخ‌ها ثبت شدند؛ تغییرات مورد نظر را روی رکورد جدید انجام دهید و ذخیره کنید.";
            RefreshGrid();
        }
        catch (Exception ex)
        {
            _ServiceMessageIsError = true;
            _ServiceMessage = "خطا در ایجاد نسخه جدید خدمت: " + ex.Message;
        }
    }

    protected void DoSave()
    {
        if (!CheckValidation()) return;

        var isNewService = _Ser.ServiceID == 0;
        var savedServiceID = _Ser.ServiceID;
        var savedServiceCode = _Ser.ServiceCode;
        var savedServiceType = _Ser.ServiceType;
        var savedServiceCategory = _Ser.ServiceCategory;

        _Ser.CRUD = _Ser.ServiceID > 0 ? 2 : 0;
        _Ser.UserPersID = _AppDataState.Oper.OperPersID;
        _Ser.CenterID = _Ser.CenterID == 0 ? (_AppDataState.Center.CenterID > 0 ? _AppDataState.Center.CenterID : 1) : _Ser.CenterID;

        try
        {
            _bllService.ServiceCRUD(_Ser);
            ServiceListLoad();

            // بعد از ذخیره، گرید با آخرین وضعیت خدمات لود می‌شود،
            // اما فرم روی همان خدمت ذخیره‌شده باقی می‌ماند تا کاربر بتواند دوباره اصلاح و ذخیره کند.
            var savedService = savedServiceID > 0
                ? _ServiceList.FirstOrDefault(x => x.ServiceID == savedServiceID)
                : _ServiceList
                    .Where(x => x.ServiceCode == savedServiceCode
                             && x.ServiceType == savedServiceType
                             && x.ServiceCategory == savedServiceCategory)
                    .OrderByDescending(x => x.ServiceID)
                    .FirstOrDefault();

            if (savedService is not null)
            {
                _Ser = _bllService.GetServiceByID(savedService.ServiceID);
                NormalizeServiceDateTime();
            }

            _IsEnabled = true;
            _ServicePopupVisible = true;
            _ServicePopupHeader = isNewService ? "ویرایش خدمت ثبت‌شده" : _ServicePopupHeader;

            _ServiceMessageIsError = false;
            _ServiceMessage = isNewService
                ? "خدمت جدید با موفقیت ثبت شد. فرم روی همین خدمت باقی ماند و لیست خدمات به‌روز شد."
                : "اطلاعات خدمت با موفقیت ذخیره شد. لیست خدمات با آخرین تغییرات به‌روز شد.";

            RefreshGrid();
        }
        catch (Exception ex)
        {
            _ServiceMessageIsError = true;
            _ServiceMessage = "خطا در ذخیره خدمت: " + ex.Message;
        }
    }

    private void RefreshGrid()
    {
        RequestGridPageSizeUpdate();
        if (MyGrid == null) return;
        MyGrid.Reload();
    }

    private void ClearMessage()
    {
        _ServiceMessage = "";
        _ServiceMessageIsError = false;
    }


    private void Grid_CustomizeElement(GridCustomizeElementEventArgs e)
    {
        if (MyGrid == null || e.ElementType != GridElementType.DataRow || e.VisibleIndex < 0) return;

        try
        {
            var serviceIDObj = MyGrid.GetRowValue(e.VisibleIndex, "ServiceID");
            if (serviceIDObj == null) return;

            var serviceID = Convert.ToInt32(serviceIDObj);
            var service = _ServiceList.FirstOrDefault(x => x.ServiceID == serviceID);
            if (service == null) return;

            if (service.IsDisable)
                e.CssClass = "service-disabled-row";
            else if (string.IsNullOrWhiteSpace(service.EndDate))
                e.CssClass = "service-active-row";
            else
                e.CssClass = "service-closed-row";
        }
        catch
        {
            // فقط برای رنگ‌بندی ردیف است؛ نباید روند صفحه را متوقف کند.
        }
    }

    private void ColumnChooserButton_Click()
    {
        MyGrid.ShowColumnChooser();
    }

    private async Task ExportXlsxItem_Click()
    {
        await MyGrid.ExportToXlsxAsync(ExportFileName);
    }

    #region FormMask

    protected string KeyBoardEventHandler(KeyboardEventArgs e, Regex regEx)
    {
        string retVal = null;

        if (!regEx.IsMatch(e.Key)) e.Key = string.Empty;

        retVal += e.Key;
        return retVal;
    }

    #endregion

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion

    #region Validation

    protected string
        RequiredErrorNationalCode,
        RequiredErrorFirstName;

    protected bool CheckValidation()
    {
        ClearMessage();

        if (_Ser.ServiceType <= 0)
        {
            _ServiceMessageIsError = true;
            _ServiceMessage = "نوع سرویس را انتخاب نمائید.";
            return false;
        }

        if (_Ser.ServiceCategory <= 0)
        {
            _ServiceMessageIsError = true;
            _ServiceMessage = "گروه سرویس را انتخاب نمائید.";
            return false;
        }

        if (_Ser.ServiceCode <= 0)
        {
            TrySetNextServiceCode();

            if (_Ser.ServiceCode <= 0)
            {
                _ServiceMessageIsError = true;
                _ServiceMessage = "کد خدمت را وارد نمائید.";
                return false;
            }
        }

        if (string.IsNullOrWhiteSpace(_Ser.Name))
        {
            _ServiceMessageIsError = true;
            _ServiceMessage = "نام خدمت را وارد نمائید.";
            return false;
        }

        return true;
    }

    #endregion
}