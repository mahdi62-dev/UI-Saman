using BLL;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Shared.UC.SF;

public partial class SFHeartEST : ComponentBase
{
    protected ADR _bllADR = new();
    protected BLL.SFHeartEST _bllSFHeartEST = new();

    protected BLL.Models.SFHeartEST _est = new();

    protected string _estDate = string.Empty;

    protected IEnumerable<BLL.Models.ADR> AdrPN = new List<BLL.Models.ADR>();
    private IEnumerable<int> Languages = new[] { 5, 6, 7 };
    protected string LoadingPanelText;
    private Toast MyToast = new();
    protected bool PanelVisible, _EnableSave = true;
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
        AdrPN = _bllADR.GetAdrList("PositiveNegative", null);
    }

    protected void Load()
    {
        _est = new BLL.Models.SFHeartEST();
        _est.EncID = _AppDataState.EncCur.EncID;
        _estDate = string.Empty;

        if (_AppDataState.PageState.PageID > 0)
        {
            _est.CRUD = 1;
            _est.PageID = _AppDataState.PageState.PageID;
            _est.ServiceCode = _AppDataState.DrState.SRID;
            _est = _bllSFHeartEST.SFHeartESTCUD(_est);
        }

        if (SFRecID > 0)
        {
            _est.CRUD = 1;
            _est.SFHeartESTID = SFRecID;
            _est.EncID = 0;
            _est = _bllSFHeartEST.SFHeartESTCUD(_est);
        }

        if (_est.Date != null) _estDate = "Date:" + _est.Date.Substring(0, 10);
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
        _est.CRUD = 0;

        if (_est.SFHeartESTID > 0)
            _est.CRUD = 2;

        if (SFRecID == -1)
        {
            _est.EncID = _AppDataState.EncCur.EncID;
            _est.PageID = _AppDataState.PageState.PageID;
            _est.ServiceCode = _AppDataState.DrState.SRID;
        }


        _est = _bllSFHeartEST.SFHeartESTCUD(_est);

        if (_est.Date != null) _estDate = "Date:" + _est.Date.Substring(0, 10);
        MyToast.ToastShow("ذخیره گردید", null);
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