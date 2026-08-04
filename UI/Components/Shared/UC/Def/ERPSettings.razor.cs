using BLL.Models;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace UI.Components.Shared.UC.Def;

public partial class ERPSettings : ComponentBase
{
    private readonly BLL.ERPSettings _bll = new();

    protected List<ErpCenterSetting> _centerList = new();
    protected List<ErpSetting> _settingList = new();
    protected List<ErpSettingConfig> _settingConfigList = new();
    protected List<ErpSettingApp> _settingAppList = new();
    protected List<ErpConfig> _configList = new();

    protected ErpCenterSetting _center = new();
    protected ErpSetting _setting = new();
    protected ErpSettingConfig _settingConfig = new();
    protected ErpSettingApp _settingApp = new();
    protected ErpConfig _config = new();

    protected string _message = "";
    protected bool _messageIsError;
    private int _messageVersion;
    protected string _centerLogoPreview = "";
    protected bool _centerCanSave;
    protected bool _settingCanSave;
    protected bool _settingConfigCanSave;
    protected bool _settingAppCanSave;
    protected bool _configCanSave;

    protected override void OnInitialized() => LoadAll();

    protected void LoadAll()
    {
        try
        {
            _centerList = _bll.CenterCRUD(new ErpCenterSetting { CRUD = 1 });
            _settingList = _bll.SettingCRUD(new ErpSetting { CRUD = 1 });
            _settingConfigList = _bll.SettingConfigCRUD(new ErpSettingConfig { CRUD = 1 });
            _settingAppList = _bll.SettingAppCRUD(new ErpSettingApp { CRUD = 1 });
            _configList = _bll.ConfigCRUD(new ErpConfig { CRUD = 1 });
            _centerCanSave = _settingCanSave = _settingConfigCanSave = _settingAppCanSave = _configCanSave = false;
            ShowMessage("اطلاعات تنظیمات با موفقیت بارگذاری شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در بارگذاری تنظیمات: " + ex.Message, true);
        }
    }

    protected void DoNewCenter()
    {
        _center = new ErpCenterSetting();
        _centerLogoPreview = "";
        _centerCanSave = true;
    }
    protected void DoNewSetting() { _setting = new ErpSetting(); _settingCanSave = true; }
    protected void DoNewSettingConfig() { _settingConfig = new ErpSettingConfig(); _settingConfigCanSave = true; }
    protected void DoNewSettingApp() { _settingApp = new ErpSettingApp(); _settingAppCanSave = true; }
    protected void DoNewConfig() { _config = new ErpConfig(); _configCanSave = true; }

    protected void DoSaveCenter() => Save("Center", () => _centerList = _bll.CenterCRUD(_center.WithCrud(_center.CenterID > 0 && _centerList.Any(x => x.CenterID == _center.CenterID) ? 2 : 0)));
    protected void DoSaveSetting() => Save("Setting", () => _settingList = _bll.SettingCRUD(_setting.WithCrud(_settingList.Any(x => x.ID == _setting.ID) ? 2 : 0)));
    protected void DoSaveSettingConfig() => Save("SettingConfig", () => _settingConfigList = _bll.SettingConfigCRUD(_settingConfig.WithCrud(_settingConfigList.Any(x => x.ID == _settingConfig.ID) ? 2 : 0)));
    protected void DoSaveSettingApp() => Save("SettingApp", () => _settingAppList = _bll.SettingAppCRUD(_settingApp.WithCrud(_settingApp.SAID > 0 ? 2 : 0)));
    protected void DoSaveConfig() => Save("Config", () => _configList = _bll.ConfigCRUD(_config.WithCrud(_configList.Any(x => x.ModID == _config.ModID && x.DepID == _config.DepID && x.ConfigID == _config.ConfigID) ? 2 : 0)));

    protected void DoDeleteCenter() => Save("Center", () => { _center.CRUD = 4; _centerList = _bll.CenterCRUD(_center); _center = new(); _centerLogoPreview = ""; _centerCanSave = false; });
    protected void DoDeleteSetting() => Save("Setting", () => { _setting.CRUD = 4; _settingList = _bll.SettingCRUD(_setting); _setting = new(); _settingCanSave = false; });
    protected void DoDeleteSettingConfig() => Save("SettingConfig", () => { _settingConfig.CRUD = 4; _settingConfigList = _bll.SettingConfigCRUD(_settingConfig); _settingConfig = new(); _settingConfigCanSave = false; });
    protected void DoDeleteSettingApp() => Save("SettingApp", () => { _settingApp.CRUD = 4; _settingAppList = _bll.SettingAppCRUD(_settingApp); _settingApp = new(); _settingAppCanSave = false; });
    protected void DoDeleteConfig() => Save("Config", () => { _config.CRUD = 4; _configList = _bll.ConfigCRUD(_config); _config = new(); _configCanSave = false; });

    private void Save(string title, Action action)
    {
        try
        {
            action();
            ShowMessage($"{title} با موفقیت ذخیره/به‌روزرسانی شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage($"خطا در عملیات {title}: " + ex.Message, true);
        }
    }

    protected void CenterRowClick(GridRowClickEventArgs e)
    {
        var id = Convert.ToInt32(e.Grid.GetRowValue(e.VisibleIndex, "CenterID"));
        _center = _centerList.FirstOrDefault(x => x.CenterID == id) ?? new();
        _centerCanSave = true;
        SetCenterLogoPreview();
    }
    protected void SettingRowClick(GridRowClickEventArgs e)
    {
        var id = Convert.ToInt32(e.Grid.GetRowValue(e.VisibleIndex, "ID"));
        _setting = _settingList.FirstOrDefault(x => x.ID == id) ?? new();
        _settingCanSave = true;
    }
    protected void SettingConfigRowClick(GridRowClickEventArgs e)
    {
        var id = Convert.ToInt32(e.Grid.GetRowValue(e.VisibleIndex, "ID"));
        _settingConfig = _settingConfigList.FirstOrDefault(x => x.ID == id) ?? new();
        _settingConfigCanSave = true;
    }
    protected void SettingAppRowClick(GridRowClickEventArgs e)
    {
        var id = Convert.ToInt32(e.Grid.GetRowValue(e.VisibleIndex, "SAID"));
        _settingApp = _settingAppList.FirstOrDefault(x => x.SAID == id) ?? new();
        _settingAppCanSave = true;
    }
    protected void ConfigRowClick(GridRowClickEventArgs e)
    {
        var modID = Convert.ToInt32(e.Grid.GetRowValue(e.VisibleIndex, "ModID"));
        var depID = Convert.ToInt32(e.Grid.GetRowValue(e.VisibleIndex, "DepID"));
        var configID = Convert.ToInt32(e.Grid.GetRowValue(e.VisibleIndex, "ConfigID"));
        _config = _configList.FirstOrDefault(x => x.ModID == modID && x.DepID == depID && x.ConfigID == configID) ?? new();
        _configCanSave = true;
    }


    protected async Task OnCenterLogoSelected(InputFileChangeEventArgs e)
    {
        var file = e.File;
        if (file is null) return;

        if (!string.Equals(file.ContentType, "image/png", StringComparison.OrdinalIgnoreCase) &&
            !file.Name.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
        {
            ShowMessage("فرمت لوگو باید PNG باشد.", true);
            return;
        }

        try
        {
            await using var stream = file.OpenReadStream(maxAllowedSize: 1024 * 1024);
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            _center.Logo = ms.ToArray();
            _centerCanSave = true;
            SetCenterLogoPreview();
            ShowMessage("لوگوی PNG انتخاب شد. برای ثبت در دیتابیس دکمه ذخیره Center را بزنید.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در خواندن فایل لوگو: " + ex.Message, true);
        }
    }

    protected void ClearCenterLogo()
    {
        _center.Logo = Array.Empty<byte>();
        _centerCanSave = true;
        _centerLogoPreview = "";
        ShowMessage("لوگو حذف شد. برای اعمال در دیتابیس دکمه ذخیره Center را بزنید.", false);
    }

    private void SetCenterLogoPreview()
    {
        _centerLogoPreview = _center.Logo is { Length: > 0 }
            ? $"data:image/png;base64,{Convert.ToBase64String(_center.Logo)}"
            : "";
    }

    private void ShowMessage(string message, bool isError)
    {
        _message = message;
        _messageIsError = isError;
        var version = ++_messageVersion;
        _ = Task.Run(async () =>
        {
            await Task.Delay(TimeSpan.FromSeconds(5));
            await InvokeAsync(() =>
            {
                if (version != _messageVersion) return;
                _message = "";
                _messageIsError = false;
                StateHasChanged();
            });
        });
    }
}

internal static class ErpCrudExtensions
{
    public static ErpCenterSetting WithCrud(this ErpCenterSetting m, int crud) { m.CRUD = crud; return m; }
    public static ErpSetting WithCrud(this ErpSetting m, int crud) { m.CRUD = crud; return m; }
    public static ErpSettingConfig WithCrud(this ErpSettingConfig m, int crud) { m.CRUD = crud; return m; }
    public static ErpSettingApp WithCrud(this ErpSettingApp m, int crud) { m.CRUD = crud; return m; }
    public static ErpConfig WithCrud(this ErpConfig m, int crud) { m.CRUD = crud; return m; }
}
