using API.APP;
using BLL.Models;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace UI.Components.Shared.UC.Def;

public partial class LabReferenceSetting : ComponentBase
{
    private readonly BLL.Lab.LabReference _bll = new();
    private readonly BLL.ADR _bllADR = new();
    protected LabReference _ref = new();
    protected List<LabReference> _refList = new();
    protected List<AD> _answerListAdList = new();
    protected bool _IsEnabled;
    protected bool _RefPopupVisible;
    protected string _RefPopupHeader = "تنظیمات تست آزمایشگاه";
    protected string _message = "";
    protected bool _messageIsError;
    private int _messageVersion;
    protected IGrid MyGrid { get; set; }
    protected int _GridPageSize { get; set; } = 10;
    protected bool CanRenewSelected => _ref.LabRefID > 0 && string.IsNullOrWhiteSpace(_ref.EndDate);
    private bool _GridPageSizeUpdatePending = true;

    protected List<GenderItem> _genderList = new()
    {
        new GenderItem { Value = (byte)0, Text = "همه" },
        new GenderItem { Value = (byte)1, Text = "مرد" },
        new GenderItem { Value = (byte)2, Text = "زن" }
    };

    protected List<AnswerTypeItem> _answerTypeList = new()
    {
        new AnswerTypeItem { Value = (byte)1, Text = "متنی" },
        new AnswerTypeItem { Value = (byte)2, Text = "عدد اعشاری" },
        new AnswerTypeItem { Value = (byte)3, Text = "لیست انتخابی" }
    };

    protected override void OnInitialized()
    {
        LoadAnswerListDefinitions();
        Load();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender || _GridPageSizeUpdatePending)
        {
            _GridPageSizeUpdatePending = false;
            await Task.Delay(80);
            await UpdateGridPageSizeAsync();
        }
    }

    protected void LoadAnswerListDefinitions()
    {
        try
        {
            _answerListAdList = _bllADR.GetAdList(0)
                .Where(x => !x.isDisable && x.Name.StartsWith("LabResult_", StringComparison.OrdinalIgnoreCase))
                .OrderBy(x => x.Name)
                .ToList();
        }
        catch
        {
            _answerListAdList = new List<AD>();
        }
    }

    private void ReloadReferenceList()
    {
        _refList = _bll.LabReferenceCRUD(new LabReference
        {
            CRUD = 1,
            ServiceType = 3,
            ServiceCategory = 150
        });
        RequestGridPageSizeUpdate();
    }

    protected void Load()
    {
        ClearMessage();
        ReloadReferenceList();
    }

    protected void DoNew()
    {
        ClearMessage();
        var appSDate = new SDate();
        var now = DateTime.Now;
        _ref = new LabReference
        {
            ServiceType = 3,
            ServiceCategory = 150,
            Gender = 0,
            AgeFromDay = 0,
            AgeToDay = 36500,
            IsDefault = true,
            AnswerType = 1,
            UseDefaultResult = false,
            IsApproved = false,
            IsDisable = false,
            StartDate = appSDate.ShamsiDate() + " " + now.ToString("HH:mm")
        };
        _IsEnabled = true;
        _RefPopupHeader = "تست جدید آزمایشگاه";
        _RefPopupVisible = true;
    }

    protected void DoEditSelected()
    {
        ClearMessage();

        if (_ref.LabRefID <= 0)
        {
            ShowMessage("ابتدا تنظیم مورد نظر را از گرید انتخاب نمائید.", true);
            return;
        }

        _IsEnabled = true;
        _RefPopupHeader = "ویرایش تنظیم تست آزمایشگاه";
        _RefPopupVisible = true;
    }

    protected void DoNewVersion()
    {
        ClearMessage();

        if (_ref.LabRefID <= 0)
        {
            ShowMessage("ابتدا تنظیم مورد نظر را از گرید انتخاب نمائید.", true);
            return;
        }

        if (!string.IsNullOrWhiteSpace(_ref.EndDate))
        {
            ShowMessage("برای رکوردی که تاریخ پایان دارد، تعریف مجدد فعال نیست.", true);
            return;
        }

        try
        {
            var appSDate = new SDate();
            var now = DateTime.Now;
            var nowText = appSDate.ShamsiDate() + " " + now.ToString("HH:mm");

            var oldLabRefID = _ref.LabRefID;
            var serviceCode = _ref.ServiceCode;
            var serviceType = _ref.ServiceType;
            var serviceCategory = _ref.ServiceCategory;
            var gender = _ref.Gender;
            var ageFromDay = _ref.AgeFromDay;
            var ageToDay = _ref.AgeToDay;

            var newVersion = new LabReference
            {
                CRUD = 0,
                LabRefID = 0,
                ServiceID = _ref.ServiceID,
                ServiceCode = _ref.ServiceCode,
                ServiceType = _ref.ServiceType,
                ServiceCategory = _ref.ServiceCategory,
                TestCode = _ref.TestCode,
                TestNameFa = _ref.TestNameFa,
                TestNameEn = _ref.TestNameEn,
                CategoryName = _ref.CategoryName,
                Gender = _ref.Gender,
                AgeFromDay = _ref.AgeFromDay,
                AgeToDay = _ref.AgeToDay,
                Unit = _ref.Unit,
                NormalLow = _ref.NormalLow,
                NormalHigh = _ref.NormalHigh,
                CriticalLow = _ref.CriticalLow,
                CriticalHigh = _ref.CriticalHigh,
                TextRange = _ref.TextRange,
                UseDefaultResult = _ref.UseDefaultResult,
                DefaultResult = _ref.DefaultResult,
                AnswerType = _ref.AnswerType,
                AnswerListADName = _ref.AnswerListADName,
                ResultMin = _ref.ResultMin,
                ResultMax = _ref.ResultMax,
                MethodName = _ref.MethodName,
                AnalyzerName = _ref.AnalyzerName,
                KitName = _ref.KitName,
                SourceTitle = _ref.SourceTitle,
                StartDate = nowText,
                EndDate = string.Empty,
                IsDefault = _ref.IsDefault,
                IsApproved = false,
                IsDisable = false,
                CenterID = _AppDataState.Center.CenterID > 0 ? _AppDataState.Center.CenterID : 1,
                UserPersID = _AppDataState.Oper.OperPersID
            };

            _bll.LabReferenceCRUD(newVersion);
            ReloadReferenceList();
            var savedReference = _refList
                .Where(x => x.LabRefID != oldLabRefID
                         && x.ServiceCode == serviceCode
                         && x.ServiceType == serviceType
                         && x.ServiceCategory == serviceCategory
                         && x.Gender == gender
                         && x.AgeFromDay == ageFromDay
                         && x.AgeToDay == ageToDay
                         && x.StartDate == nowText)
                .OrderByDescending(x => x.LabRefID)
                .FirstOrDefault();

            if (savedReference is not null)
                _ref = savedReference;
            else
                _ref = newVersion;

            _IsEnabled = true;
            _RefPopupHeader = "تعریف مجدد تست آزمایشگاه";
            _RefPopupVisible = true;
            ShowMessage("تعریف مجدد ایجاد شد؛ رکورد قبلی با تاریخ پایان اکنون بسته شد. تغییرات را روی همین رکورد جدید انجام دهید و ذخیره کنید.", false);
            RefreshGrid();
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در تعریف مجدد: " + ex.Message, true);
        }
    }

    protected void DoSave()
    {
        if (!CheckValidation()) return;

        var isNewReference = _ref.LabRefID == 0;
        var savedLabRefID = _ref.LabRefID;
        var savedServiceCode = _ref.ServiceCode;
        var savedServiceType = _ref.ServiceType;
        var savedServiceCategory = _ref.ServiceCategory;
        var savedStartDate = _ref.StartDate;
        var savedGender = _ref.Gender;
        var savedAgeFromDay = _ref.AgeFromDay;
        var savedAgeToDay = _ref.AgeToDay;

        try
        {
            _ref.CRUD = isNewReference ? 0 : 2;
            _ref.UserPersID = _AppDataState.Oper.OperPersID;
            _ref.CenterID = _AppDataState.Center.CenterID > 0 ? _AppDataState.Center.CenterID : 1;
            _bll.LabReferenceCRUD(_ref);
            ReloadReferenceList();

            // بعد از ذخیره، گرید کامل با آخرین رنج‌ها/خدمات لود می‌شود،
            // ولی فرم بالا روی همان رکورد باقی می‌ماند تا امکان اصلاح و ذخیره مجدد وجود داشته باشد.
            var savedReference = savedLabRefID > 0
                ? _refList.FirstOrDefault(x => x.LabRefID == savedLabRefID)
                : _refList
                    .Where(x => x.ServiceCode == savedServiceCode
                             && x.ServiceType == savedServiceType
                             && x.ServiceCategory == savedServiceCategory
                             && x.Gender == savedGender
                             && x.AgeFromDay == savedAgeFromDay
                             && x.AgeToDay == savedAgeToDay
                             && x.StartDate == savedStartDate)
                    .OrderByDescending(x => x.LabRefID)
                    .FirstOrDefault();

            if (savedReference is not null)
                _ref = savedReference;

            _IsEnabled = true;
            _RefPopupVisible = true;
            _RefPopupHeader = "ویرایش تنظیم تست آزمایشگاه";
            ShowMessage(isNewReference
                ? "تنظیمات رنج مرجع با موفقیت ثبت شد. فرم روی همین رکورد باقی ماند و گرید به‌روز شد."
                : "تنظیمات رنج مرجع با موفقیت ذخیره شد. گرید با آخرین وضعیت به‌روز شد.", false);
            RefreshGrid();
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در ذخیره تنظیمات: " + ex.Message, true);
        }
    }

    protected void DoDelete()
    {
        if (_ref.LabRefID == 0)
        {
            ShowMessage("رکورد مورد نظر را انتخاب نمائید.", true);
            return;
        }

        try
        {
            _ref.CRUD = 4;
            _ref.UserPersID = _AppDataState.Oper.OperPersID;
            _bll.LabReferenceCRUD(_ref);
            ReloadReferenceList();
            _ref = new LabReference();
            _IsEnabled = false;
            _RefPopupVisible = false;
            ShowMessage("رکورد با موفقیت غیرفعال شد.", false);
            RefreshGrid();
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در حذف/غیرفعال‌سازی: " + ex.Message, true);
        }
    }

    private void OnRowClick(GridRowClickEventArgs e)
    {
        var id = Convert.ToInt32(e.Grid.GetRowValue(e.VisibleIndex, "LabRefID"));
        _ref = _refList.FirstOrDefault(x => x.LabRefID == id) ?? new LabReference();
        _IsEnabled = true;
        ClearMessage();
    }

    private bool CheckValidation()
    {
        if (_ref.ServiceCode <= 0)
        {
            ShowMessage("کد خدمت را وارد نمائید.", true);
            return false;
        }

        if (string.IsNullOrWhiteSpace(_ref.TestNameFa))
        {
            ShowMessage("نام فارسی آزمایش را وارد نمائید.", true);
            return false;
        }

        if (string.IsNullOrWhiteSpace(_ref.StartDate))
        {
            ShowMessage("تاریخ شروع اعتبار را وارد نمائید.", true);
            return false;
        }

        if (_ref.UseDefaultResult && string.IsNullOrWhiteSpace(_ref.DefaultResult))
        {
            ShowMessage("برای استفاده از جواب پیش‌فرض، مقدار پیش‌فرض را وارد نمائید.", true);
            return false;
        }

        if (_ref.AnswerType == 3 && string.IsNullOrWhiteSpace(_ref.AnswerListADName))
        {
            ShowMessage("برای نوع جواب لیست انتخابی، نام AD لیست جواب را وارد نمائید.", true);
            return false;
        }

        return true;
    }

    private void RefreshGrid()
    {
        RequestGridPageSizeUpdate();
        MyGrid?.Reload();
    }

    private void RequestGridPageSizeUpdate()
    {
        _GridPageSizeUpdatePending = true;
    }

    private async Task UpdateGridPageSizeAsync()
    {
        try
        {
            var newPageSize = await JSRuntime.InvokeAsync<int>("eval", @"
                (() => {
                    const el = document.querySelector('.lab-ref-grid-scroll');
                    if (!el) return 10;
                    const h = el.clientHeight || 0;
                    const available = Math.max(0, h - 126);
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
        catch { }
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

    public class GenderItem
    {
        public byte Value { get; set; }
        public string Text { get; set; } = "";
    }

    public class AnswerTypeItem
    {
        public byte Value { get; set; }
        public string Text { get; set; } = "";
    }

    [Inject] protected IJSRuntime JSRuntime { get; set; }
    [Inject] protected UI.APK.AppDataState _AppDataState { get; set; }
}
