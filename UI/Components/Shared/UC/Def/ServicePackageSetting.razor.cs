using BLL.Models;
using Microsoft.AspNetCore.Components;
using UI.APK;
using ModelService = BLL.Models.Service;
using ModelDep = BLL.Models.Dep;
using ServiceBLL = BLL.Service.Service;

namespace UI.Components.Shared.UC.Def;

public partial class ServicePackageSetting : ComponentBase
{
    private readonly BLL.ServicePackageSetting _bll = new();
    private readonly BLL.Dep _bllDep = new();
    private readonly BLL.InpatientBedSetting _bllBed = new();
    private readonly BLL.ADR _bllAdr = new();
    private readonly ServiceBLL _bllService = new();

    protected List<BLL.Models.ServicePackageSetting> _packageList = new();
    protected List<ServicePackageItemSetting> _itemList = new();
    protected List<ModelDep> _depList = new();
    protected List<InpWard> _wardList = new();
    protected List<BLL.Models.ADR> _serviceCategoryList = new();
    protected List<ModelService> _serviceList = new();

    protected BLL.Models.ServicePackageSetting _package = new() { PackageType = 1, StartDate = "1405/01/01 00:00" };
    protected ServicePackageItemSetting _item = new() { ServiceNum = 1 };
    protected ModelService _selectedService = new();

    protected string _message = "";
    protected bool _messageIsError;
    protected string _serviceSearchText = "";
    protected List<PackageTypeOption> _packageTypeList = new()
    {
        new PackageTypeOption { ID = 1, Name = "سرپایی" },
        new PackageTypeOption { ID = 2, Name = "بستری" }
    };

    protected bool IsOutpatient => _package.PackageType == 1;
    protected bool IsInpatient => _package.PackageType == 2;
    protected bool HasPackage => _package.PackageID > 0;

    protected override void OnInitialized()
    {
        LoadLookups();
        LoadPackages();
    }

    private void LoadLookups()
    {
        _depList = _bllDep.GetDepList()
            .Where(d => _AppDataState.HasPageDepAccess(d.DepID))
            .OrderBy(d => d.Name)
            .ToList();

        _wardList = _bllBed.WardCRUD(new InpWard { CRUD = 1 })
            .Where(w => w.IsActive && _AppDataState.HasEncDepAccess(w.DepID))
            .OrderBy(w => w.SortID)
            .ThenBy(w => w.WardName)
            .ToList();

        _serviceCategoryList = _bllAdr.GetAdrListHIS("ServiceCategory");
    }

    protected void LoadPackages()
    {
        try
        {
            _packageList = _bll.PackageList(_package.PackageType, 0, 0, true)
                .Where(p => p.PackageType == _package.PackageType)
                .Where(p => p.PackageType == 1 ? _AppDataState.HasPageDepAccess(p.DepID) : _AppDataState.HasEncDepAccess(p.DepID))
                .ToList();

            ShowMessage("لیست پکیج‌ها بارگذاری شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در بارگذاری پکیج‌ها: " + ex.Message, true);
        }
    }

    protected void NewPackage()
    {
        _package = new BLL.Models.ServicePackageSetting
        {
            PackageType = _package.PackageType <= 0 ? 1 : _package.PackageType,
            StartDate = "1405/01/01 00:00",
            IsDisable = false,
            CenterID = CenterID,
            UserPersID = UserPersID
        };
        _itemList = new();
        _item = new ServicePackageItemSetting { ServiceNum = 1 };
        _selectedService = new();
        _serviceList = new();
        _serviceSearchText = "";
    }

    protected void SelectPackage(BLL.Models.ServicePackageSetting p)
    {
        if (p == null) return;
        _package = p;
        LoadItems();
        LoadServiceList();
    }

    protected void OnPackageTypeChanged(int packageType)
    {
        _package.PackageType = packageType;
        _package.DepID = 0;
        _package.WardID = 0;
        _itemList = new();
        _serviceList = new();
        LoadPackages();
    }

    protected void OnOutpatientDepChanged(int depID)
    {
        _package.DepID = depID;
        _package.WardID = 0;
        LoadServiceList();
    }

    protected void OnWardChanged(int wardID)
    {
        _package.WardID = wardID;
        var ward = _wardList.FirstOrDefault(x => x.WardID == wardID);
        _package.DepID = ward?.DepID ?? 0;
        LoadServiceList();
    }

    protected void SavePackage()
    {
        try
        {
            if (_package.PackageType == 1 && _package.DepID <= 0)
            {
                ShowMessage("برای پکیج سرپایی، بخش سرپایی را انتخاب کنید.", true);
                return;
            }

            if (_package.PackageType == 2 && (_package.WardID <= 0 || _package.DepID <= 0))
            {
                ShowMessage("برای پکیج بستری، بخش بستری را انتخاب کنید.", true);
                return;
            }

            if (string.IsNullOrWhiteSpace(_package.PackageName))
            {
                ShowMessage("نام پکیج را وارد کنید.", true);
                return;
            }

            _package.CenterID = CenterID;
            _package.UserPersID = UserPersID;
            _package = _bll.SavePackage(_package);
            LoadPackages();
            LoadItems();
            LoadServiceList();
            ShowMessage("پکیج با موفقیت ذخیره شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در ذخیره پکیج: " + ex.Message, true);
        }
    }

    protected void DisablePackage()
    {
        if (_package.PackageID <= 0) return;
        try
        {
            _bll.DeletePackage(_package.PackageID, UserPersID);
            NewPackage();
            LoadPackages();
            ShowMessage("پکیج غیرفعال شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در غیرفعال‌سازی پکیج: " + ex.Message, true);
        }
    }

    protected void LoadItems()
    {
        if (_package.PackageID <= 0)
        {
            _itemList = new();
            return;
        }

        _itemList = _bll.ItemList(_package.PackageID, true);
        NewItem();
    }

    protected void NewItem()
    {
        _item = new ServicePackageItemSetting
        {
            ServicePakageID = _package.PackageID,
            DepID = _package.DepID,
            ServiceNum = 1,
            CenterID = CenterID,
            UserPersID = UserPersID
        };
        _selectedService = new();
    }

    protected void SelectItem(ServicePackageItemSetting item)
    {
        if (item == null) return;
        _item = item;
        _selectedService = _serviceList.FirstOrDefault(s => s.ServiceID == item.ServiceID)
                           ?? _serviceList.FirstOrDefault(s => s.ServiceCategory == item.ServiceCategory && s.ServiceCode == item.ServiceCode)
                           ?? new ModelService();
    }

    protected void LoadServiceList()
    {
        if (_package.DepID <= 0)
        {
            _serviceList = new();
            return;
        }

        var s = new ModelService
        {
            DepID = _package.DepID,
            FuncType = string.IsNullOrWhiteSpace(_serviceSearchText) ? 2 : 1,
            Name = _serviceSearchText
        };
        _serviceList = _bllService.ServiceCRUD(s);
    }

    protected void ServiceSearchChanged(ChangeEventArgs e)
    {
        _serviceSearchText = e.Value?.ToString() ?? "";
        LoadServiceList();
    }

    protected void SelectService(ModelService service)
    {
        if (service == null) return;
        _selectedService = service;
        _item.ServiceID = service.ServiceID;
        _item.ServiceCategory = service.ServiceCategory;
        _item.ServiceCode = service.ServiceCode;
        _item.ServiceName = service.Name;
        _item.DepID = _package.DepID;
    }

    protected void SaveItem()
    {
        try
        {
            if (_package.PackageID <= 0)
            {
                ShowMessage("ابتدا پکیج را ذخیره کنید.", true);
                return;
            }

            if (_item.ServiceID <= 0 && (_item.ServiceCategory <= 0 || _item.ServiceCode <= 0))
            {
                ShowMessage("خدمت زیرمجموعه را انتخاب کنید.", true);
                return;
            }

            _item.ServicePakageID = _package.PackageID;
            _item.DepID = _package.DepID;
            _item.CenterID = CenterID;
            _item.UserPersID = UserPersID;
            _item = _bll.SaveItem(_item);
            LoadItems();
            ShowMessage("خدمت به پکیج اضافه/ویرایش شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در ذخیره خدمت پکیج: " + ex.Message, true);
        }
    }

    protected void DisableItem()
    {
        if (_item.ID <= 0) return;
        try
        {
            _bll.DeleteItem(_item.ID, UserPersID);
            LoadItems();
            ShowMessage("آیتم پکیج غیرفعال شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در غیرفعال‌سازی آیتم: " + ex.Message, true);
        }
    }

    private int CenterID => _AppDataState.Center.CenterID > 0 ? _AppDataState.Center.CenterID : 1;
    private int UserPersID => _AppDataState.Oper.OperPersID;

    private void ShowMessage(string message, bool isError)
    {
        _message = message;
        _messageIsError = isError;
    }

    protected class PackageTypeOption
    {
        public int ID { get; set; }
        public string Name { get; set; } = "";
    }

    [Inject] protected AppDataState _AppDataState { get; set; }
}
