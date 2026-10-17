using BLL.Models;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using UI.APK;

namespace UI.Components.Pages.Def;

public partial class DefMain : ComponentBase
{
    protected ADR _adrDef = new();

    protected BLL.ADR _bllADR = new();

    private string _TSQL;
    private Type? _typeComonent = null;

    private List<ADR> AdrDefineList = new();

    protected string PageTitle = "/ تعاریف ";
    private Type? selectedType;

    private DxTreeView treeDefList;

    protected bool isDefListExpanded;

    private void ExpandDefList()
    {
        isDefListExpanded = true;
    }

    private void CollapseDefList()
    {
        isDefListExpanded = false;
    }


    protected override void OnInitialized()
    {
        AdrDefineList = _bllADR.GetAdrList("DefineList", "ID>0");
        AddServiceAccessMatrixEntry();
    }

    private void AddServiceAccessMatrixEntry()
    {
        var serviceEntry = AdrDefineList.FirstOrDefault(item =>
            string.Equals(item.ValStr1, "Service", StringComparison.OrdinalIgnoreCase));
        if (serviceEntry is null || AdrDefineList.Any(item =>
                string.Equals(item.ValStr1, "ServiceAccessDepMatrix", StringComparison.OrdinalIgnoreCase)))
            return;

        AdrDefineList.Add(new ADR
        {
            ID = AdrDefineList.Count == 0 ? 1 : AdrDefineList.Max(item => item.ID) + 1,
            ParentID = serviceEntry.ID,
            ParentADID = serviceEntry.ParentADID,
            ADName = "DefineList",
            Name = "دسترسی سرویس‌ها به بخش‌ها",
            ValStr1 = "ServiceAccessDepMatrix",
            SortID = serviceEntry.SortID + 1
        });
    }

    protected void Load()
    {
    }

    protected void DefTreeSelectChanged(TreeViewNodeEventArgs e)
    {
        FormNull();
        treeDefList.CollapseAll();
        treeDefList.ExpandToNode(n => n.Text == e.NodeInfo.Text);
        if (!e.NodeInfo.IsLeaf) treeDefList.SetNodeExpanded(n => n.Text == e.NodeInfo.Text, true);

        _adrDef = AdrDefineList.Find(adr => adr.Name == e.NodeInfo.Text);

        if (!string.IsNullOrEmpty(_adrDef.ValStr1))
        {
            selectedType = _UIVal.Components.TryGetValue(_adrDef.ValStr1, out var componentType)
                ? componentType
                : null;
        }
    }

    private void FormNull()
    {
        selectedType = null;
    }

    #region Inject

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    [Inject] protected UIVal _UIVal { get; set; }

    #endregion
}
