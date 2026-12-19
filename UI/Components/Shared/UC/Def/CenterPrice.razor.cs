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

public partial class CenterPrice : ComponentBase
{
    private const string ExportFileName = "CenterPriceExport";

    protected MaskValid _appMaskValid = new();
    protected BLL.Center.CenterPrice _bllCenterPrice = new();

    protected bool _IsEnabled;
    protected bool _PopupVisible;
    protected bool _VersionDatePopupVisible;
    protected string? _VersionOldEndDate;
    protected string? _VersionNewStartDate;
    protected string _VersionItemName = "";
    protected string _PopupHeader = "تعرفه مرکز";
    protected BLL.Models.CenterPrice _Item = new();
    protected List<BLL.Models.CenterPrice> _List = new();

    protected string _Message = "";
    protected bool _MessageIsError;
    private IGrid MyGrid { get; set; }
    protected int _GridPageSize { get; set; } = 20;
    private bool _GridPageSizeUpdatePending = true;

    protected override void OnInitialized()
    {
        ListLoad();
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
                    const el = document.querySelector('.centerprice-grid-wrap');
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

    public void ListLoad()
    {
        var q = new BLL.Models.CenterPrice
        {
            CRUD = 1,
            FuncType = 0,
            CenterID = 0
        };

        _List = _bllCenterPrice.CenterPriceCRUD(q);
        NormalizeListDateTime();
        RequestGridPageSizeUpdate();
    }

    private void NormalizeListDateTime()
    {
        if (_List == null) return;
        foreach (var it in _List)
            NormalizeItemDateTime(it);
    }

    private void OnRowClick(GridRowClickEventArgs e)
    {
        ClearMessage();
        var priceId = (int)e.Grid.GetRowValue(e.VisibleIndex, "PriceId");
        _Item = _bllCenterPrice.GetByID(priceId);
        NormalizeItemDateTime(_Item);
        _IsEnabled = true;
    }

    private void NormalizeItemDateTime(BLL.Models.CenterPrice it)
    {
        if (it == null) return;
        it.StartDate = NormalizeDateTimeValue(it.StartDate);
        it.EndDate = NormalizeDateTimeValue(it.EndDate);
        it.ActionDate = NormalizeDateTimeValue(it.ActionDate);
    }

    private static string? NormalizeDateTimeValue(string? value)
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

        _Item = new BLL.Models.CenterPrice
        {
            CenterID = _AppDataState.Center.CenterID > 0 ? _AppDataState.Center.CenterID : 1,
            CenterType = 0,
            PriceType = 0,
            BasePrice = 0,
            StartDate = appSDate.ShamsiDate() + " " + now.ToString("HH:mm"),
            EndDate = null,
            ActionDate = appSDate.ShamsiDate() + " " + now.ToString("HH:mm")
        };

        _IsEnabled = true;
        _PopupHeader = "تعرفه مرکز جدید";
        _PopupVisible = true;
    }

    protected void DoEditSelected()
    {
        ClearMessage();

        if (_Item.PriceId <= 0)
        {
            _MessageIsError = true;
            _Message = "ابتدا رکورد مورد نظر را از لیست انتخاب نمائید.";
            return;
        }

        _IsEnabled = true;
        _PopupHeader = "ویرایش تعرفه مرکز";
        _PopupVisible = true;
    }

    protected void DoNewVersion()
    {
        ClearMessage();

        if (_Item.PriceId <= 0)
        {
            _MessageIsError = true;
            _Message = "ابتدا رکورد مورد نظر را از لیست انتخاب نمائید.";
            return;
        }

        _VersionItemName = !string.IsNullOrWhiteSpace(_Item.PriceTypeName)
            ? _Item.PriceTypeName
            : $"نوع قیمت {_Item.PriceType} / نوع مرکز {_Item.CenterType}";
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
            _MessageIsError = true;
            _Message = "تاریخ پایان نسخهٔ قبلی و تاریخ شروع نسخهٔ جدید را وارد کنید.";
            return;
        }

        _VersionDatePopupVisible = false;
        CreateNewVersionWithDates();
    }

    private void CreateNewVersionWithDates()
    {
        try
        {
            var oldPriceId = _Item.PriceId;
            var oldCenterType = _Item.CenterType;
            var oldPriceType = _Item.PriceType;
            var oldCenterID = _Item.CenterID;

            _Item.EndDate = _VersionOldEndDate;
            _Item.StartDate = _VersionNewStartDate;
            _List = _bllCenterPrice.CenterPriceCreateNewVersion(_Item);

            var newItem = _List
                .Where(x => x.PriceId != oldPriceId
                         && x.CenterType == oldCenterType
                         && x.PriceType == oldPriceType
                         && x.CenterID == oldCenterID
                         && string.IsNullOrWhiteSpace(x.EndDate))
                .OrderByDescending(x => x.PriceId)
                .FirstOrDefault();

            _Item = newItem is null ? new BLL.Models.CenterPrice() : _bllCenterPrice.GetByID(newItem.PriceId);
            NormalizeItemDateTime(_Item);

            _IsEnabled = true;
            _PopupHeader = "ایجاد نسخه جدید تعرفه مرکز";
            _PopupVisible = true;
            _MessageIsError = false;
            _Message = "نسخه جدید با تاریخ‌های تعیین‌شده ایجاد شد. تغییرات را روی همین رکورد انجام دهید و ذخیره کنید.";
            RefreshGrid();
        }
        catch (Exception ex)
        {
            _MessageIsError = true;
            _Message = "خطا در ایجاد نسخه جدید: " + ex.Message;
        }
    }

    protected void DoSave()
    {
        if (!CheckValidation()) return;

        var isNew = _Item.PriceId == 0;
        var savedPriceId = _Item.PriceId;
        var savedCenterType = _Item.CenterType;
        var savedPriceType = _Item.PriceType;
        var savedStartDate = _Item.StartDate;

        _Item.CRUD = _Item.PriceId > 0 ? 2 : 0;
        _Item.CenterID = _Item.CenterID == 0 ? (_AppDataState.Center.CenterID > 0 ? _AppDataState.Center.CenterID : 1) : _Item.CenterID;

        try
        {
            var result = _bllCenterPrice.CenterPriceCRUD(_Item);
            ListLoad();

            var savedId = savedPriceId;
            if (savedId <= 0)
            {
                // SP (Insert) ردیف درج‌شده را برمی‌گرداند
                savedId = result.FirstOrDefault()?.PriceId ?? 0;
            }

            var saved = savedId > 0
                ? _List.FirstOrDefault(x => x.PriceId == savedId)
                : _List
                    .Where(x => x.CenterType == savedCenterType
                             && x.PriceType == savedPriceType
                             && NormalizeDateTimeValue(x.StartDate) == NormalizeDateTimeValue(savedStartDate))
                    .OrderByDescending(x => x.PriceId)
                    .FirstOrDefault();

            if (saved is not null)
            {
                _Item = _bllCenterPrice.GetByID(saved.PriceId);
                NormalizeItemDateTime(_Item);
            }

            _IsEnabled = true;
            _PopupVisible = true;
            _PopupHeader = isNew ? "ویرایش تعرفه ثبت‌شده" : _PopupHeader;

            _MessageIsError = false;
            _Message = isNew
                ? "رکورد جدید با موفقیت ثبت شد. فرم روی همین رکورد باقی ماند و لیست به‌روز شد."
                : "اطلاعات با موفقیت ذخیره شد. لیست با آخرین تغییرات به‌روز شد.";

            RefreshGrid();
        }
        catch (Exception ex)
        {
            _MessageIsError = true;
            _Message = "خطا در ذخیره: " + ex.Message;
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
        _Message = "";
        _MessageIsError = false;
    }

    private void Grid_CustomizeElement(GridCustomizeElementEventArgs e)
    {
        if (MyGrid == null || e.ElementType != GridElementType.DataRow || e.VisibleIndex < 0) return;

        try
        {
            var priceIdObj = MyGrid.GetRowValue(e.VisibleIndex, "PriceId");
            if (priceIdObj == null) return;

            var priceId = Convert.ToInt32(priceIdObj);
            var item = _List.FirstOrDefault(x => x.PriceId == priceId);
            if (item == null) return;

            if (string.IsNullOrWhiteSpace(item.EndDate))
                e.CssClass = "centerprice-active-row";
            else
                e.CssClass = "centerprice-closed-row";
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

    protected bool CheckValidation()
    {
        ClearMessage();

        if (_Item.CenterID <= 0)
            _Item.CenterID = _AppDataState.Center.CenterID > 0 ? _AppDataState.Center.CenterID : 1;

        if (string.IsNullOrWhiteSpace(_Item.PriceTypeName))
        {
            _MessageIsError = true;
            _Message = "نام نوع قیمت را وارد نمائید.";
            return false;
        }

        if (_Item.BasePrice < 0)
        {
            _MessageIsError = true;
            _Message = "مبلغ پایه معتبر نیست.";
            return false;
        }

        return true;
    }

    #endregion
}
