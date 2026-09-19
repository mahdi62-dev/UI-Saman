using System.Text.RegularExpressions;
using SacUser = BLL.Models.SAC.UserPermission;
using SacPermissionItem = BLL.Models.SAC.SACPermissionItem;
using SacRole = BLL.Models.SAC.SACRole;
using SacUserRoleItem = BLL.Models.SAC.SACUserRoleItem;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Shared.UC.Def;

public partial class UserPermission : ComponentBase
{
    protected SacUser _resu = new();
    protected List<SacUser> _userList = new();
    protected List<SacPermissionItem> _permissionList = new();
    protected SacUser _copyFromUser = new();
    protected bool _ShowPassword;

    protected BLL.SAC.Permission _bllPermission = new();
    protected BLL.SAC.Oper _bllOper = new();

    protected bool _IsEnableSave;
    private DxTreeView treePermissionList { get; set; }
    private bool _shouldApplyTreeChecks;
    private bool _isApplyingTreeChecks;
    private int _treeVersion;
    protected string TreeKey => $"{_resu.ResuID}-{_treeVersion}";
    private SacPermissionItem? _selectedPermissionItem;
    protected bool _depAccessPopupVisible;
    protected List<DepAccessRow> _depAccessRows = new();

    protected bool _rolePopupVisible;
    protected int _rolePopupTab = 1;
    protected List<SacRole> _roleList = new();
    protected SacRole _selectedRole = new() { IsActive = true };
    protected List<SacPermissionItem> _rolePermissionList = new();
    protected List<SacUserRoleItem> _userRoleList = new();
    protected bool _roleConfirmPopupVisible;
    private DxTreeView rolePermissionTree { get; set; }
    private bool _shouldApplyRoleTreeChecks;
    private bool _isApplyingRoleTreeChecks;
    private int _roleTreeVersion;
    protected string RoleTreeKey => $"{_selectedRole.RoleID}-{_roleTreeVersion}";

    protected bool _HasSelectedUser => _resu.ResuID > 0;
    protected bool Can(string permissionKey) => _AppDataState.HasPermission(permissionKey);
    protected bool CanSavePermission => Can("UserPermission.Save");
    protected int _PermissionCount => _permissionList.Count;
    protected int _AllowedCount => _permissionList.Count(p => p.IsAllow);
    protected int _ChangedCount => _permissionList.Count(p => p.IsChanged);
    protected int _AssignedRoleCount => _userRoleList.Count(r => r.IsAssigned);

    protected override void OnInitialized()
    {
        SyncPermissionCatalog();
        LoadUsers();
    }

    protected void SelectUserChanged(SacUser r)
    {
        _isApplyingTreeChecks = true;
        treePermissionList?.ClearCheck();
        _isApplyingTreeChecks = false;

        _permissionList = new List<SacPermissionItem>();
        _selectedPermissionItem = null;
        _IsEnableSave = false;

        if (r == null)
        {
            _resu = new SacUser();
            _treeVersion++;
            _shouldApplyTreeChecks = true;
            RefreshTree();
            return;
        }

        _resu = r;

        if (_resu.ResuID > 0)
            LoadPermissionList();
        else
        {
            _treeVersion++;
            _shouldApplyTreeChecks = true;
            RefreshTree();
        }
    }

    protected void DoRefresh()
    {
        // بارگذاری کامل صفحه مثل ورود اولیه
        _resu = new SacUser();
        _copyFromUser = new SacUser();
        _permissionList = new List<SacPermissionItem>();
        _selectedPermissionItem = null;
        _IsEnableSave = false;

        SyncPermissionCatalog();
        LoadUsers();

        _treeVersion++;
        _shouldApplyTreeChecks = true;
        RefreshTree();
    }

    protected void TogglePasswordVisibility()
    {
        _ShowPassword = !_ShowPassword;
    }

    protected void DoSaveAccount()
    {
        if (_resu.PersID == 0)
        {
            ShowMessage("پرسنل مورد نظر را انتخاب نمائید");
            return;
        }

        if (string.IsNullOrWhiteSpace(_resu.ResuName))
        {
            ShowMessage("نام کاربری را وارد نمائید");
            return;
        }

        if (string.IsNullOrWhiteSpace(_resu.Drowssap))
        {
            ShowMessage("پسورد را وارد نمائید");
            return;
        }

        try
        {
            var persID = _resu.PersID;
            _resu = _bllPermission.SaveUserAccount(_resu, _AppDataState.Oper.OperPersID);

            LoadUsers();
            _resu = _userList.FirstOrDefault(x => x.PersID == persID && x.ResuName == _resu.ResuName)
                    ?? _userList.FirstOrDefault(x => x.PersID == persID)
                    ?? _resu;

            LoadPermissionList();
            ShowMessage("اطلاعات کاربری با موفقیت ذخیره شد", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در ذخیره اطلاعات کاربری: " + ex.Message);
        }
    }

    protected void SelectCopyUserChanged(SacUser r)
    {
        _copyFromUser = r ?? new SacUser();
    }

    protected void DoCopyPermission()
    {
        if (_resu.ResuID == 0)
        {
            ShowMessage("کاربر مقصد را انتخاب نمائید");
            return;
        }

        if (_copyFromUser.ResuID == 0)
        {
            ShowMessage("کاربری که می‌خواهید دسترسی از او کپی شود را انتخاب نمائید");
            return;
        }

        if (_copyFromUser.ResuID == _resu.ResuID)
        {
            ShowMessage("کاربر مبدا و مقصد نمی‌تواند یکسان باشد");
            return;
        }

        try
        {
            _bllPermission.CopyUserPermission(_copyFromUser.ResuID, _resu.ResuID, _AppDataState.Oper.OperPersID);
            LoadPermissionList();
            _IsEnableSave = false;
            ShowMessage("دسترسی‌ها با موفقیت از کاربر انتخاب‌شده کپی شد", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در کپی دسترسی‌ها: " + ex.Message);
        }
    }

    protected void DoSave()
    {
        if (!CheckValidation()) return;

        try
        {
            _bllPermission.SavePermissionList(_permissionList, _resu.ResuID, _AppDataState.Oper.OperPersID);

            LoadPermissionList();
            if (_AppDataState.Oper.OperID == _resu.ResuID)
                _AppDataState.dtSACUserPermission = _bllOper.GetSACUserPermission(_resu.ResuID);
            _IsEnableSave = false;

            ShowMessage("دسترسی‌های کاربر با موفقیت ذخیره شد", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در ذخیره دسترسی‌ها: " + ex.Message);
        }
    }

    protected void CheckingChanged(TreeViewCheckedChangedEventArgs e)
    {
        if (_isApplyingTreeChecks) return;
        if (!_HasSelectedUser || !CanSavePermission) return;

        SyncPermissionListFromTree();
        _IsEnableSave = true;
    }

    protected void PermissionTreeSelectChanged(TreeViewNodeEventArgs e)
    {
        _selectedPermissionItem = e.NodeInfo?.DataItem as SacPermissionItem;
    }

    protected void CheckSelectedChildren()
    {
        SetSelectedSubTreePermission(true);
    }

    protected void UncheckSelectedChildren()
    {
        SetSelectedSubTreePermission(false);
    }

    protected void TreeContextToggleChildren(MouseEventArgs e)
    {
        if (_selectedPermissionItem == null) return;

        var ids = GetSubTreeActionIDs(_selectedPermissionItem.ActionID);
        var hasUnchecked = _permissionList.Any(x => ids.Contains(x.ActionID) && !x.IsAllow);

        SetSelectedSubTreePermission(hasUnchecked);
    }

    private void SyncPermissionListFromTree()
    {
        if (treePermissionList == null) return;

        var checkedIds = treePermissionList.GetCheckedNodeInfo()
            .Where(n => n.Checked == true && n.DataItem is SacPermissionItem)
            .Select(n => ((SacPermissionItem)n.DataItem).ActionID)
            .ToHashSet();

        foreach (var item in _permissionList)
        {
            var newValue = checkedIds.Contains(item.ActionID);
            if (item.IsAllow != newValue)
                item.IsChanged = true;

            item.IsAllow = newValue;
        }
    }

    protected void AllowAll()
    {
        if (!_HasSelectedUser) return;

        foreach (var item in _permissionList)
        {
            item.IsAllow = true;
            item.IsChanged = true;
        }

        _IsEnableSave = true;
        _shouldApplyTreeChecks = true;
        RefreshTree();
    }

    protected void DenyAll()
    {
        if (!_HasSelectedUser) return;

        foreach (var item in _permissionList)
        {
            item.IsAllow = false;
            item.IsChanged = true;
        }

        _IsEnableSave = true;
        _shouldApplyTreeChecks = true;
        RefreshTree();
    }

    protected void ExpandAllTree()
    {
        if (treePermissionList == null) return;

        var parentIds = _permissionList
            .Where(x => _permissionList.Any(c => c.ParentID == x.ActionID))
            .Select(x => x.ActionID)
            .Distinct()
            .ToList();

        foreach (var parentId in parentIds)
            treePermissionList.SetNodeExpanded(n => n.DataItem is SacPermissionItem p && p.ActionID == parentId, true);
    }

    protected void CollapseAllTree()
    {
        treePermissionList?.CollapseAll();
    }

    private void SetSelectedSubTreePermission(bool isAllow)
    {
        if (_selectedPermissionItem == null) return;

        var ids = GetSubTreeActionIDs(_selectedPermissionItem.ActionID);

        foreach (var item in _permissionList.Where(x => ids.Contains(x.ActionID)))
        {
            if (item.IsAllow == isAllow) continue;

            item.IsAllow = isAllow;
            item.IsChanged = true;
        }

        _IsEnableSave = true;
        _shouldApplyTreeChecks = true;
        RefreshTree();
    }

    private HashSet<int> GetSubTreeActionIDs(int parentActionID)
    {
        var result = new HashSet<int> { parentActionID };

        void AddChildren(int parentID)
        {
            var children = _permissionList
                .Where(x => x.ParentID == parentID)
                .Select(x => x.ActionID)
                .ToList();

            foreach (var childID in children)
            {
                if (!result.Add(childID)) continue;
                AddChildren(childID);
            }
        }

        AddChildren(parentActionID);
        return result;
    }


    private void SyncPermissionCatalog()
    {
        try
        {
            _bllPermission.SyncPermissionCatalog(PermissionCatalog.GetSeedItems());
            _bllPermission.SyncDepPermissionCatalog();
            _bllPermission.EnsureRolePermissionTables();
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در به‌روزرسانی کاتالوگ دسترسی‌ها: " + ex.Message);
        }
    }

    private void LoadUsers()
    {
        try
        {
            _userList = _bllPermission.GetUserList(true);
        }
        catch (Exception ex)
        {
            _userList = new List<SacUser>();
            ShowMessage("خطا در خواندن لیست کاربران: " + ex.Message);
        }
    }

    private void LoadPermissionList()
    {
        if (_resu.ResuID == 0) return;

        try
        {
            _permissionList = _bllPermission.GetPermissionList(_resu.ResuID);

            if (IsAdminSelected())
            {
                foreach (var item in _permissionList)
                {
                    item.IsAllow = true;
                    item.IsChanged = false;
                }
            }

            BuildDepAccessRows();
            _treeVersion++;
            _IsEnableSave = false;
            _shouldApplyTreeChecks = true;
            RefreshTree();
        }
        catch (Exception ex)
        {
            _permissionList = new List<SacPermissionItem>();
            ShowMessage("خطا در خواندن دسترسی‌های کاربر: " + ex.Message);
        }
    }

    private bool IsAdminSelected()
    {
        return _resu.PersID == 1 || (_AppDataState.Oper.OperPersID == 1 && _resu.PersID == _AppDataState.Oper.OperPersID);
    }

    private bool CheckValidation()
    {
        if (_resu.ResuID == 0)
        {
            ShowMessage("کاربر مورد نظر را انتخاب نمائید");
            return false;
        }

        return true;
    }

    private void RefreshTree()
    {
        StateHasChanged();
    }

    protected override void OnAfterRender(bool firstRender)
    {
        if (_shouldApplyTreeChecks && treePermissionList != null)
        {
            _shouldApplyTreeChecks = false;
            _isApplyingTreeChecks = true;

            try
            {
                treePermissionList.ClearCheck();

                foreach (var item in _permissionList.Where(p => p.IsAllow))
                {
                    treePermissionList.SetNodeExpanded(n => n.DataItem is SacPermissionItem p && p.ActionID == item.ParentID, true);
                    treePermissionList.SetNodesChecked(n => n.DataItem is SacPermissionItem p && p.ActionID == item.ActionID, true);
                }

                foreach (var item in _permissionList)
                    item.IsChanged = false;
            }
            finally
            {
                _isApplyingTreeChecks = false;
            }
        }

        if (_shouldApplyRoleTreeChecks && rolePermissionTree != null)
        {
            _shouldApplyRoleTreeChecks = false;
            _isApplyingRoleTreeChecks = true;
            try
            {
                rolePermissionTree.ClearCheck();
                foreach (var item in _rolePermissionList.Where(p => p.IsAllow))
                {
                    rolePermissionTree.SetNodeExpanded(n => n.DataItem is SacPermissionItem p && p.ActionID == item.ParentID, true);
                    rolePermissionTree.SetNodesChecked(n => n.DataItem is SacPermissionItem p && p.ActionID == item.ActionID, true);
                }
            }
            finally
            {
                _isApplyingRoleTreeChecks = false;
            }
        }
    }



    protected void ShowDepAccessPopup()
    {
        if (!_HasSelectedUser)
        {
            ShowMessage("ابتدا کاربر مورد نظر را انتخاب کنید");
            return;
        }

        if (_permissionList.Count == 0)
            LoadPermissionList();

        BuildDepAccessRows();
        _depAccessPopupVisible = true;
    }

    private void BuildDepAccessRows()
    {
        var pageItems = _permissionList
            .Where(p => p.ActionNameEn.StartsWith("DepAccess.Page.", StringComparison.OrdinalIgnoreCase))
            .ToList();
        var encItems = _permissionList
            .Where(p => p.ActionNameEn.StartsWith("DepAccess.Enc.", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var depIds = pageItems.Select(x => ExtractDepID(x.ActionNameEn))
            .Concat(encItems.Select(x => ExtractDepID(x.ActionNameEn)))
            .Where(x => x > 0)
            .Distinct()
            .OrderBy(x => x)
            .ToList();

        _depAccessRows = depIds.Select(depID =>
        {
            var page = pageItems.FirstOrDefault(x => ExtractDepID(x.ActionNameEn) == depID);
            var enc = encItems.FirstOrDefault(x => ExtractDepID(x.ActionNameEn) == depID);
            var name = enc?.ActionName?.Replace("پذیرش:", "").Trim();
            if (string.IsNullOrWhiteSpace(name))
                name = page?.ActionName?.Replace("ثبت خدمات:", "").Trim();

            return new DepAccessRow
            {
                DepID = depID,
                DepName = string.IsNullOrWhiteSpace(name) ? depID.ToString() : name,
                EncActionID = enc?.ActionID ?? 0,
                PageActionID = page?.ActionID ?? 0,
                EncAllowed = enc?.IsAllow ?? false,
                PageAllowed = page?.IsAllow ?? false
            };
        }).OrderBy(x => x.DepName).ToList();
    }

    private static int ExtractDepID(string actionNameEn)
    {
        var m = Regex.Match(actionNameEn ?? string.Empty, @"\.(\d+)$");
        return m.Success && int.TryParse(m.Groups[1].Value, out var id) ? id : 0;
    }

    protected void SetDepAccess(DepAccessRow row, bool isEnc, bool value)
    {
        if (row == null || !CanSavePermission) return;
        var actionID = isEnc ? row.EncActionID : row.PageActionID;
        if (actionID <= 0) return;

        var item = _permissionList.FirstOrDefault(x => x.ActionID == actionID);
        if (item == null) return;

        if (item.IsAllow != value)
        {
            item.IsAllow = value;
            item.IsChanged = true;
            _IsEnableSave = true;
            _shouldApplyTreeChecks = true;
        }

        if (isEnc) row.EncAllowed = value;
        else row.PageAllowed = value;

        RefreshTree();
    }

    protected void SetAllDepAccess(bool? encValue, bool? pageValue)
    {
        foreach (var row in _depAccessRows)
        {
            if (encValue.HasValue) SetDepAccess(row, true, encValue.Value);
            if (pageValue.HasValue) SetDepAccess(row, false, pageValue.Value);
        }
    }

    protected void SaveDepAccessPopup()
    {
        DoSave();
        _depAccessPopupVisible = false;
    }

    protected void ShowRolePopup()
    {
        if (!CanSavePermission)
        {
            ShowMessage("برای مدیریت گروه‌های دسترسی مجوز ندارید.");
            return;
        }

        LoadRoleList();
        if (_HasSelectedUser) LoadUserRoleList();
        _rolePopupVisible = true;
    }

    protected void CloseRolePopup() => _rolePopupVisible = false;

    protected void RoleTabChanged(int tab)
    {
        _rolePopupTab = tab;
        if (tab == 1) LoadRoleList();
        if (tab == 2 && _HasSelectedUser) LoadUserRoleList();
    }

    private void LoadRoleList()
    {
        try
        {
            _roleList = _bllPermission.GetRoleList(true);
            if (_selectedRole.RoleID > 0)
                _selectedRole = _roleList.FirstOrDefault(x => x.RoleID == _selectedRole.RoleID) ?? _selectedRole;
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در خواندن گروه‌های دسترسی: " + ex.Message);
        }
    }

    protected void NewRole()
    {
        _selectedRole = new SacRole { IsActive = true, SortID = (_roleList.Count + 1) * 10 };
        _rolePermissionList = new();
        _roleTreeVersion++;
        _shouldApplyRoleTreeChecks = true;
    }

    protected void SelectRole(SacRole role)
    {
        if (role == null) return;
        _selectedRole = role;
        LoadRolePermissions();
    }

    protected void SaveRole()
    {
        try
        {
            _selectedRole = _bllPermission.SaveRole(_selectedRole, _AppDataState.Oper.OperPersID);
            LoadRoleList();
            LoadRolePermissions();
            ShowMessage("گروه دسترسی با موفقیت ذخیره شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در ذخیره گروه دسترسی: " + ex.Message);
        }
    }

    private void LoadRolePermissions()
    {
        if (_selectedRole.RoleID <= 0) return;
        try
        {
            _rolePermissionList = _bllPermission.GetRolePermissionList(_selectedRole.RoleID);
            _roleTreeVersion++;
            _shouldApplyRoleTreeChecks = true;
            RefreshTree();
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در خواندن دسترسی‌های گروه: " + ex.Message);
        }
    }

    protected void RoleTreeCheckingChanged(TreeViewCheckedChangedEventArgs e)
    {
        if (_isApplyingRoleTreeChecks) return;
        if (!CanSavePermission || _selectedRole.RoleID <= 0) return;
        SyncRolePermissionListFromTree();
    }

    private void SyncRolePermissionListFromTree()
    {
        if (rolePermissionTree == null) return;
        var checkedIds = rolePermissionTree.GetCheckedNodeInfo()
            .Where(n => n.Checked == true && n.DataItem is SacPermissionItem)
            .Select(n => ((SacPermissionItem)n.DataItem).ActionID)
            .ToHashSet();
        foreach (var item in _rolePermissionList)
            item.IsAllow = checkedIds.Contains(item.ActionID);
    }

    protected void SaveRolePermissions()
    {
        if (_selectedRole.RoleID <= 0)
        {
            ShowMessage("ابتدا گروه دسترسی را ذخیره یا انتخاب کنید.");
            return;
        }
        try
        {
            SyncRolePermissionListFromTree();
            _bllPermission.SaveRolePermissionList(_rolePermissionList, _selectedRole.RoleID, _AppDataState.Oper.OperPersID);
            LoadRolePermissions();
            if (_HasSelectedUser) LoadUserRoleList();
            if (_AppDataState.Oper.OperID == _resu.ResuID)
                _AppDataState.dtSACUserPermission = _bllOper.GetSACUserPermission(_resu.ResuID);
            ShowMessage("دسترسی‌های گروه با موفقیت ذخیره شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در ذخیره دسترسی‌های گروه: " + ex.Message);
        }
    }

    protected void LoadUserRoleList()
    {
        if (!_HasSelectedUser)
        {
            _userRoleList = new();
            return;
        }
        try
        {
            _userRoleList = _bllPermission.GetUserRoleList(_resu.ResuID);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در خواندن نقش‌های کاربر: " + ex.Message);
        }
    }

    protected void SetUserRole(SacUserRoleItem role, bool value)
    {
        if (role == null || !CanSavePermission) return;
        role.IsAssigned = value;
        role.IsChanged = true;
    }

    protected void ShowApplyUserRolesConfirm()
    {
        if (!_HasSelectedUser)
        {
            ShowMessage("ابتدا کاربر را انتخاب کنید.");
            return;
        }

        // اگر کاربر قبلاً دسترسی مستقیم داشته باشد، طبق استاندارد جدید قبل از نشاندن گروه‌ها هشدار می‌دهیم.
        // بعد از اعمال گروه، دسترسی مستقیم فقط برای موارد استثنا/Override دوباره توسط مدیر قابل اضافه شدن است.
        if (_AllowedCount > 0)
        {
            _roleConfirmPopupVisible = true;
            return;
        }

        ApplyUserRolesAsBase();
    }

    protected void CloseRoleConfirmPopup()
    {
        _roleConfirmPopupVisible = false;
    }

    protected void ApplyUserRolesAsBase()
    {
        if (!_HasSelectedUser)
        {
            ShowMessage("ابتدا کاربر را انتخاب کنید.");
            return;
        }

        try
        {
            _bllPermission.SaveUserRoleList(_userRoleList, _resu.ResuID, _AppDataState.Oper.OperPersID, clearDirectPermissions: true);
            _roleConfirmPopupVisible = false;
            LoadUserRoleList();
            LoadPermissionList();
            if (_AppDataState.Oper.OperID == _resu.ResuID)
                _AppDataState.dtSACUserPermission = _bllOper.GetSACUserPermission(_resu.ResuID);
            ShowMessage("گروه‌های انتخاب‌شده به عنوان مبنای دسترسی کاربر ثبت شد و دسترسی‌های قبلی با دسترسی‌های گروه جایگزین شد. اکنون دسترسی‌های گروه در درخت کاربر هم دیده می‌شود و در صورت نیاز می‌توانید موارد خاص را از درخت اصلی اضافه کنید.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در ذخیره گروه‌های کاربر: " + ex.Message);
        }
    }

    protected string RoleRowClass(SacRole role) => _selectedRole.RoleID == role.RoleID ? "table-primary" : "";

    protected class DepAccessRow
    {
        public int DepID { get; set; }
        public string DepName { get; set; } = string.Empty;
        public int EncActionID { get; set; }
        public int PageActionID { get; set; }
        public bool EncAllowed { get; set; }
        public bool PageAllowed { get; set; }
    }

    private void ShowMessage(string message, bool isWarning = true)
    {
        _PopMsgBodyMessage = message;
        _PopMsgHeaderText = "پیام";
        _ButtonText1 = "تائید";
        _IsWarningMessage = isWarning;
        _PopMsgVisible = true;
    }

    #region PopMsg

    protected string _PopMsgBodyMessage { get; set; } = "";
    protected string _PopMsgHeaderText { get; set; } = "";
    protected string _ButtonText1 { get; set; } = "";
    protected bool _PopMsgVisible { get; set; }
    protected bool _IsWarningMessage { get; set; }

    protected void PopMsgClosed()
    {
        _PopMsgVisible = false;
    }

    #endregion

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}
