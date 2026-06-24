using BLL.Models;
using BLL.Models.Acc;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;
using ADR = BLL.ADR;

namespace UI.Components.Pages.Acc;

public partial class AccountCode : ComponentBase
{
    private readonly ADR _bllADR = new();

    protected Account _Acc = new();
    protected List<Account> _AccList = new();

    protected BLL.Acc.Account _bllAcc = new();

    protected string _Date, _StartDate;
    protected Oper _oper = new();


    private List<BLL.Models.ADR> AdrAccountLevel = new();
    private List<BLL.Models.ADR> AdrAccountType = new();

    protected string PageTitle = "/ گزارشگیری";
    private DxTreeView treeView;

    protected override void OnInitialized()
    {
        AdrAccountLevel = _bllADR.GetAdrListSP("AccountLevel");
        AdrAccountType = _bllADR.GetAdrList("AccountType", null, "SortID");

        Load();
    }

    protected void Load()
    {
        _Acc.CRUD = 1;
        _Acc.FuncType = 1;
        //_reportRun.UserPersID = _AppDataState.Oper.OperPersID;

        _AccList = _bllAcc.AccCRUD(_Acc);
    }

    protected void SelectAccChanged(TreeViewNodeEventArgs e)
    {
        FormNull();
        //treeView.CollapseAll();
        treeView.ExpandToNode(n => n.Text == e.NodeInfo.Text);
        if (!e.NodeInfo.IsLeaf) treeView.SetNodeExpanded(n => n.Text == e.NodeInfo.Text, true);

        _Acc = (Account)e.NodeInfo.DataItem;
    }

    private void FormNull()
    {
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}