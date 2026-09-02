using BLL.Models.SAC;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Shared.UC.Def;

public partial class ReportPermission : ComponentBase
{
    protected ReportUser _selectedUser = new();
    protected ReportUser _copyFromUser = new();
    protected List<ReportUser> _userList = new();
    protected List<ReportPermissionItem> _reportList = new();

    private readonly BLL.SAC.Permission _bllPermission = new();
    private readonly BLL.SAC.SACReport _bllReportPermission = new();

    protected bool _IsEnableSave;
    private DxTreeView treeReportList { get; set; }
    private bool _shouldApplyTreeChecks;
    private bool _isApplyingTreeChecks;
    private int _treeVersion;
    protected string TreeKey => $"{_selectedUser.PersID}-{_treeVersion}";
    private ReportPermissionItem? _selectedReportItem;

    protected bool _HasSelectedUser => _selectedUser.PersID > 0;
    protected bool Can(string permissionKey) => _AppDataState.HasPermission(permissionKey);
    protected bool CanSavePermission => Can("ReportPermission.Save");
    protected int _ReportCount => _reportList.Count;
    protected int _AllowedCount => _reportList.Count(p => p.IsAllow && p.IsRep);
    protected int _ChangedCount => _reportList.Count(p => p.IsChanged);

    protected override void OnInitialized()
    {
        LoadUsers();
        LoadReportCatalog();
    }

    protected void DoRefresh()
    {
        _selectedUser = new ReportUser();
        _copyFromUser = new ReportUser();
        _reportList = new List<ReportPermissionItem>();
        _selectedReportItem = null;
        _IsEnableSave = false;
        LoadUsers();
        LoadReportCatalog();
    }

    protected void SelectUserChanged(ReportUser r)
    {
        _isApplyingTreeChecks = true;
        treeReportList?.ClearCheck();
        _isApplyingTreeChecks = false;

        _reportList = new List<ReportPermissionItem>();
        _selectedReportItem = null;
        _IsEnableSave = false;

        if (r == null)
        {
            _selectedUser = new ReportUser();
            _treeVersion++;
            _shouldApplyTreeChecks = true;
            RefreshTree();
            return;
        }

        _selectedUser = r;
        LoadReportPermissionList();
    }

    protected void SelectCopyUserChanged(ReportUser r)
    {
        _copyFromUser = r ?? new ReportUser();
    }

    protected void DoCopyReportPermission()
    {
        if (_selectedUser.PersID <= 0)
        {
            ShowMessage("کاربر مقصد را انتخاب نمائید");
            return;
        }

        if (_copyFromUser.PersID <= 0)
        {
            ShowMessage("کاربری که می‌خواهید دسترسی گزارشات از او کپی شود را انتخاب نمائید");
            return;
        }

        if (_copyFromUser.PersID == _selectedUser.PersID)
        {
            ShowMessage("کاربر مبدا و مقصد نمی‌تواند یکسان باشد");
            return;
        }

        try
        {
            _bllReportPermission.CopyReportPermission(_copyFromUser.PersID, _selectedUser.PersID, _AppDataState.Oper.OperPersID);
            LoadReportPermissionList();
            _IsEnableSave = false;
            ShowMessage("دسترسی گزارشات با موفقیت از کاربر انتخاب‌شده کپی شد", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در کپی دسترسی گزارشات: " + ex.Message);
        }
    }

    protected void DoSave()
    {
        if (!CheckValidation()) return;

        try
        {
            _bllReportPermission.SaveReportPermissionList(_reportList, _selectedUser.PersID, _AppDataState.Oper.OperPersID);
            LoadReportPermissionList();
            _IsEnableSave = false;
            ShowMessage("دسترسی گزارشات کاربر با موفقیت ذخیره شد", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در ذخیره دسترسی گزارشات: " + ex.Message);
        }
    }

    protected void CheckingChanged(TreeViewCheckedChangedEventArgs e)
    {
        if (_isApplyingTreeChecks) return;
        if (!_HasSelectedUser || !CanSavePermission) return;

        SyncPermissionListFromTree();
        _IsEnableSave = true;
    }

    protected void ReportTreeSelectChanged(TreeViewNodeEventArgs e)
    {
        _selectedReportItem = e.NodeInfo?.DataItem as ReportPermissionItem;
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
        if (_selectedReportItem == null) return;
        var ids = GetSubTreeRepIDs(_selectedReportItem.RepID);
        var hasUnchecked = _reportList.Any(x => ids.Contains(x.RepID) && !x.IsAllow);
        SetSelectedSubTreePermission(hasUnchecked);
    }

    protected void AllowAll()
    {
        if (!_HasSelectedUser) return;

        foreach (var item in _reportList)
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

        foreach (var item in _reportList)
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
        if (treeReportList == null) return;

        var parentIds = _reportList
            .Where(x => _reportList.Any(c => c.ParentID == x.RepID))
            .Select(x => x.RepID)
            .Distinct()
            .ToList();

        foreach (var parentId in parentIds)
            treeReportList.SetNodeExpanded(n => n.DataItem is ReportPermissionItem p && p.RepID == parentId, true);
    }

    protected void CollapseAllTree()
    {
        treeReportList?.CollapseAll();
    }

    private void SetSelectedSubTreePermission(bool isAllow)
    {
        if (_selectedReportItem == null) return;

        var ids = GetSubTreeRepIDs(_selectedReportItem.RepID);
        foreach (var item in _reportList.Where(x => ids.Contains(x.RepID)))
        {
            if (item.IsAllow == isAllow) continue;
            item.IsAllow = isAllow;
            item.IsChanged = true;
        }

        _IsEnableSave = true;
        _shouldApplyTreeChecks = true;
        RefreshTree();
    }

    private HashSet<int> GetSubTreeRepIDs(int parentRepID)
    {
        var result = new HashSet<int> { parentRepID };

        void AddChildren(int parentID)
        {
            var children = _reportList
                .Where(x => x.ParentID == parentID)
                .Select(x => x.RepID)
                .ToList();

            foreach (var childID in children)
            {
                if (!result.Add(childID)) continue;
                AddChildren(childID);
            }
        }

        AddChildren(parentRepID);
        return result;
    }

    private void SyncPermissionListFromTree()
    {
        if (treeReportList == null) return;

        var checkedIds = treeReportList.GetCheckedNodeInfo()
            .Where(n => n.Checked == true && n.DataItem is ReportPermissionItem)
            .Select(n => ((ReportPermissionItem)n.DataItem).RepID)
            .ToHashSet();

        foreach (var item in _reportList)
        {
            var newValue = checkedIds.Contains(item.RepID);
            if (item.IsAllow != newValue)
                item.IsChanged = true;

            item.IsAllow = newValue;
        }
    }

    private void LoadReportCatalog()
    {
        try
        {
            _reportList = _bllReportPermission.GetReportPermissionList(0);
            _treeVersion++;
            _IsEnableSave = false;
            _shouldApplyTreeChecks = true;
            RefreshTree();

            if (_reportList.Count == 0)
                ShowMessage("هیچ گزارشی در SamanReport.dbo.vReport پیدا نشد. لطفاً جدول/ویوی گزارشات را بررسی کنید.");
        }
        catch (Exception ex)
        {
            _reportList = new List<ReportPermissionItem>();
            ShowMessage("خطا در خواندن درخت گزارشات: " + ex.Message);
        }
    }

    private void LoadUsers()
    {
        try
        {
            _userList = _bllPermission.GetUserList(true)
                .Where(x => x.PersID > 0)
                .GroupBy(x => x.PersID)
                .Select(g =>
                {
                    var first = g.OrderByDescending(x => x.ResuID).First();
                    return new ReportUser
                    {
                        PersID = first.PersID,
                        PersName = first.PersName,
                        ResuID = first.ResuID,
                        ResuName = first.ResuName,
                        IsDisable = first.IsDisable
                    };
                })
                .OrderBy(x => x.PersName)
                .ToList();
        }
        catch (Exception ex)
        {
            _userList = new List<ReportUser>();
            ShowMessage("خطا در خواندن لیست کاربران: " + ex.Message);
        }
    }

    private void LoadReportPermissionList()
    {
        if (_selectedUser.PersID <= 0) return;

        try
        {
            _reportList = _bllReportPermission.GetReportPermissionList(_selectedUser.PersID);

            if (IsAdminSelected())
            {
                foreach (var item in _reportList)
                {
                    item.IsAllow = true;
                    item.IsChanged = false;
                }
            }

            _treeVersion++;
            _IsEnableSave = false;
            _shouldApplyTreeChecks = true;
            RefreshTree();
        }
        catch (Exception ex)
        {
            _reportList = new List<ReportPermissionItem>();
            ShowMessage("خطا در خواندن دسترسی گزارشات کاربر: " + ex.Message);
        }
    }

    private bool IsAdminSelected() => _selectedUser.PersID == 1;

    private bool CheckValidation()
    {
        if (_selectedUser.PersID <= 0)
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
        if (!_shouldApplyTreeChecks || treeReportList == null) return;

        _shouldApplyTreeChecks = false;
        _isApplyingTreeChecks = true;

        try
        {
            treeReportList.ClearCheck();

            foreach (var item in _reportList.Where(p => p.IsAllow))
                treeReportList.SetNodesChecked(n => n.DataItem is ReportPermissionItem p && p.RepID == item.RepID, true);

            // طبق خواسته قبلی، درخت‌ها به صورت پیش‌فرض بسته می‌مانند.
            treeReportList.CollapseAll();

            foreach (var item in _reportList)
                item.IsChanged = false;
        }
        finally
        {
            _isApplyingTreeChecks = false;
        }
    }

    private void ShowMessage(string message, bool isWarning = true)
    {
        _PopMsgBodyMessage = message;
        _PopMsgHeaderText = "پیام";
        _ButtonText1 = "تائید";
        _IsWarningMessage = isWarning;
        _PopMsgVisible = true;
    }

    protected string _PopMsgBodyMessage { get; set; } = "";
    protected string _PopMsgHeaderText { get; set; } = "";
    protected string _ButtonText1 { get; set; } = "";
    protected bool _PopMsgVisible { get; set; }
    protected bool _IsWarningMessage { get; set; }

    protected void PopMsgClosed()
    {
        _PopMsgVisible = false;
    }

    protected class ReportUser
    {
        public int PersID { get; set; }
        public string PersName { get; set; } = "";
        public int ResuID { get; set; }
        public string ResuName { get; set; } = "";
        public bool IsDisable { get; set; }
    }

    [Inject] private IJSRuntime JSRuntime { get; set; }
    [Inject] protected NavigationManager NavigationManager { get; set; }
    [Inject] protected AppDataState _AppDataState { get; set; }
}
