using BLL.Models;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using UI.APK;

namespace UI.Components.Shared.UC.Def;

public partial class InpatientBedSetting : ComponentBase
{
    private readonly BLL.InpatientBedSetting _bll = new();
    private readonly BLL.ADR _bllADR = new();

    protected List<BLL.Models.ADR> _wardTypeList = new();
    protected List<BLL.Models.ADR> _genderLimitList = new();
    protected List<BLL.Models.ADR> _roomClassList = new();
    protected List<BLL.Models.ADR> _bedStatusList = new();
    protected List<BLL.Models.ADR> _bedClassTypeList = new();
    protected List<BLL.Models.ADR> _serviceCategoryList = new();
    protected List<BLL.Models.Service> _serviceList = new();
    protected IEnumerable<BLL.Models.Service> BedClassServiceList => _serviceList.Where(x => _bedClass.ServiceCategory <= 0 || x.ServiceCategory == _bedClass.ServiceCategory);
    protected IEnumerable<BLL.Models.Service> BedServiceList => _serviceList.Where(x => _bed.ServiceCategory <= 0 || x.ServiceCategory == _bed.ServiceCategory);
    protected InpBedClass? SelectedBedDefinitionClass => _bedClassList.FirstOrDefault(x => x.BedClassID == _bed.BedClassID);
    protected long BedEffectiveDepositAmount => _bed.UseDepositOverride ? _bed.DepositAmountOverride : (SelectedBedDefinitionClass?.DepositAmount ?? 0);

    protected List<InpWard> _wardList = new();
    protected List<InpRoom> _roomList = new();
    protected List<InpBedClass> _bedClassList = new();
    protected List<InpBed> _bedList = new();
    protected List<BedTreeNode> _treeNodes = new();

    protected InpWard _ward = new();
    protected InpRoom _room = new();
    protected InpBedClass _bedClass = new();
    protected InpBed _bed = new();

    protected EditType _editType = EditType.None;
    protected string _message = "";
    protected bool _messageIsError;
    private int _messageVersion;

    protected bool _contextMenuVisible;
    protected double _contextMenuX;
    protected double _contextMenuY;
    protected BedTreeNode? _contextNode;
    protected BedTreeNode? _selectedNode;

    protected bool IsBedClassTreeContext => _selectedNode != null && (_selectedNode.Key == "BEDCLASS_ROOT" || _selectedNode.Type == EditType.BedClass);
    protected bool IsWardTreeContext => _selectedNode != null && (_selectedNode.Key == "CENTER_ROOT" || _selectedNode.Type is EditType.Ward or EditType.Room or EditType.Bed);

    protected bool CanSave => _editType != EditType.None;
    protected bool CanDelete => _editType switch
    {
        EditType.Ward => _ward.WardID > 0,
        EditType.Room => _room.RoomID > 0,
        EditType.BedClass => _bedClass.BedClassID > 0,
        EditType.Bed => _bed.BedID > 0,
        _ => false
    };
    protected bool CanAddWard => _selectedNode == null || _selectedNode.Key == "CENTER_ROOT" || _selectedNode.Type == EditType.Ward;
    protected bool CanAddRoom => !IsBedClassTreeContext && (_editType == EditType.Ward && _ward.WardID > 0);
    protected bool CanAddBed => !IsBedClassTreeContext && (_editType == EditType.Room && _room.RoomID > 0);
    protected bool CanAddBedClass => IsBedClassTreeContext;

    protected override void OnInitialized()
    {
        LoadAdrLists();
        LoadAll();
    }

    private void LoadAdrLists()
    {
        try
        {
            _wardTypeList = _bllADR.GetAdrListHIS("InpatientWardType");
            _genderLimitList = _bllADR.GetAdrListHIS("InpatientGenderLimit");
            _roomClassList = _bllADR.GetAdrListHIS("InpatientRoomClass");
            _bedStatusList = _bllADR.GetAdrListHIS("InpatientBedStatus");
            _bedClassTypeList = _bllADR.GetAdrListHIS("InpatientBedClassType");
            _serviceCategoryList = _bllADR.GetAdrListHIS("ServiceCategory");
        }
        catch
        {
            _wardTypeList = new();
            _genderLimitList = new();
            _roomClassList = new();
            _bedStatusList = new();
            _bedClassTypeList = new();
            _serviceCategoryList = new();
        }
    }

    protected void LoadAll()
    {
        try
        {
            LoadAdrLists();
            _wardList = _bll.WardCRUD(new InpWard { CRUD = 1 });
            _roomList = _bll.RoomCRUD(new InpRoom { CRUD = 1 });
            _bedClassList = _bll.BedClassCRUD(new InpBedClass { CRUD = 1 });
            _bedList = _bll.BedCRUD(new InpBed { CRUD = 1 });
            _serviceList = _bll.GetActiveServiceList();
            BuildTree();
            ShowMessage("تعاریف بخش، اتاق و تخت بارگذاری شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در بارگذاری تعاریف بستری: " + ex.Message, true);
        }
    }

    private void BuildTree()
    {
        var centerName = !string.IsNullOrWhiteSpace(_AppDataState.Center.Name) ? _AppDataState.Center.Name : "سامان سلامت";
        var nodes = new List<BedTreeNode>
        {
            new() { Key = "CENTER_ROOT", ParentKey = null, Text = $"مرکز: {centerName}", Type = EditType.None, ID = 0 },
            new() { Key = "BEDCLASS_ROOT", ParentKey = null, Text = "کلاس‌های تخت", Type = EditType.None, ID = 0 }
        };

        foreach (var bc in _bedClassList.OrderBy(x => x.SortID).ThenBy(x => x.BedClassName))
            nodes.Add(new BedTreeNode { Key = $"BC_{bc.BedClassID}", ParentKey = "BEDCLASS_ROOT", Text = $"کلاس: {bc.BedClassName}", Type = EditType.BedClass, ID = bc.BedClassID });

        foreach (var w in _wardList.OrderBy(x => x.SortID).ThenBy(x => x.WardName))
        {
            var wKey = $"W_{w.WardID}";
            nodes.Add(new BedTreeNode { Key = wKey, ParentKey = "CENTER_ROOT", Text = $"بخش: {w.WardName}", Type = EditType.Ward, ID = w.WardID });

            foreach (var r in _roomList.Where(x => x.WardID == w.WardID).OrderBy(x => x.SortID).ThenBy(x => x.RoomNo))
            {
                var rKey = $"R_{r.RoomID}";
                nodes.Add(new BedTreeNode { Key = rKey, ParentKey = wKey, Text = $"اتاق: {r.RoomNo} {r.RoomName}", Type = EditType.Room, ID = r.RoomID });

                foreach (var b in _bedList.Where(x => x.RoomID == r.RoomID).OrderBy(x => x.SortID).ThenBy(x => x.BedNo))
                    nodes.Add(new BedTreeNode { Key = $"B_{b.BedID}", ParentKey = rKey, Text = $"تخت: {b.BedNo} {b.BedName}", Type = EditType.Bed, ID = b.BedID });
            }
        }

        _treeNodes = nodes;
    }

    protected void OnTreeSelectionChanged(TreeViewNodeEventArgs e)
    {
        HideContextMenu();
        // هنگام ذخیره/بارگذاری مجدد، TreeView گاهی SelectionChanged را با NodeInfo خالی صدا می‌زند.
        // در این حالت نباید فرم را تغییر بدهیم؛ فقط از NullReference جلوگیری می‌کنیم.
        if (e?.NodeInfo?.DataItem is not BedTreeNode node) return;
        SelectNode(node);
    }

    protected void OnTreeNodeContextMenu(BedTreeNode node, MouseEventArgs e)
    {
        _contextNode = node;
        _contextMenuX = e.ClientX;
        _contextMenuY = e.ClientY;
        _contextMenuVisible = true;
        SelectNode(node);
    }

    protected void HideContextMenu()
    {
        _contextMenuVisible = false;
    }

    protected string TreeNodeCssClass(BedTreeNode node) => node.Type switch
    {
        EditType.Ward => "inp-tree-node inp-tree-ward",
        EditType.Room => "inp-tree-node inp-tree-room",
        EditType.Bed => "inp-tree-node inp-tree-bed",
        EditType.BedClass => "inp-tree-node inp-tree-bedclass",
        _ => node.Key == "BEDCLASS_ROOT" ? "inp-tree-node inp-tree-root inp-tree-bedclass-root" : (node.Key == "CENTER_ROOT" ? "inp-tree-node inp-tree-root inp-tree-center-root" : "inp-tree-node inp-tree-root")
    };

    private void SelectNode(BedTreeNode node)
    {
        _selectedNode = node;
        _editType = node.Type;

        if (node.Key == "CENTER_ROOT")
        {
            _ward = new InpWard { IsActive = true };
            _room = new InpRoom();
            _bed = new InpBed();
            return;
        }

        if (node.Key == "BEDCLASS_ROOT")
        {
            _bedClass = new InpBedClass { IsActive = true };
            return;
        }

        if (node.Type == EditType.Ward)
            _ward = _wardList.FirstOrDefault(x => x.WardID == node.ID) ?? new();
        else if (node.Type == EditType.Room)
            _room = _roomList.FirstOrDefault(x => x.RoomID == node.ID) ?? new();
        else if (node.Type == EditType.BedClass)
            SelectBedClassByID(node.ID);
        else if (node.Type == EditType.Bed)
            _bed = _bedList.FirstOrDefault(x => x.BedID == node.ID) ?? new();
    }

    protected void SelectBedClass(InpBedClass item)
    {
        if (item == null) return;
        HideContextMenu();
        SelectBedClassByID(item.BedClassID);
    }

    private void SelectBedClassByID(int bedClassID)
    {
        _bedClass = _bedClassList.FirstOrDefault(x => x.BedClassID == bedClassID) ?? new();
        _editType = EditType.BedClass;
        _selectedNode = new BedTreeNode { Key = $"BC_{bedClassID}", ParentKey = "BEDCLASS_ROOT", Text = $"کلاس: {_bedClass.BedClassName}", Type = EditType.BedClass, ID = bedClassID };
    }

    protected void DoNewWard()
    {
        _ward = new InpWard { IsActive = true };
        _editType = EditType.Ward;
        _selectedNode = new BedTreeNode { Key = "CENTER_ROOT", Text = "مرکز", Type = EditType.None };
    }

    protected void DoNewRoom()
    {
        var wardID = _editType == EditType.Ward ? _ward.WardID : _room.WardID;
        _room = new InpRoom { WardID = wardID, Capacity = 1, IsActive = true };
        _editType = EditType.Room;
    }

    protected void DoNewBedClass()
    {
        _bedClass = new InpBedClass { IsActive = true };
        _editType = EditType.BedClass;
        _selectedNode = new BedTreeNode { Key = "BEDCLASS_ROOT", Text = "کلاس‌های تخت", Type = EditType.None };
    }

    protected void OnBedClassTypeChanged(int bedClassType)
    {
        _bedClass.BedClassType = bedClassType;
        var adr = _bedClassTypeList.FirstOrDefault(x => x.ID == bedClassType);
        if (adr == null) return;

        if (string.IsNullOrWhiteSpace(_bedClass.BedClassName) || _bedClass.BedClassName == _bedClass.BedClassTypeName)
            _bedClass.BedClassName = adr.Name;

        if (string.IsNullOrWhiteSpace(_bedClass.BedClassCode))
            _bedClass.BedClassCode = bedClassType.ToString();

        _bedClass.BedClassTypeName = adr.Name;
    }

    protected void OnBedClassServiceCategoryChanged(int serviceCategory)
    {
        _bedClass.ServiceCategory = serviceCategory;
        _bedClass.ServiceCode = 0;
        _bedClass.ServiceID = 0;
        _bedClass.ServiceName = "";
    }

    protected void OnBedClassServiceChanged(int serviceCode)
    {
        _bedClass.ServiceCode = serviceCode;
        var service = _serviceList
            .Where(x => x.ServiceCode == serviceCode && (_bedClass.ServiceCategory <= 0 || x.ServiceCategory == _bedClass.ServiceCategory))
            .OrderByDescending(x => x.ServiceID)
            .FirstOrDefault();

        if (service == null) return;
        _bedClass.ServiceID = service.ServiceID;
        _bedClass.ServiceCategory = service.ServiceCategory;
        _bedClass.ServiceName = service.Name;
    }

    protected void DoNewBed()
    {
        var wardID = _editType == EditType.Room ? _room.WardID : _bed.WardID;
        var roomID = _editType == EditType.Room ? _room.RoomID : _bed.RoomID;
        _bed = new InpBed { WardID = wardID, RoomID = roomID, IsActive = true };
        _editType = EditType.Bed;
    }

    protected void OnBedDefinitionBedClassChanged(int bedClassID)
    {
        _bed.BedClassID = bedClassID;
        var bedClass = _bedClassList.FirstOrDefault(x => x.BedClassID == bedClassID);
        if (bedClass == null) return;

        // پیش‌فرض سرویس تخت از کلاس تخت می‌آید؛ اگر بعداً برای خود تخت استثناء لازم شد، کاربر می‌تواند سرویس را تغییر دهد.
        _bed.ServiceID = bedClass.ServiceID;
        _bed.ServiceCategory = bedClass.ServiceCategory;
        _bed.ServiceCode = bedClass.ServiceCode;
        _bed.ServiceName = bedClass.ServiceName;
    }

    protected void OnBedServiceCategoryChanged(int serviceCategory)
    {
        _bed.ServiceCategory = serviceCategory;
        _bed.ServiceCode = 0;
        _bed.ServiceID = 0;
        _bed.ServiceName = "";
    }

    protected void OnBedServiceChanged(int serviceCode)
    {
        _bed.ServiceCode = serviceCode;
        var service = _serviceList
            .Where(x => x.ServiceCode == serviceCode && (_bed.ServiceCategory <= 0 || x.ServiceCategory == _bed.ServiceCategory))
            .OrderByDescending(x => x.ServiceID)
            .FirstOrDefault();

        if (service == null) return;
        _bed.ServiceID = service.ServiceID;
        _bed.ServiceCategory = service.ServiceCategory;
        _bed.ServiceName = service.Name;
    }

    protected void ContextNewWard()
    {
        HideContextMenu();
        DoNewWard();
    }

    protected void ContextNewRoom()
    {
        ApplyContextNodeSelection();
        HideContextMenu();
        DoNewRoom();
    }

    protected void ContextNewBed()
    {
        ApplyContextNodeSelection();
        HideContextMenu();
        DoNewBed();
    }

    protected void ContextNewBedClass()
    {
        HideContextMenu();
        DoNewBedClass();
    }

    private void ApplyContextNodeSelection()
    {
        if (_contextNode is null) return;
        SelectNode(_contextNode);
    }

    protected bool ContextCanNewWard => _contextNode is not null && _contextNode.Type is EditType.Ward or EditType.Room or EditType.Bed;
    protected bool ContextCanNewRoom => _contextNode is not null && _contextNode.Type == EditType.Ward;
    protected bool ContextCanNewSiblingRoom => _contextNode is not null && _contextNode.Type == EditType.Room;
    protected bool ContextCanNewBed => _contextNode is not null && _contextNode.Type is EditType.Room or EditType.Bed;
    protected bool ContextCanNewBedClass => _contextNode is not null && (_contextNode.Type == EditType.BedClass || _contextNode.Key == "BEDCLASS_ROOT");

    protected void DoSave()
    {
        try
        {
            if (_editType == EditType.Ward)
            {
                _ward.CRUD = _ward.WardID > 0 ? 2 : 0;
                _ward.CenterID = CenterID;
                _ward.UserPersID = UserPersID;
                _wardList = _bll.WardCRUD(_ward);
            }
            else if (_editType == EditType.Room)
            {
                _room.CRUD = _room.RoomID > 0 ? 2 : 0;
                _room.CenterID = CenterID;
                _room.UserPersID = UserPersID;
                _roomList = _bll.RoomCRUD(_room);
            }
            else if (_editType == EditType.BedClass)
            {
                if (string.IsNullOrWhiteSpace(_bedClass.BedClassName) && _bedClass.BedClassType > 0)
                    _bedClass.BedClassName = _bedClassTypeList.FirstOrDefault(x => x.ID == _bedClass.BedClassType)?.Name ?? "";

                _bedClass.CRUD = _bedClass.BedClassID > 0 ? 2 : 0;
                _bedClass.CenterID = CenterID;
                _bedClass.UserPersID = UserPersID;
                _bedClassList = _bll.BedClassCRUD(_bedClass);
                var savedBedClass = _bedClassList
                    .OrderByDescending(x => x.BedClassID)
                    .FirstOrDefault(x =>
                        (_bedClass.BedClassID > 0 && x.BedClassID == _bedClass.BedClassID) ||
                        (x.BedClassType == _bedClass.BedClassType && x.BedClassName == _bedClass.BedClassName));
                if (savedBedClass != null)
                    _bedClass = savedBedClass;
            }
            else if (_editType == EditType.Bed)
            {
                _bed.CRUD = _bed.BedID > 0 ? 2 : 0;
                _bed.CenterID = CenterID;
                _bed.UserPersID = UserPersID;
                _bedList = _bll.BedCRUD(_bed);
            }

            LoadAll();
            ShowMessage("اطلاعات با موفقیت ذخیره شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در ذخیره: " + ex.Message, true);
        }
    }

    protected void DoDelete()
    {
        try
        {
            if (_editType == EditType.Ward && _ward.WardID > 0)
            {
                _ward.CRUD = 4;
                _ward.UserPersID = UserPersID;
                _bll.WardCRUD(_ward);
            }
            else if (_editType == EditType.Room && _room.RoomID > 0)
            {
                _room.CRUD = 4;
                _room.UserPersID = UserPersID;
                _bll.RoomCRUD(_room);
            }
            else if (_editType == EditType.BedClass && _bedClass.BedClassID > 0)
            {
                _bedClass.CRUD = 4;
                _bedClass.UserPersID = UserPersID;
                _bll.BedClassCRUD(_bedClass);
            }
            else if (_editType == EditType.Bed && _bed.BedID > 0)
            {
                _bed.CRUD = 4;
                _bed.UserPersID = UserPersID;
                _bll.BedCRUD(_bed);
            }

            _editType = EditType.None;
            _selectedNode = null;
            LoadAll();
            ShowMessage("آیتم انتخاب‌شده غیرفعال شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در غیرفعال‌سازی: " + ex.Message, true);
        }
    }

    private int CenterID => _AppDataState.Center.CenterID > 0 ? _AppDataState.Center.CenterID : 1;
    private int UserPersID => _AppDataState.Oper.OperPersID;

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
                if (version != _messageVersion || string.IsNullOrWhiteSpace(_message)) return;
                _message = "";
                _messageIsError = false;
                StateHasChanged();
            });
        });
    }

    protected enum EditType { None, Ward, Room, BedClass, Bed }

    protected class BedTreeNode
    {
        public string Key { get; set; } = "";
        public string? ParentKey { get; set; }
        public string Text { get; set; } = "";
        public EditType Type { get; set; }
        public int ID { get; set; }
    }

    [Inject] protected AppDataState _AppDataState { get; set; }
}
