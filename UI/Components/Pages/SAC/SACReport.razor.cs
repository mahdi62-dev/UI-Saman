using System.Data;
using BLL.Models;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using UI.APK;
using Personnel = BLL.Personnel;

namespace UI.Components.Pages.SAC;

public partial class SACReport : ComponentBase
{
    protected Personnel _bllPersonnel = new();

    protected BLL.Report _bllReportRun = new();
    protected BLL.SAC.SACReport _bllSACReport = new();

    private DataTable _dtSACReport;
    protected int _PersID;

    protected List<BLL.Models.Personnel> _PersList = new();
    protected ReportQuery _Report = new();
    protected List<ReportQuery> _ReportList = new();
    protected string LoadingPanelText;
    protected string PageTitle = "/ دسترسی کاربران ", _PersName = "";
    protected bool PanelVisible, _EnableSave;
    private DxTreeView treePersList;
    private DxTreeView treeReportList;


    protected override void OnInitialized()
    {
        _PersList = _bllPersonnel.GetPersList("IsDisable=0", null);
        TreeLoadData();
    }

    protected void TreeLoadData()
    {
        _Report.CRUD = 1;
        _Report.FuncType = 5;
        _ReportList = _bllReportRun.GetReportList(_Report);
    }

    protected void DefTreeSelectChanged(TreeViewNodeEventArgs e)
    {
        FormNull();
        _EnableSave = true;

        _PersID = ((BLL.Models.Personnel)e.NodeInfo.DataItem).PersID;
        _PersName = " - " + ((BLL.Models.Personnel)e.NodeInfo.DataItem).Name;
        SACReportLoad(_PersID);
    }

    private void FormNull()
    {
        treeReportList.ClearCheck();
        treeReportList.CollapseAll();
    }

    private void SACReportLoad(int perid)
    {
        _dtSACReport = _bllSACReport.SACReportLoad(perid);
    }

    protected override void OnAfterRender(bool firstRender)
    {
        if (_dtSACReport is null) return;

        foreach (DataRow row in _dtSACReport.Rows)
        {
            treeReportList.SetNodeExpanded(n => ((ReportQuery)n.DataItem).RepID == (int)row["RepID"], true);
            treeReportList.SetNodesChecked(n => ((ReportQuery)n.DataItem).RepID == (int)row["RepID"], true);
        }
    }

    private void CheckingChanged(TreeViewCheckedChangedEventArgs e)
    {
        var ch = treeReportList.GetCheckedNodeInfo();
    }

    private async Task AsyncSave()
    {
        LoadingPanelText = "در حال ذخیره ...";
        PanelVisible = true;

        await Task.Run(() => DoSave());

        PanelVisible = false;
    }

    protected void DoSave()
    {
        if (_PersID == 0) return;

        foreach (var node in treeReportList.GetCheckedNodeInfo())
            _bllSACReport.SACReportSave(((ReportQuery)node.DataItem).RepID, _PersID, node.Checked,
                _AppDataState.Oper.OperPersID);
    }

    #region Inject

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    [Inject] protected UIVal _UIVal { get; set; }

    #endregion
}