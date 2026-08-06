using BLL.Models;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;
using ADRModel = BLL.Models.ADR;

namespace UI.Components.Shared.UC.Def;

public partial class EPrescriptionMappingSetting : ComponentBase
{
    private readonly BLL.EPrescription _bll = new();
    private readonly BLL.ADR _bllAdr = new();

    protected List<ADRModel> _localItems = new();
    protected List<EPrescriptionServiceMap> _mapList = new();
    protected EPrescriptionServiceMap _map = new() { ProviderCode = "TAMIN", IsActive = true };
    protected int _filterPrescType = 1;
    protected string _message = string.Empty;
    protected bool _messageIsError;
    private int _messageVersion;
    protected bool _helpPopupVisible;
    protected bool _baseFetchPopupVisible;
    protected List<ADRModel> _baseServiceList = new();
    protected int _selectedBaseServiceID;
    protected string _baseFetchToken = string.Empty;
    protected string _baseFetchServiceType = "01";
    protected string _baseFetchResult = string.Empty;
    protected string _baseFetchMessage = string.Empty;
    protected bool _baseFetchIsError;
    protected bool _baseFetchCanSave => !string.IsNullOrWhiteSpace(_baseFetchResult) && !_baseFetchIsError && SelectedBaseService is not null;
    protected ADRModel? SelectedBaseService => _baseServiceList.FirstOrDefault(x => x.ID == _selectedBaseServiceID);

    protected bool _tokenPopupVisible;
    protected bool _taminAuthIsTest = true;
    protected bool _taminAuthUseV2 = true;
    protected string _taminClientId = "portal-js";
    protected string _taminRedirectUri = string.Empty;
    protected string _taminAudience = "1234567891";
    protected string _taminState = "saman";
    protected string _taminCodeVerifier = string.Empty;
    protected string _taminCodeChallenge = string.Empty;
    protected string _taminAuthorizeUrl = string.Empty;
    protected string _taminAuthorizationCode = string.Empty;
    protected string _taminTokenRaw = string.Empty;
    protected string _taminTokenMessage = string.Empty;
    protected bool _taminTokenIsError;

    protected List<PrescTypeOption> _prescTypeList = new()
    {
        new() { ID = 1, Name = "دارو" },
        new() { ID = 2, Name = "آزمایشگاه" },
        new() { ID = 3, Name = "تصویربرداری" },
        new() { ID = 4, Name = "فیزیوتراپی" }
    };

    protected List<ProviderCodeOption> _srvTypeList = new()
    {
        new() { Code = "01", Name = "دارویی" },
        new() { Code = "02", Name = "آزمایشگاه" },
        new() { Code = "03", Name = "رادیولوژی" },
        new() { Code = "04", Name = "سونوگرافی" },
        new() { Code = "05", Name = "CT" },
        new() { Code = "06", Name = "MRI" },
        new() { Code = "07", Name = "پزشکی هسته‌ای" },
        new() { Code = "08", Name = "رادیوتراپی" },
        new() { Code = "09", Name = "ادیومتری" },
        new() { Code = "10", Name = "گفتار درمانی" },
        new() { Code = "11", Name = "آنژیوگرافی" },
        new() { Code = "12", Name = "خدمات مکمل تشخیصی" },
        new() { Code = "13", Name = "فیزیوتراپی" },
        new() { Code = "14", Name = "سنجش تراکم استخوان" },
        new() { Code = "15", Name = "دیالیز" },
        new() { Code = "16", Name = "ویزیت" },
        new() { Code = "17", Name = "خدمات پزشکی/دندانپزشکی" },
        new() { Code = "21", Name = "پرستاری" }
    };

    protected List<ProviderCodeOption> _parTarefGrpList = new()
    {
        new() { Code = "000", Name = "نامشخص" },
        new() { Code = "001", Name = "آسیب‌شناسی" },
        new() { Code = "002", Name = "ژنتیک" },
        new() { Code = "003", Name = "گلوبال ژنتیک" },
        new() { Code = "004", Name = "تشخیص طبی" }
    };

    protected IEnumerable<ADRModel> FilteredLocalItems => _localItems.Where(x => _filterPrescType <= 0 || x.Val1 == _filterPrescType);
    protected bool CanSave => _map.LocalItemID > 0 && !string.IsNullOrWhiteSpace(_map.ProviderSrvCode) && !string.IsNullOrWhiteSpace(_map.ProviderSrvType);

    [Inject] protected AppDataState _AppDataState { get; set; } = default!;
    [Inject] protected IJSRuntime JSRuntime { get; set; } = default!;

    protected override void OnInitialized()
    {
        LoadLookups();
        Load();
    }

    private void LoadLookups()
    {
        try
        {
            var presc = _bllAdr.GetAdrListHIS("EPrescTaminPrescType");
            if (presc.Count > 0)
                _prescTypeList = presc.Select(x => new PrescTypeOption { ID = x.ID, Name = x.Name }).OrderBy(x => x.ID).ToList();

            var srv = _bllAdr.GetAdrListHIS("EPrescTaminSrvType");
            if (srv.Count > 0)
                _srvTypeList = srv.Select(x => new ProviderCodeOption { Code = x.ValStr1, Name = x.Name }).Where(x => !string.IsNullOrWhiteSpace(x.Code)).ToList();

            var grp = _bllAdr.GetAdrListHIS("EPrescTaminParTarefGrp");
            if (grp.Count > 0)
                _parTarefGrpList = grp.Select(x => new ProviderCodeOption { Code = x.ValStr1, Name = x.Name }).Where(x => !string.IsNullOrWhiteSpace(x.Code)).ToList();

            _baseServiceList = _bllAdr.GetAdrListHIS("EPrescTaminBaseService");
        }
        catch
        {
            // اگر SQL seed هنوز اجرا نشده باشد، لیست‌های پیش‌فرض کد استفاده می‌شوند.
        }
    }





    protected void ShowTokenPopup()
    {
        _tokenPopupVisible = true;
        if (string.IsNullOrWhiteSpace(_taminCodeVerifier))
            GeneratePkce();
    }

    protected void GeneratePkce()
    {
        _taminCodeVerifier = _bll.GenerateCodeVerifier();
        _taminCodeChallenge = _bll.GenerateCodeChallenge(_taminCodeVerifier);
        BuildAuthorizeUrl();
    }

    protected void BuildAuthorizeUrl()
    {
        try
        {
            _taminAuthorizeUrl = _bll.BuildTaminAuthorizeUrl(_taminAuthIsTest, _taminRedirectUri, _taminClientId, _taminCodeChallenge, _taminState);
            _taminTokenMessage = "لینک ورود ساخته شد. آن را باز کنید، پزشک در سایت تامین Login کند و سپس code برگشتی را وارد کنید.";
            _taminTokenIsError = false;
        }
        catch (Exception ex)
        {
            _taminTokenMessage = ex.Message;
            _taminTokenIsError = true;
        }
    }

    protected async Task OpenAuthorizeUrl()
    {
        if (string.IsNullOrWhiteSpace(_taminAuthorizeUrl)) BuildAuthorizeUrl();
        if (!string.IsNullOrWhiteSpace(_taminAuthorizeUrl))
            await JSRuntime.InvokeVoidAsync("open", _taminAuthorizeUrl, "_blank");
    }

    protected async Task ExchangeAuthorizationCode()
    {
        try
        {
            _taminTokenRaw = string.Empty;
            var token = await _bll.ExchangeTaminAuthorizationCodeAsync(_taminAuthIsTest, _taminRedirectUri, _taminClientId, _taminAuthorizationCode, _taminCodeVerifier, _taminAudience, _taminAuthUseV2);
            _taminTokenRaw = token.RawJson;
            _taminTokenIsError = !token.IsSuccess;
            _taminTokenMessage = token.IsSuccess
                ? $"Token دریافت شد. expires_in={token.ExpiresIn}. AccessToken به فیلد دریافت کدینگ منتقل شد."
                : token.ErrorMessage;

            if (token.IsSuccess)
                _baseFetchToken = token.AccessToken;
        }
        catch (Exception ex)
        {
            _taminTokenIsError = true;
            _taminTokenMessage = ex.Message;
        }
    }

    protected void ShowBaseFetchPopup()
    {
        if (_baseServiceList.Count == 0) LoadLookups();
        _selectedBaseServiceID = _baseServiceList.FirstOrDefault(x => x.Name.Contains("کدینگ") || x.Name.Contains("لیست انواع ریز"))?.ID
                                 ?? _baseServiceList.FirstOrDefault()?.ID ?? 0;
        _baseFetchResult = string.Empty;
        _baseFetchMessage = string.Empty;
        _baseFetchIsError = false;
        _baseFetchPopupVisible = true;
    }

    protected async Task FetchBaseCatalog()
    {
        _baseFetchResult = string.Empty;
        _baseFetchMessage = string.Empty;
        _baseFetchIsError = false;

        try
        {
            var svc = SelectedBaseService;
            if (svc == null)
            {
                _baseFetchMessage = "سرویس اطلاعات پایه را انتخاب کنید.";
                _baseFetchIsError = true;
                return;
            }

            var url = svc.ValStr2; // Test URL
            if (string.IsNullOrWhiteSpace(url)) url = svc.ValStr1;

            _baseFetchResult = await _bll.FetchTaminBaseCatalogAsync(url, _baseFetchToken, _baseFetchServiceType);
            _baseFetchMessage = "اطلاعات از سرویس تامین دریافت شد. قبل از ذخیره، پاسخ را بررسی کنید.";
        }
        catch (Exception ex)
        {
            _baseFetchIsError = true;
            _baseFetchMessage = ex.Message;
        }
    }

    protected void SaveBaseCatalog()
    {
        try
        {
            var svc = SelectedBaseService;
            if (svc == null) return;
            var count = _bll.SaveTaminBaseCatalogRaw(svc.Name, _baseFetchResult, _AppDataState.Oper.OperPersID);
            _baseFetchMessage = $"{count:N0} رکورد از پاسخ سرویس در EPrescriptionBaseCatalog ذخیره شد.";
            _baseFetchIsError = false;
        }
        catch (Exception ex)
        {
            _baseFetchMessage = "خطا در ذخیره اطلاعات پایه: " + ex.Message;
            _baseFetchIsError = true;
        }
    }

    protected void Load()
    {
        try
        {
            _localItems = _bllAdr.GetAdrList("DrPrescriptionItem", "ID > 0 AND isDisable = 0", "Val1, SortID, Name");
            _mapList = _bll.LoadServiceMaps("TAMIN");
            ShowMessage("اطلاعات نگاشت بارگذاری شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در بارگذاری نگاشت‌ها: " + ex.Message, true);
        }
    }

    protected void FilterChanged()
    {
        NewMap();
    }

    protected void NewMap()
    {
        _map = new EPrescriptionServiceMap { ProviderCode = "TAMIN", IsActive = true, ProviderSrvType = DefaultSrvType(_filterPrescType) };
    }

    protected void LocalItemRowClick(GridRowClickEventArgs e)
    {
        var itemID = Convert.ToInt32(e.Grid.GetRowValue(e.VisibleIndex, "ID"));
        var item = _localItems.FirstOrDefault(x => x.ID == itemID);
        if (item == null) return;

        var existing = _mapList.FirstOrDefault(x => x.LocalItemID == item.ID && x.ProviderCode == "TAMIN");
        if (existing != null)
        {
            _map = Clone(existing);
            return;
        }

        _map = new EPrescriptionServiceMap
        {
            ProviderCode = "TAMIN",
            LocalItemID = item.ID,
            LocalName = item.Name,
            ProviderSrvType = DefaultSrvType(item.Val1),
            ProviderParTarefGrp = item.Val1 == 2 ? "004" : string.Empty,
            IsActive = true
        };
    }

    protected void MapRowClick(GridRowClickEventArgs e)
    {
        var mapID = Convert.ToInt32(e.Grid.GetRowValue(e.VisibleIndex, "MapID"));
        var row = _mapList.FirstOrDefault(x => x.MapID == mapID);
        if (row != null) _map = Clone(row);
    }

    protected void SaveMap()
    {
        if (!CanSave)
        {
            ShowMessage("آیتم داخلی، نوع سرویس تامین و کد سرویس تامین الزامی است.", true);
            return;
        }

        try
        {
            _bll.SaveServiceMap(_map);
            Load();
            var saved = _mapList.FirstOrDefault(x => x.LocalItemID == _map.LocalItemID && x.ProviderSrvCode == _map.ProviderSrvCode);
            if (saved != null) _map = Clone(saved);
            ShowMessage("نگاشت با موفقیت ذخیره شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در ذخیره نگاشت: " + ex.Message, true);
        }
    }

    protected void DeleteMap()
    {
        if (_map.MapID <= 0) return;
        try
        {
            _bll.DeleteServiceMap(_map.MapID);
            NewMap();
            Load();
            ShowMessage("نگاشت حذف شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در حذف نگاشت: " + ex.Message, true);
        }
    }

    private static EPrescriptionServiceMap Clone(EPrescriptionServiceMap x) => new()
    {
        MapID = x.MapID,
        ProviderCode = x.ProviderCode,
        LocalItemID = x.LocalItemID,
        LocalServiceID = x.LocalServiceID,
        LocalServiceCode = x.LocalServiceCode,
        LocalServiceCategory = x.LocalServiceCategory,
        LocalName = x.LocalName,
        ProviderSrvCode = x.ProviderSrvCode,
        ProviderSrvType = x.ProviderSrvType,
        ProviderTerminology = x.ProviderTerminology,
        ProviderParTarefGrp = x.ProviderParTarefGrp,
        IsActive = x.IsActive
    };

    private static string DefaultSrvType(int prescType) => prescType switch
    {
        1 => "01",
        2 => "02",
        3 => "03",
        4 => "13",
        _ => ""
    };

    private void ShowMessage(string message, bool isError)
    {
        _message = message;
        _messageIsError = isError;
        var version = ++_messageVersion;
        _ = ClearMessageAfterDelay(version);
    }

    private async Task ClearMessageAfterDelay(int version)
    {
        await Task.Delay(5000);
        if (version != _messageVersion) return;
        _message = string.Empty;
        _messageIsError = false;
        await InvokeAsync(StateHasChanged);
    }

    protected class PrescTypeOption
    {
        public int ID { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    protected class ProviderCodeOption
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string DisplayName => string.IsNullOrWhiteSpace(Code) ? Name : $"{Code} - {Name}";
    }
}
