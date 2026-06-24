using API.APP;
using BLL;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Shared.UC.SF;

public partial class SFHeartMedicalHistory : ComponentBase
{
    private readonly Lib _appLib = new();
    protected ADR _bllADR = new();
    protected SFHeartMD _bllSFHeartMD = new();
    protected string _BMICss = " text-black";

    protected BLL.Models.SFHeartMD _md = new();

    protected List<object> _selList = new();

    protected string _selStringName = "";
    protected List<BLL.Models.ADR> AdrSFHeartMDCardiacSound = new();
    protected List<BLL.Models.ADR> AdrSFHeartMDLowerLimb = new();
    protected List<BLL.Models.ADR> AdrSFHeartMDLungSound = new();

    protected string CaptionCssBPDl = " text-success";
    protected string CaptionCssBPDr = " text-success";
    protected string CaptionCssBPSl = " text-success";
    protected string CaptionCssBPSr = " text-success";
    protected string LoadingPanelText, _BMIText1 = "", _BMIText2 = "";
    private Toast MyToast = new();
    protected bool PanelVisible, _EnableSave = true;

    protected List<BLL.Models.ADR> AdrSFHeartChiefComplaint { get; set; }
    protected bool ShowAdrPopup { get; set; }
    protected bool ShowCompareLabResultsPopup { get; set; }
    [Parameter] public EventCallback<string> OnLoad { get; set; }
    private IReadOnlyList<object> SelectedDataItems { get; set; }
    [Parameter] public EventCallback OnClose { get; set; }

    public Task OnSaveLoad()
    {
        return OnLoad.InvokeAsync();
    }

    protected override void OnInitialized()
    {
        AdrSFHeartChiefComplaint = _bllADR.GetAdrList("ChiefComplaint", "ID > 0 AND isDisable = 0");
        Load();
        CalcBMI();
    }

    protected void Load()
    {
        _md = new BLL.Models.SFHeartMD();
        _md.CRUD = 1;
        _md.FuncType = 1;
        _md.EncID = _AppDataState.EncCur.EncID;

        _md = _bllSFHeartMD.SFHeartMDCUD(_md);

        //Load MD Last
        if (_md.SFHeartMDID == 0)
        {
            _md.CRUD = 1;
            _md.FuncType = 2;
            _md.EncID = _AppDataState.EncCur.EncID;
            _md.PatientID = _AppDataState.EncCur.PatientID;

            _md = _bllSFHeartMD.SFHeartMDCUD(_md);

            _md.SFHeartMDID = 0;
        }

        //-------
        CaptionCssLeft();
        CaptionCssRight();
        _BMICss = _appLib.CssBMI(_md.BMI);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender) DataLoad();
    }

    private async Task AsyncSave()
    {
        _EnableSave = false;
        LoadingPanelText = "در حال ذخیره ...";
        PanelVisible = true;

        await Task.Run(() => DoSave());

        PanelVisible = false;
        _EnableSave = true;

        OnSaveLoad();
    }

    protected void DoSave()
    {
        GetValue();

        _md.CRUD = 0;
        _md.FuncType = 1;

        if (_md.SFHeartMDID > 0)
            _md.CRUD = 2;

        _md.EncID = _AppDataState.EncCur.EncID;
        _md.UserPersID = _AppDataState.Oper.OperPersID;
        _md = _bllSFHeartMD.SFHeartMDCUD(_md);

        MyToast.ToastShow("ذخیره گردید", null);
    }

    private async Task DoCancel()
    {
        await OnClose.InvokeAsync();
    }

    protected void CaptionCssLeft()
    {
        CaptionCssBPDl = " text-success";
        CaptionCssBPSl = " text-success";

        if (Convert.ToInt32(_md.LeftBPDiastolic) > 130) CaptionCssBPDl = " text-danger";

        if (Convert.ToInt32(_md.LeftBPSystolic) > 80) CaptionCssBPSl = " text-danger";
    }

    protected void CaptionCssRight()
    {
        CaptionCssBPDr = " text-success";
        CaptionCssBPSr = " text-success";

        if (Convert.ToInt32(_md.RightBPDiastolic) > 130) CaptionCssBPDr = " text-danger";

        if (Convert.ToInt32(_md.RightBPSystolic) > 80) CaptionCssBPSr = " text-danger";
    }

    protected void GetValue()
    {
        if (SelectedDataItems != null)
        {
            _md.ChiefComplaint = string.Empty;
            _selList = SelectedDataItems.ToList();

            foreach (var item in _selList)
            {
                var n = (BLL.Models.ADR)item;

                _md.ChiefComplaint = _md.ChiefComplaint + n.ID + ",";
            }
        }

        if (_md.ChiefComplaint == "") _md.ChiefComplaint = null;
    }

    protected void DataLoad()
    {
        var selItems = _md.ChiefComplaint;

        SelectedDataItems = new List<object>();

        if (!string.IsNullOrEmpty(selItems))
        {
            //selItems = selItems.Substring(0, selItems.Length - 1);
            var items = selItems?.Split(',')?.Select(int.Parse)?.ToList();

            var myList = SelectedDataItems.ToList();

            foreach (var item in items) myList.Add(AdrSFHeartChiefComplaint.Find(r => r.ID == item));
            SelectedDataItems = myList;
            StateHasChanged();
        }
    }

    protected void DoDrSearch(string val)
    {
        if (val == "")
        {
            //AdrSFHeartChiefComplaint = _bllADR.GetAdrList("ChiefComplaint", "ID > 0");
        }
        //AdrSFHeartChiefComplaint = AdrSFHeartChiefComplaint.FindAll(r => r.Name.Contains(val));
    }

    private void PopupAdrClosed()
    {
        ShowAdrPopup = false;
    }

    protected void CalcBMI()
    {
        if (_md.Height < _md.Weight || _md.Height == 0 || _md.Weight == 0)
        {
            _md.BMI = 0;
            _md.BMIText = "";
            _BMICss = " text-black";
            return;
        }

        var BMICalc = _appLib.CalcBMI(_md.Height, _md.Weight, _AppDataState.EncCur.Age, _AppDataState.EncCur.Gender);

        _md.BMI = Math.Round(BMICalc.Item1, 2);

        _md.BMIText = BMICalc.Item2;

        _BMIText1 = BMICalc.Item6;
        _BMIText2 = BMICalc.Item7;

        _BMICss = _appLib.CssBMI(_md.BMI);
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}