using BLL;
using DAL;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Shared.UC.SF;

public partial class SFTroponin : ComponentBase
{
    protected SFForm _bllSFForm = new();
    protected BLL.Models.SFForm _form = new();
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
        _form = new BLL.Models.SFForm();
        _form.EncID = _AppDataState.EncCur.EncID;

        if (_AppDataState.PageState.PageID > 0)
        {
            _form.CRUD = 1;
            _form.FormID = 25;
            _form.PageID = _AppDataState.PageState.PageID;
            _form.ServiceCode = _AppDataState.DrState.SRID;
            _form = _bllSFForm.SFFormCRUD(_form);
        }

        if (SFRecID > 0)
        {
            _form.CRUD = 1;
            _form.ID = SFRecID;
            _form.EncID = 0;
            _form = _bllSFForm.SFFormCRUD(_form);
        }
    }

    private async Task AsyncSave()
    {
        _EnableSave = false;
        LoadingPanelText = "در حال ذخیره ...";
        PanelVisible = true;

        await Task.Run(() => DoSave());

        PanelVisible = false;
        _EnableSave = true;
    }

    protected void DoSave()
    {
        _form.CRUD = 0;

        if (_form.ID > 0)
            _form.CRUD = 2;

        if (SFRecID == -1)
        {
            _form.EncID = _AppDataState.EncCur.EncID;
            _form.PageID = _AppDataState.PageState.PageID;
            _form.ServiceCode = _AppDataState.DrState.SRID;
        }

        _form.CentID = 1;
        _form.FormID = 25;
        _form.UserPersID = _AppDataState.Oper.OperPersID;

        _form = _bllSFForm.SFFormCRUD(_form);

        MyToast.ToastShow("ذخیره گردید", null);
    }

    protected void DoCancel()
    {
        if (SFRecID == -1) NavigationManager.NavigateTo("./Page");

        if (SFRecID >= 0) SFClose();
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
        _PopupReportHeaderText = "Troponin Report";
        _RepID = "100026";
        _Connstr = CSet.cnStringHIS;
        _var1 = _form.ID.ToString();
    }

    private void PopupReportClosed()
    {
        _PopupReportDialogVisible = false;
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}