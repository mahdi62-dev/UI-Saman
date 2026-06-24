using BLL;
using DAL;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Shared.UC.SF;

public partial class SFVaricoseVeins : ComponentBase
{
    protected Report _bllReport = new();
    protected BLL.SFVaricoseVeins _bllSFVaricoseVeins = new();

    protected BLL.Models.SFVaricoseVeins _SFVaricoseVeins = new();

    protected string _SFVaricoseVeinsDate = string.Empty;
    protected string LoadingPanelText;
    private Toast MyToast = new();
    protected bool PanelVisible, _EnableSave = true;
    protected bool _PopupDialogVisible { get; set; } = false;
    protected bool _PopupReportDialogVisible { get; set; }
    protected string _PopupReportHeaderText { get; set; }
    protected string _RepID { get; set; } = "";
    protected string _var1 { get; set; }
    protected string _Connstr { get; set; }
    [Parameter] public int SFRecID { get; set; } = -1;

    [Parameter] public EventCallback<int> SFRecIDChanged { get; set; }

    [Parameter] public EventCallback OnSFClose { get; set; }

    protected override void OnParametersSet()
    {
        OnInitialized();
    }

    private async Task SFClose()
    {
        await OnSFClose.InvokeAsync();
    }

    protected override void OnInitialized()
    {
        Load();
    }

    protected void Load()
    {
        _SFVaricoseVeins = new BLL.Models.SFVaricoseVeins();
        _SFVaricoseVeins.EncID = _AppDataState.EncCur.EncID;
        _SFVaricoseVeinsDate = string.Empty;

        if (_AppDataState.PageState.PageID > 0)
        {
            _SFVaricoseVeins.CRUD = 1;
            _SFVaricoseVeins.PageID = _AppDataState.PageState.PageID;
            _SFVaricoseVeins.ServiceCode = _AppDataState.DrState.SRID;
            _SFVaricoseVeins = _bllSFVaricoseVeins.SFVaricoseVeinsCRUD(_SFVaricoseVeins);
        }

        if (SFRecID > 0)
        {
            _SFVaricoseVeins.CRUD = 1;
            _SFVaricoseVeins.SFVaricoseVeinsID = SFRecID;
            _SFVaricoseVeins.EncID = 0;
            _SFVaricoseVeins = _bllSFVaricoseVeins.SFVaricoseVeinsCRUD(_SFVaricoseVeins);
        }

        if (_SFVaricoseVeins.Date != null) _SFVaricoseVeinsDate = "Date:" + _SFVaricoseVeins.Date.Substring(0, 10);
    }

    private async Task AsyncSave()
    {
        _EnableSave = false;
        LoadingPanelText = "در حال ذخیره ...";
        PanelVisible = true;

        await Task.Run(() => DoSave());

        PanelVisible = false;
        _EnableSave = true;

        Load();
    }

    protected void DoSave()
    {
        _SFVaricoseVeins.CRUD = 0;

        if (_SFVaricoseVeins.SFVaricoseVeinsID > 0)
            _SFVaricoseVeins.CRUD = 2;

        if (SFRecID == -1)
        {
            _SFVaricoseVeins.EncID = _AppDataState.EncCur.EncID;
            _SFVaricoseVeins.PageID = _AppDataState.PageState.PageID;
            _SFVaricoseVeins.ServiceCode = _AppDataState.DrState.SRID;
        }

        _SFVaricoseVeins.UserPersID = _AppDataState.Oper.OperPersID;

        _SFVaricoseVeins = _bllSFVaricoseVeins.SFVaricoseVeinsCRUD(_SFVaricoseVeins);

        if (_SFVaricoseVeins.Date != null) _SFVaricoseVeinsDate = "Date:" + _SFVaricoseVeins.Date.Substring(0, 10);

        MyToast.ToastShow("ذخیره گردید", null);
    }

    private async Task AsyncPrint()
    {
        LoadingPanelText = "در حال ایجاد گزارش ...";
        PanelVisible = true;

        await Task.Run(() => DoPrint());
        PanelVisible = false;

        _PopupReportDialogVisible = true;
    }

    protected void DoPrint()
    {
        _PopupReportHeaderText = "ریپورت فرم واریس";
        _RepID = "100022";
        _Connstr = CSet.cnStringHIS;
        _var1 = _SFVaricoseVeins.SFVaricoseVeinsID.ToString();
    }

    private void PopupReportClosed()
    {
        _PopupReportDialogVisible = false;
    }

    protected void DoCancel()
    {
        if (SFRecID == -1) NavigationManager.NavigateTo("./Page");

        if (SFRecID >= 0) SFClose();
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}