using BLL.Models;
using Microsoft.AspNetCore.Components;
using UI.APK;

namespace UI.Components.Shared.UC.Def;

public partial class EncToolbarAccessSetting : ComponentBase
{
    private readonly BLL.EncToolbarAccessBLL _bll = new();
    private readonly BLL.ADR _bllADR = new();

    // چون در همین namespace کامپوننتی به نام ADR داریم، مدل ADR باید کامل نوشته شود.
    protected List<BLL.Models.ADR> _modList = new();
    protected List<EncToolbarAccess> _items = new();
    protected int _selectedModID = 10;
    protected int _selectedDepID;
    protected string _message = "";
    protected bool _messageIsError;
    private int _messageVersion;

    protected bool CanSave => _selectedModID > 0 && _items.Any();

    private static readonly List<EncToolbarCatalogItem> Catalog = new()
    {
        new() { ActionNameEn = "Toolbar.Enc.Profile", Caption = "پروفایل", SortID = 1 },
        new() { ActionNameEn = "Toolbar.Enc.New", Caption = "پذیرش", SortID = 2 },
        new() { ActionNameEn = "Toolbar.Enc.Page", Caption = "ثبت سرویس", SortID = 3 },
        new() { ActionNameEn = "Toolbar.Enc.Sch", Caption = "نوبت‌دهی", SortID = 4 },
        new() { ActionNameEn = "Toolbar.Enc.Search", Caption = "لیست مراجعین", SortID = 5 },
        new() { ActionNameEn = "Toolbar.Enc.Attach", Caption = "اسکن مدارک", SortID = 6 },
        new() { ActionNameEn = "Toolbar.Enc.LabAnswer", Caption = "جوابدهی آزمایشات", SortID = 7 },
        new() { ActionNameEn = "Toolbar.Enc.LabHistory", Caption = "سوابق آزمایشات بیمار", SortID = 8 },
        new() { ActionNameEn = "Toolbar.Enc.DrDesk", Caption = "دسکتاپ پزشک", SortID = 9 },
        new() { ActionNameEn = "Toolbar.Enc.WebPanel", Caption = "پنل وب پزشک", SortID = 10 },

        // تولبار صفحه بخش بستری
        new() { ActionNameEn = "Toolbar.InpatientWard.Refresh", Caption = "بخش بستری - بارگذاری", SortID = 101 },
        new() { ActionNameEn = "Toolbar.InpatientWard.FinalAdmission", Caption = "بخش بستری - تایید نهایی پذیرش", SortID = 102 },
        new() { ActionNameEn = "Toolbar.InpatientWard.Service", Caption = "بخش بستری - ثبت خدمت", SortID = 103 },
        new() { ActionNameEn = "Toolbar.InpatientWard.Drug", Caption = "بخش بستری - دارو و لوازم", SortID = 103 },
        new() { ActionNameEn = "Toolbar.InpatientWard.Order", Caption = "بخش بستری - اوردر پزشک", SortID = 104 },
        new() { ActionNameEn = "Toolbar.InpatientWard.Vital", Caption = "بخش بستری - علائم حیاتی", SortID = 105 },
        new() { ActionNameEn = "Toolbar.InpatientWard.NursingNote", Caption = "بخش بستری - یادداشت پرستاری", SortID = 106 },
        new() { ActionNameEn = "Toolbar.InpatientWard.TransferBed", Caption = "بخش بستری - جابجایی تخت", SortID = 107 },
        new() { ActionNameEn = "Toolbar.InpatientWard.Profile", Caption = "بخش بستری - پرونده بیمار", SortID = 108 }
    };

    protected override void OnInitialized()
    {
        LoadModList();
        LoadSettings();
    }

    private IEnumerable<EncToolbarCatalogItem> GetCatalogForSelectedMod()
    {
        var isInpatientWardMod = _selectedModID == 8;

        return Catalog.Where(x =>
        {
            var isInpatientWardToolbarItem = x.ActionNameEn.StartsWith("Toolbar.InpatientWard.", StringComparison.OrdinalIgnoreCase);

            // آیتم‌های «بخش بستری - ...» فقط در تنظیمات تولبار ModID=8 نمایش داده شوند.
            if (isInpatientWardToolbarItem)
                return isInpatientWardMod;

            // آیتم‌های عمومی Enc در همه مودهای عملیاتی، از جمله بخش بستری، مثل قبل نمایش داده شوند.
            // آیتم‌های اختصاصی بخش بستری هم فقط برای ModID=8 اضافه می‌شوند.
            return true;
        });
    }

    private void LoadModList()
    {
        try
        {
            _modList = _bllADR.GetAdrListHIS("Mod")
                .Where(x => !x.isDisable)
                .OrderBy(x => x.ID)
                .ToList();
        }
        catch
        {
            _modList = new List<BLL.Models.ADR>();
        }
    }

    protected void OnModChanged(int value)
    {
        _selectedModID = value;
        LoadSettings();
    }

    protected void LoadSettings()
    {
        if (_selectedModID <= 0)
        {
            _items = new List<EncToolbarAccess>();
            ShowMessage("واحد مورد نظر را انتخاب نمائید.", true);
            return;
        }

        try
        {
            var saved = _bll.Load(_selectedModID, _selectedDepID);

            _items = GetCatalogForSelectedMod().OrderBy(x => x.SortID).Select(c =>
            {
                var exact = saved.FirstOrDefault(x => x.DepID == _selectedDepID && x.ActionNameEn == c.ActionNameEn)
                         ?? saved.FirstOrDefault(x => x.DepID == 0 && x.ActionNameEn == c.ActionNameEn);

                return new EncToolbarAccess
                {
                    EncToolbarAccessID = exact?.EncToolbarAccessID ?? 0,
                    ModID = _selectedModID,
                    DepID = _selectedDepID,
                    ActionNameEn = c.ActionNameEn,
                    Caption = exact?.Caption ?? c.Caption,
                    IsVisible = exact?.IsVisible ?? true,
                    IsDisable = exact?.IsDisable ?? false,
                    CenterID = _AppDataState.Center.CenterID > 0 ? _AppDataState.Center.CenterID : 1
                };
            }).ToList();

            ShowMessage("تنظیمات تولبار بارگذاری شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در بارگذاری تنظیمات تولبار: " + ex.Message, true);
        }
    }

    protected void OnVisibleChanged(EncToolbarAccess item, bool value)
    {
        item.IsVisible = value;
        StateHasChanged();
    }

    protected void OnDisableChanged(EncToolbarAccess item, bool value)
    {
        item.IsDisable = value;
        StateHasChanged();
    }

    protected void DoSave()
    {
        try
        {
            foreach (var item in _items)
            {
                item.ModID = _selectedModID;
                item.DepID = _selectedDepID;
                item.CenterID = _AppDataState.Center.CenterID > 0 ? _AppDataState.Center.CenterID : 1;
                item.UserPersID = _AppDataState.Oper.OperPersID;
                _bll.Save(item);
            }

            LoadSettings();
            ShowMessage("تنظیمات دسترسی تولبار با موفقیت ذخیره شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در ذخیره تنظیمات تولبار: " + ex.Message, true);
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

    [Inject] protected AppDataState _AppDataState { get; set; }
}
