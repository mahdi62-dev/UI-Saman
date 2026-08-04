using System.Globalization;
using API.APP;
using BLL.Models;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Pages.Lab;

public partial class LabAnswer : ComponentBase
{
    private readonly BLL.Lab.LabAnswer _bllLabAnswer = new();
    private readonly BLL.ADR _bllADR = new();
    private readonly Dictionary<string, List<BLL.Models.ADR>> _answerOptionCache = new(StringComparer.OrdinalIgnoreCase);

    protected LabAnswerHeader _header = new();
    protected LabWorkListItem? _selectedWorkItem;
    protected List<LabWorkListItem> _workList = new();
    protected List<LabAnswerItem> _itemList = new();
    protected List<LabTestFilterItem> _testFilterList = new();
    protected IGrid MyGrid { get; set; }
    protected int _GridPageSize { get; set; } = 20;
    protected string _message = "";
    protected bool _messageIsError;
    protected bool _GridInfoPopupVisible;
    protected string _GridInfoText = "";
    private int _messageVersion;
    protected byte _savedReportStatus = 0;
    protected string _Date1 = "";
    protected string _Date2 = "";
    protected string _SearchText = "";
    protected int _StatusFilter = -1;
    protected int _FinancialFilter = -1;
    protected int _FilterServiceCode = 0;

    protected bool HasSelectedPatient => _selectedWorkItem is not null;
    protected bool IsPersistedFinal => _savedReportStatus == 1;
    protected bool IsPersistedCanceled => _savedReportStatus == 4;
    protected bool IsLocked => (_savedReportStatus == 1 || _savedReportStatus == 4) && _header.ReportStatus == _savedReportStatus;
    protected bool CanEditResults => !IsLocked;
    protected bool CanSave => _selectedWorkItem is not null && _itemList.Any() && (!IsLocked || _header.ReportStatus != _savedReportStatus);
    protected string PatientCaption => _selectedWorkItem is not null
        ? $"{_selectedWorkItem.PatientFullName} / کد پذیرش: {_selectedWorkItem.EncID} / کد ملی: {_selectedWorkItem.NationalCode}"
        : "لیست کاری آزمایشگاه";

    protected List<LabStatusItem> _statusList = new()
    {
        new LabStatusItem { Value = (byte)0, Text = "پیش‌نویس" },
        new LabStatusItem { Value = (byte)1, Text = "نهایی" },
        new LabStatusItem { Value = (byte)2, Text = "اصلاح‌شده" },
        new LabStatusItem { Value = (byte)4, Text = "ابطال‌شده" }
    };

    protected List<LabFilterItem> _statusFilterList = new()
    {
        new LabFilterItem { Value = -1, Text = "همه وضعیت‌ها" },
        new LabFilterItem { Value = 255, Text = "ثبت نشده" },
        new LabFilterItem { Value = 0, Text = "پیش‌نویس" },
        new LabFilterItem { Value = 1, Text = "نهایی" },
        new LabFilterItem { Value = 2, Text = "اصلاح‌شده" },
        new LabFilterItem { Value = 4, Text = "ابطال‌شده" }
    };

    protected List<LabFilterItem> _financialFilterList = new()
    {
        new LabFilterItem { Value = -1, Text = "همه" },
        new LabFilterItem { Value = 0, Text = "تسویه" },
        new LabFilterItem { Value = 1, Text = "دارای مانده" }
    };

    protected override void OnInitialized()
    {
        var appSDate = new SDate();
        _Date1 = appSDate.ShamsiDate() + " 00:00";
        _Date2 = appSDate.ShamsiDate() + " 23:59";
        LoadTestFilterList();
        LoadWorkList();
    }

    protected void LoadTestFilterList()
    {
        _testFilterList = new List<LabTestFilterItem>
        {
            new LabTestFilterItem { ServiceCode = 0, TestName = "همه آزمایش‌ها" }
        };

        try
        {
            _testFilterList.AddRange(_bllLabAnswer.TestFilterList(_Date1, _Date2));
        }
        catch
        {
            // فیلتر آزمایش فقط برای سهولت جوابدهی است؛ خطای آن نباید صفحه را متوقف کند.
        }
    }

    protected void LoadWorkList()
    {
        ClearMessage();
        LoadTestFilterList();
        _workList = _bllLabAnswer.WorkList(0, _Date1, _Date2, _SearchText, _StatusFilter, _FinancialFilter, _FilterServiceCode);
    }

    protected void DoNew()
    {
        ClearMessage();

        if (_selectedWorkItem is null)
        {
            ShowMessage("ابتدا یک درخواست آزمایش از لیست کاری انتخاب نمائید.", true);
            return;
        }

        var appSDate = new SDate();
        var now = DateTime.Now;
        var nowText = appSDate.ShamsiDate() + " " + now.ToString("HH:mm");

        _savedReportStatus = 0;
        _header = new LabAnswerHeader
        {
            EncID = _selectedWorkItem.EncID,
            PatientID = _selectedWorkItem.PatientID,
            PageID = _selectedWorkItem.PageID,
            ResultDate = nowText,
            SampleDate = nowText,
            ReportStatus = 0,
            RemainAmount = _selectedWorkItem.RemainAmount,
            CenterID = _AppDataState.Center.CenterID > 0 ? _AppDataState.Center.CenterID : 1
        };

        _itemList = _bllLabAnswer.LoadItems(0, _selectedWorkItem.PageID);
    }

    private void WorkListRowClick(GridRowClickEventArgs e)
    {
        var pageID = Convert.ToInt32(e.Grid.GetRowValue(e.VisibleIndex, "PageID"));
        _selectedWorkItem = _workList.FirstOrDefault(x => x.PageID == pageID);
        ClearMessage();

        if (_selectedWorkItem is null) return;

        LoadSelectedPage(_selectedWorkItem.PageID, _selectedWorkItem.LabResultID);
    }

    private void LoadSelectedPage(int pageID, int labResultID)
    {
        if (labResultID > 0)
        {
            _header = _bllLabAnswer.HeaderCRUD(new LabAnswerHeader
            {
                CRUD = 1,
                FuncType = 1,
                LabResultID = labResultID,
                PageID = pageID
            }).FirstOrDefault(x => x.LabResultID == labResultID) ?? new LabAnswerHeader();

            _savedReportStatus = _header.ReportStatus;
            _itemList = _bllLabAnswer.LoadItems(labResultID, pageID);
        }
        else
        {
            DoNew();
        }
    }

    protected void DoSave()
    {
        if (!CheckValidation()) return;

        var currentPageID = _header.PageID > 0 ? _header.PageID : _selectedWorkItem?.PageID ?? 0;
        var currentWorkItem = _selectedWorkItem;
        var targetStatus = _header.ReportStatus;

        try
        {
            // برای نهایی/ابطال ابتدا هدر با وضعیت موقت ذخیره می‌شود تا آیتم‌های همین فرم ذخیره شوند،
            // سپس وضعیت نهایی/ابطال روی هدر اعمال می‌گردد. این کار مانع گیرکردن در وضعیت اصلاحی می‌شود.
            var headerSaveStatus = (targetStatus == 1 || targetStatus == 4) ? (_savedReportStatus == 2 ? (byte)2 : (byte)0) : targetStatus;
            _header.ReportStatus = headerSaveStatus;
            _header.CRUD = _header.LabResultID == 0 ? 0 : 2;
            _header.UserPersID = _AppDataState.Oper.OperPersID;
            _header.CenterID = _AppDataState.Center.CenterID > 0 ? _AppDataState.Center.CenterID : 1;

            var savedHeader = _bllLabAnswer.HeaderCRUD(_header).FirstOrDefault();
            if (savedHeader != null)
                _header = savedHeader;

            var itemsToSave = targetStatus == 1
                ? _itemList.AsEnumerable()
                : targetStatus == 4
                    ? Enumerable.Empty<LabAnswerItem>()
                    : _itemList.Where(x => !string.IsNullOrWhiteSpace(x.ResultValue) || !string.IsNullOrWhiteSpace(x.Note));

            foreach (var item in itemsToSave)
            {
                item.CRUD = 20;
                item.LabResultID = _header.LabResultID;
                item.UserPersID = _AppDataState.Oper.OperPersID;
                _bllLabAnswer.ItemCRUD(item);
            }

            if (targetStatus != headerSaveStatus)
            {
                _header.ReportStatus = targetStatus;
                _header.CRUD = 2;
                savedHeader = _bllLabAnswer.HeaderCRUD(_header).FirstOrDefault();
                if (savedHeader != null)
                    _header = savedHeader;
            }

            _savedReportStatus = _header.ReportStatus;
            _itemList = _bllLabAnswer.LoadItems(_header.LabResultID, _header.PageID);

            LoadWorkList();
            var refreshedWorkItem = _workList.FirstOrDefault(x => x.PageID == currentPageID);
            if (refreshedWorkItem is not null)
            {
                _selectedWorkItem = refreshedWorkItem;
                _selectedWorkItem.LabResultID = _header.LabResultID;
            }
            else if (currentWorkItem is not null)
            {
                currentWorkItem.LabResultID = _header.LabResultID;
                _selectedWorkItem = currentWorkItem;
            }

            ShowMessage("جواب آزمایش با موفقیت ذخیره شد و لیست کاری با آخرین وضعیت به‌روز شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در ذخیره جواب آزمایش: " + ex.Message, true);
        }
    }


    private bool CheckValidation()
    {
        if (_selectedWorkItem is null)
        {
            ShowMessage("درخواست آزمایش انتخاب نشده است.", true);
            return false;
        }

        if (string.IsNullOrWhiteSpace(_header.ResultDate))
        {
            ShowMessage("تاریخ جواب را وارد نمائید.", true);
            return false;
        }

        if (_header.ReportStatus == 1 && _selectedWorkItem.RemainAmount > 0)
        {
            ShowMessage("بیمار دارای مانده مالی است و امکان نهایی کردن جواب آزمایش وجود ندارد.", true);
            return false;
        }

        if (_header.ReportStatus == 4 && _selectedWorkItem.RemainAmount <= 0)
        {
            ShowMessage("بیمار تسویه است و امکان ابطال جواب آزمایش وجود ندارد.", true);
            return false;
        }

        if (_header.ReportStatus == 4)
            return true;

        if (_header.ReportStatus == 1 && _itemList.Any(x => string.IsNullOrWhiteSpace(x.ResultValue)))
        {
            ShowMessage("برای نهایی کردن جواب، باید برای همه آزمایش‌ها نتیجه ثبت شود.", true);
            return false;
        }

        return ValidateResultItems();
    }


    protected void DoUnfinalize()
    {
        if (_header.LabResultID <= 0)
        {
            ShowMessage("ابتدا جواب آزمایش مورد نظر را انتخاب نمائید.", true);
            return;
        }

        _header.ReportStatus = 2;
        ShowMessage("وضعیت به اصلاح‌شده تغییر کرد. برای اعمال تغییر، دکمه ذخیره را بزنید؛ سپس جواب را اصلاح و دوباره نهایی کنید.", false);
    }


    protected void DoPrint()
    {
        if (_selectedWorkItem?.RemainAmount > 0 || _header.RemainAmount > 0)
        {
            ShowMessage("بیمار دارای مانده مالی است و امکان چاپ/تحویل جواب وجود ندارد.", true);
            return;
        }

        ShowMessage("چاپ جواب آزمایش در مرحله بعد به گزارش رسمی متصل می‌شود.", false);
    }


    protected List<BLL.Models.ADR> GetAnswerOptions(string adName)
    {
        if (string.IsNullOrWhiteSpace(adName)) return new List<BLL.Models.ADR>();

        var key = adName.Trim();
        if (_answerOptionCache.TryGetValue(key, out var cached)) return cached;

        try
        {
            cached = _bllADR.GetAdrListHIS(key).Where(x => !x.isDisable).OrderBy(x => x.SortID).ThenBy(x => x.ID).ToList();
        }
        catch
        {
            cached = new List<BLL.Models.ADR>();
        }

        _answerOptionCache[key] = cached;
        return cached;
    }

    private bool ValidateResultItems()
    {
        foreach (var item in _itemList.Where(x => !string.IsNullOrWhiteSpace(x.ResultValue)))
        {
            if (item.AnswerType == 2)
            {
                var valueText = item.ResultValue.Trim().Replace(',', '.');
                if (!double.TryParse(valueText, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
                {
                    ShowMessage($"جواب آزمایش «{item.ItemName}» باید عددی/اعشاری باشد.", true);
                    return false;
                }

                if (item.ResultMin.HasValue && number < item.ResultMin.Value)
                {
                    ShowMessage($"جواب آزمایش «{item.ItemName}» از حداقل مجاز کمتر است.", true);
                    return false;
                }

                if (item.ResultMax.HasValue && number > item.ResultMax.Value)
                {
                    ShowMessage($"جواب آزمایش «{item.ItemName}» از حداکثر مجاز بیشتر است.", true);
                    return false;
                }
            }

            if (item.AnswerType == 3 && !string.IsNullOrWhiteSpace(item.AnswerListADName))
            {
                var options = GetAnswerOptions(item.AnswerListADName);
                if (options.Any() && !options.Any(x => string.Equals(x.Name, item.ResultValue, StringComparison.OrdinalIgnoreCase)))
                {
                    ShowMessage($"جواب آزمایش «{item.ItemName}» باید از لیست انتخابی تعریف‌شده انتخاب شود.", true);
                    return false;
                }
            }
        }

        return true;
    }


    protected void ShowGridInfo()
    {
        _GridInfoText = BuildGridInfoText();
        _GridInfoPopupVisible = true;
    }

    private string BuildGridInfoText()
    {
        if (!_itemList.Any())
            return "آزمایشی برای نمایش وجود ندارد.";

        var notAnswered = _itemList
            .Where(x => string.IsNullOrWhiteSpace(x.ResultValue))
            .GroupBy(x => string.IsNullOrWhiteSpace(x.CategoryName) ? "بدون گروه" : x.CategoryName)
            .Select(g => "• " + g.Key + ": " + string.Join("، ", g.Select(x => x.ItemName)))
            .ToList();

        var nl = Environment.NewLine;
        var text = "راهنمای رنگ‌های گرید:" + nl +
                   "• آبی روشن: آزمایشی که جواب آن ثبت شده است." + nl +
                   "• خاکستری روشن: جواب نهایی و قفل‌شده است." + nl +
                   "• قرمز روشن: جواب ابطال‌شده است." + nl +
                   "• عنوان گروه سبز: همه آزمایش‌های آن گروه جواب دارند." + nl +
                   "• عنوان گروه قرمز: حداقل یک آزمایش در آن گروه هنوز جواب ندارد.";

        if (notAnswered.Any())
            text += nl + nl + "آزمایش‌های بدون جواب:" + nl + string.Join(nl, notAnswered);
        else
            text += nl + nl + "همه آزمایش‌های این پذیرش جواب دارند.";

        return text;
    }


    private bool IsCategoryComplete(string categoryName)
    {
        var name = string.IsNullOrWhiteSpace(categoryName) ? "بدون گروه" : categoryName;
        var items = _itemList.Where(x => (string.IsNullOrWhiteSpace(x.CategoryName) ? "بدون گروه" : x.CategoryName) == name).ToList();
        return items.Any() && items.All(x => !string.IsNullOrWhiteSpace(x.ResultValue));
    }

    private string GetCategoryFromGroupRow(GridCustomizeElementEventArgs e)
    {
        try
        {
            return Convert.ToString(e.Grid.GetRowValue(e.VisibleIndex, "CategoryName")) ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    private async Task OnItemEditModelSaving(GridEditModelSavingEventArgs e)
    {
        if (IsLocked)
        {
            e.Cancel = true;
            return;
        }

        if (!e.IsNew)
            e.CopyChangesToDataItem();
    }

    private void ItemsGrid_CustomizeElement(GridCustomizeElementEventArgs e)
    {
        if (MyGrid == null || e.VisibleIndex < 0) return;

        if (e.ElementType.ToString().Contains("Group", StringComparison.OrdinalIgnoreCase))
        {
            var categoryName = GetCategoryFromGroupRow(e);
            if (!string.IsNullOrWhiteSpace(categoryName))
                e.CssClass = IsCategoryComplete(categoryName) ? "lab-category-complete" : "lab-category-incomplete";
            return;
        }

        if (e.ElementType != GridElementType.DataRow) return;

        try
        {
            var sridObj = MyGrid.GetRowValue(e.VisibleIndex, "SRID");
            if (sridObj == null) return;

            var srid = Convert.ToInt32(sridObj);
            var item = _itemList.FirstOrDefault(x => x.SRID == srid);
            if (item is null) return;

            if (_header.ReportStatus == 4)
                e.CssClass = "lab-canceled-row";
            else if (IsLocked)
                e.CssClass = "lab-final-row";
            else if (!string.IsNullOrWhiteSpace(item.ResultValue))
                e.CssClass = "lab-answered-row";
        }
        catch
        {
            // فقط رنگ‌بندی ردیف است؛ نباید روند صفحه را متوقف کند.
        }
    }

    private void ShowMessage(string message, bool isError)
    {
        _message = message;
        _messageIsError = isError;
        ScheduleMessageAutoClear();
    }

    private void ScheduleMessageAutoClear()
    {
        var version = ++_messageVersion;
        _ = Task.Run(async () =>
        {
            await Task.Delay(TimeSpan.FromSeconds(5));
            await InvokeAsync(() =>
            {
                if (version != _messageVersion || string.IsNullOrWhiteSpace(_message)) return;
                _message = "";
                _messageIsError = false;
                StateHasChanged();
            });
        });
    }

    private void ClearMessage()
    {
        _messageVersion++;
        _message = "";
        _messageIsError = false;
    }

    public class LabStatusItem
    {
        public byte Value { get; set; }
        public string Text { get; set; } = "";
    }

    public class LabFilterItem
    {
        public int Value { get; set; }
        public string Text { get; set; } = "";
    }

    [Inject] private IJSRuntime JSRuntime { get; set; }
    [Inject] protected NavigationManager NavigationManager { get; set; }
    [Inject] protected AppDataState _AppDataState { get; set; }
}
