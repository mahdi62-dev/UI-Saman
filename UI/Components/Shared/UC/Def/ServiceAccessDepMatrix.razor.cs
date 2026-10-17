using Microsoft.AspNetCore.Components;

namespace UI.Components.Shared.UC.Def;

public sealed class ServiceAccessCategoryOption
{
    public int ID { get; set; }
    public string Name { get; set; } = string.Empty;
}

public sealed class ServiceAccessServiceOption
{
    public int ServiceID { get; set; }
    public int ServiceCode { get; set; }
    public short ServiceCategory { get; set; }
    public string ServiceCategoryName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string DisplayName => $"{Name} — {ServiceCode} ({ServiceCategoryName})";
    public int CenterID { get; set; }
}

public sealed class ServiceAccessPairRow
{
    public string PairKey { get; set; } = string.Empty;
    public int ServiceCode { get; set; }
    public short ServiceCategory { get; set; }
    public string ServiceCategoryName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public int DepID { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public bool IsPendingAdd { get; set; }
    public bool IsPendingDelete { get; set; }
    public string StatusText => IsPendingAdd ? "در انتظار افزودن" : IsPendingDelete ? "در انتظار حذف" : "ثبت‌شده";
    public string ActionText => IsPendingDelete ? "بازگردانی" : "حذف دسترسی";
}

public partial class ServiceAccessDepMatrix : ComponentBase
{
    private readonly BLL.Service.Service _bllService = new();
    private readonly BLL.Dep _bllDep = new();
    private readonly BLL.ADR _bllAdr = new();
    private readonly Dictionary<(short Category, int Code), ServiceAccessState> _states = new();

    protected List<ServiceAccessServiceOption> _serviceOptions = new();
    protected List<ServiceAccessCategoryOption> _categoryOptions = new();
    protected List<BLL.Models.Dep> _depList = new();
    protected List<ServiceAccessPairRow> _gridRows = new();
    protected IEnumerable<int> _selectedCategoryIDs = Array.Empty<int>();
    protected IEnumerable<int> _selectedServiceIDs = Array.Empty<int>();
    protected IEnumerable<int> _selectedDepIDs = Array.Empty<int>();
    protected bool _isLoading;
    protected bool _isSaving;
    protected string _message = string.Empty;
    protected bool _messageIsError;
    protected int _changedServiceCount => _states.Values.Count(state => !state.OriginalDepIDs.SetEquals(state.DesiredDepIDs));
    protected List<ServiceAccessServiceOption> FilteredServiceOptions =>
        !_selectedCategoryIDs.Any()
            ? _serviceOptions
            : _serviceOptions.Where(service => _selectedCategoryIDs.Contains(service.ServiceCategory)).ToList();

    protected override void OnInitialized() => LoadMatrix();

    protected void LoadMatrix()
    {
        _isLoading = true;
        _message = string.Empty;
        _messageIsError = false;
        try
        {
            _depList = _bllDep.GetDepList()
                .OrderBy(dep => dep.Name)
                .ThenBy(dep => dep.DepID)
                .ToList();

            var categoryNames = _bllAdr.GetAdrListSP("ServiceCategory")
                .GroupBy(item => item.ID)
                .ToDictionary(group => group.Key, group => group.First().Name ?? string.Empty);
            _categoryOptions = categoryNames
                .Select(item => new ServiceAccessCategoryOption { ID = item.Key, Name = item.Value })
                .OrderBy(item => item.Name)
                .ToList();

            var services = _bllService.GetServiceAccessCatalog()
                .Where(service => service.ServiceCode > 0)
                .GroupBy(service => (service.ServiceCategory, service.ServiceCode))
                .Select(group => group.OrderByDescending(service => service.ServiceID).First())
                .OrderBy(service => service.ServiceCategory)
                .ThenBy(service => service.ServiceCode)
                .ToList();

            _serviceOptions = services.Select(service => new ServiceAccessServiceOption
            {
                ServiceID = service.ServiceID,
                ServiceCode = service.ServiceCode,
                ServiceCategory = service.ServiceCategory,
                ServiceCategoryName = categoryNames.TryGetValue(service.ServiceCategory, out var categoryName)
                    ? categoryName
                    : service.ServiceCategory.ToString(),
                Name = service.Name ?? string.Empty,
                CenterID = service.CenterID
            }).ToList();

            _states.Clear();
            foreach (var option in _serviceOptions)
            {
                var key = GetServiceKey(option.ServiceCategory, option.ServiceCode);
                _states[key] = new ServiceAccessState(option, option.CenterID);
            }

            foreach (var mapping in _bllService.GetServiceAccessDepMappings())
            {
                var key = GetServiceKey(mapping.ServiceCategory, mapping.ServiceCode);
                if (!_states.TryGetValue(key, out var state))
                {
                    var categoryName = categoryNames.TryGetValue(mapping.ServiceCategory, out var name)
                        ? name
                        : mapping.ServiceCategory.ToString();
                    var fallbackOption = new ServiceAccessServiceOption
                    {
                        ServiceCode = mapping.ServiceCode,
                        ServiceCategory = mapping.ServiceCategory,
                        ServiceCategoryName = categoryName,
                        Name = "سرویس غیرفعال یا خارج از فهرست",
                        CenterID = mapping.CenterID
                    };
                    state = new ServiceAccessState(fallbackOption, mapping.CenterID);
                    _states[key] = state;
                }

                state.OriginalDepIDs.Add(mapping.DepID);
                state.DesiredDepIDs.Add(mapping.DepID);
            }

            _selectedCategoryIDs = Array.Empty<int>();
            _selectedServiceIDs = Array.Empty<int>();
            _selectedDepIDs = Array.Empty<int>();
            RebuildGridRows();
            _message = $"{_serviceOptions.Count:N0} سرویس و {_depList.Count:N0} بخش آماده است؛ {_gridRows.Count:N0} دسترسی ثبت‌شده بارگذاری شد.";
        }
        catch (Exception ex)
        {
            _states.Clear();
            _serviceOptions = new();
            _categoryOptions = new();
            _depList = new();
            _gridRows = new();
            _message = "خطا در بارگذاری دسترسی سرویس‌ها: " + ex.Message;
            _messageIsError = true;
        }
        finally
        {
            _isLoading = false;
        }
    }

    protected void CategoriesChanged(IEnumerable<int> values)
    {
        _selectedCategoryIDs = values?.Distinct().ToList() ?? new List<int>();
        var visibleServiceIDs = FilteredServiceOptions.Select(service => service.ServiceID).ToHashSet();
        _selectedServiceIDs = _selectedServiceIDs.Where(visibleServiceIDs.Contains).ToList();
    }

    protected void AddSelectedPairs()
    {
        var selectedServiceIDs = _selectedServiceIDs.ToHashSet();
        var selectedDepIDs = _selectedDepIDs.ToHashSet();
        if (selectedServiceIDs.Count == 0 || selectedDepIDs.Count == 0)
        {
            ShowMessage("حداقل یک سرویس و یک بخش انتخاب کنید.", true);
            return;
        }

        var services = _serviceOptions.Where(service => selectedServiceIDs.Contains(service.ServiceID)).ToList();
        var addedCount = 0;
        foreach (var service in services)
        {
            var key = GetServiceKey(service.ServiceCategory, service.ServiceCode);
            if (!_states.TryGetValue(key, out var state))
            {
                state = new ServiceAccessState(service, service.CenterID);
                _states[key] = state;
            }

            foreach (var depID in selectedDepIDs)
                if (state.DesiredDepIDs.Add(depID)) addedCount++;
        }

        _selectedServiceIDs = Array.Empty<int>();
        _selectedDepIDs = Array.Empty<int>();
        RebuildGridRows();
        ShowMessage(addedCount == 0
            ? "ترکیب‌های انتخابی از قبل در گرید وجود دارند."
            : $"{addedCount:N0} ترکیب جدید به گرید اضافه شد؛ برای ثبت نهایی «ذخیره تغییرها» را بزنید.", false);
    }

    protected void TogglePair(ServiceAccessPairRow row)
    {
        if (!_states.TryGetValue(GetServiceKey(row.ServiceCategory, row.ServiceCode), out var state)) return;

        if (state.DesiredDepIDs.Contains(row.DepID))
            state.DesiredDepIDs.Remove(row.DepID);
        else
            state.DesiredDepIDs.Add(row.DepID);

        RebuildGridRows();
    }

    protected void SaveChanges()
    {
        var changedStates = _states.Values
            .Where(state => !state.OriginalDepIDs.SetEquals(state.DesiredDepIDs))
            .ToList();
        if (changedStates.Count == 0) return;

        _isSaving = true;
        _message = string.Empty;
        try
        {
            _bllService.SaveServiceAccessDepBatch(changedStates.Select(state => new BLL.Models.ServiceAccessDepUpdate
            {
                ServiceCode = state.Service.ServiceCode,
                ServiceCategory = state.Service.ServiceCategory,
                CenterID = state.CenterID,
                DepIDs = state.DesiredDepIDs.ToList()
            }));

            foreach (var state in changedStates)
                state.OriginalDepIDs = new HashSet<int>(state.DesiredDepIDs);

            RebuildGridRows();
            ShowMessage($"تغییرات {changedStates.Count:N0} سرویس با موفقیت ذخیره شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("ذخیرهٔ تغییرها انجام نشد: " + ex.Message, true);
        }
        finally
        {
            _isSaving = false;
        }
    }

    private void RebuildGridRows()
    {
        _gridRows = _states.Values
            .SelectMany(state => state.OriginalDepIDs.Union(state.DesiredDepIDs).Select(depID =>
            {
                var isPendingAdd = !state.OriginalDepIDs.Contains(depID) && state.DesiredDepIDs.Contains(depID);
                var isPendingDelete = state.OriginalDepIDs.Contains(depID) && !state.DesiredDepIDs.Contains(depID);
                return new ServiceAccessPairRow
                {
                    PairKey = $"{state.Service.ServiceCategory}:{state.Service.ServiceCode}:{depID}",
                    ServiceCode = state.Service.ServiceCode,
                    ServiceCategory = state.Service.ServiceCategory,
                    ServiceCategoryName = state.Service.ServiceCategoryName,
                    ServiceName = state.Service.Name,
                    DepID = depID,
                    DepartmentName = _depList.FirstOrDefault(dep => dep.DepID == depID)?.Name ?? $"بخش {depID}",
                    IsPendingAdd = isPendingAdd,
                    IsPendingDelete = isPendingDelete
                };
            }))
            .OrderBy(row => row.ServiceCategory)
            .ThenBy(row => row.ServiceCode)
            .ThenBy(row => row.DepartmentName)
            .ToList();
    }

    private static (short Category, int Code) GetServiceKey(short category, int code) => (category, code);

    private void ShowMessage(string message, bool isError)
    {
        _message = message;
        _messageIsError = isError;
    }

    private sealed class ServiceAccessState
    {
        public ServiceAccessState(ServiceAccessServiceOption service, int centerID)
        {
            Service = service;
            CenterID = centerID;
        }

        public ServiceAccessServiceOption Service { get; }
        public int CenterID { get; }
        public HashSet<int> OriginalDepIDs { get; set; } = new();
        public HashSet<int> DesiredDepIDs { get; } = new();
    }
}
