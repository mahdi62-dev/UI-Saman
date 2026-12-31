using BLL;
using DAL;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;
using UI.Components.Shared.UC.Voice;

namespace UI.Components.Shared.UC.SF;

public partial class SFHeartEcho : ComponentBase
{
    protected ADR _bllADR = new();
    protected Report _bllReport = new();
    protected BLL.SFHeartEcho _bllSFHeartEcho = new();

    protected BLL.Models.SFHeartEcho _echo = new();
    protected string _echoDate = string.Empty;

    private bool _PopupShowReport = false, _EnableSave = true;
    protected bool _CloseConfirmPopupVisible;
    protected bool _CloseConfirmResult;
    private bool _CloseConfirmSaveRequested;
    private List<BLL.Models.ADR> AdrSFEchoAorticRootSizeList = new();
    private List<BLL.Models.ADR> AdrSFEchoChamberList = new();
    private List<BLL.Models.ADR> AdrSFEchoDiastolicFunctionList = new();
    private List<BLL.Models.ADR> AdrSFEchoIVCRespiratoryCollapse = new();
    private List<BLL.Models.ADR> AdrSFEchoIVCStatus = new();

    private List<BLL.Models.ADR> AdrSFEchoLASizeList = new();
    private List<BLL.Models.ADR> AdrSFEchoLVFunctionList = new();
    private List<BLL.Models.ADR> AdrSFEchoLVSizeList = new();
    private List<BLL.Models.ADR> AdrSFEchoLVThicknessList = new();


    private List<BLL.Models.ADR> AdrSFEchoPEGradeList = new();
    private List<BLL.Models.ADR> AdrSFEchoPericardiumList = new();
    private List<BLL.Models.ADR> AdrSFEchoRASizeList = new();
    private List<BLL.Models.ADR> AdrSFEchoRegurgitationSeverityList = new();
    private List<BLL.Models.ADR> AdrSFEchoRVFunctionList = new();
    private List<BLL.Models.ADR> AdrSFEchoRVSizeList = new();
    private List<BLL.Models.ADR> AdrSFEchoSPAPSeverityList = new();
    private List<BLL.Models.ADR> AdrSFEchoStenosisTypeList = new();
    private List<BLL.Models.ADR> AdrSFEchoThoracicAortList = new();
    private List<BLL.Models.ADR> AdrYN = new();
    protected string LoadingPanelText;

    private Toast MyToast = new();
    protected bool PanelVisible;

    [Parameter] public int SFRecID { get; set; } = -1;

    protected bool _PopupReportDialogVisible { get; set; }
    protected string _PopupReportHeaderText { get; set; }
    protected string _RepID { get; set; } = "";
    protected string _var1 { get; set; }
    protected string _Connstr { get; set; }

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
        AdrSFEchoLASizeList = _bllADR.GetAdrList("SFEchoLASize", null);
        AdrSFEchoAorticRootSizeList = _bllADR.GetAdrList("SFEchoAorticRootSize", null);
        AdrSFEchoRASizeList = _bllADR.GetAdrList("SFEchoRASize", null);
        AdrSFEchoLVSizeList = _bllADR.GetAdrList("SFEchoLVSize", null);
        AdrSFEchoLVFunctionList = _bllADR.GetAdrList("SFEchoLVFunction", null);
        AdrSFEchoLVThicknessList = _bllADR.GetAdrList("SFEchoLVThickness", null);
        AdrSFEchoDiastolicFunctionList = _bllADR.GetAdrList("SFEchoDiastolicFunction", null);
        AdrSFEchoRegurgitationSeverityList = _bllADR.GetAdrList("SFEchoRegurgitationSeverity", null);
        AdrSFEchoIVCStatus = _bllADR.GetAdrList("SFEchoIVCStatus", null);
        AdrSFEchoStenosisTypeList = _bllADR.GetAdrList("SFEchoStenosisType", null);
        AdrSFEchoRVSizeList = _bllADR.GetAdrList("SFEchoRVSize", null);
        AdrSFEchoRVFunctionList = _bllADR.GetAdrList("SFEchoRVFunction", null);
        AdrSFEchoThoracicAortList = _bllADR.GetAdrList("SFEchoThoracicAort", null);
        AdrSFEchoSPAPSeverityList = _bllADR.GetAdrList("SFEchoSPAPSeverity", null);
        AdrSFEchoChamberList = _bllADR.GetAdrList("SFEchoChamber", null);
        AdrSFEchoPericardiumList = _bllADR.GetAdrList("SFEchoPericardium", null);
        AdrSFEchoPEGradeList = _bllADR.GetAdrList("SFEchoPEGrade", null);
        AdrYN = _bllADR.GetAdrList("YesNo", null);
        AdrSFEchoIVCRespiratoryCollapse = _bllADR.GetAdrList("SFEchoIVCRespiratoryCollapse", null);
    }

    protected void Load()
    {
        _echo = new BLL.Models.SFHeartEcho();
        _echo.EncID = _AppDataState.EncCur.EncID;
        _echoDate = string.Empty;

        if (_AppDataState.PageState.PageID > 0)
        {
            _echo.CRUD = 1;
            _echo.PageID = _AppDataState.PageState.PageID;
            _echo.ServiceCode = _AppDataState.DrState.SRID;

            _echo = _bllSFHeartEcho.SFHeartEchoCUD(_echo);
        }

        if (SFRecID > 0)
        {
            _echo.CRUD = 1;
            _echo.SFHeartEchoID = SFRecID;
            _echo.EncID = 0;
            _echo = _bllSFHeartEcho.SFHeartEchoCUD(_echo);
        }

        if (_echo.SFHeartEchoID == 0 || string.IsNullOrEmpty(_echo.SFHeartEchoID.ToString())) LoadDefaultVal();

        if (_echo.Date != null) _echoDate = "Date:" + _echo.Date.Substring(0, 10);
    }

    private void LoadDefaultVal()
    {
        _echo.AtriumLASize = 1;
        _echo.AtriumRASize = 1;

        _echo.LVSize = 1;
        _echo.LVFunction = 1;
        _echo.LVThickness = 1;

        _echo.RVSize = 1;
        _echo.RVFunction = 1;

        _echo.TricRegurgitationSeverity = 1;
        _echo.TricStenosisType = 1;
        _echo.TricSPAPSeverity = 1;

        _echo.PlumRegurgitationSeverity = 1;
        _echo.PlumStenosisType = 1;

        _echo.IVCStatus = 1;
        _echo.IVCRespiratoryCollapse = 1;

        _echo.Pericardium = 1;

        _echo.AortRegurgitationSeverity = 1;
        _echo.AortStenosis = 1;
        _echo.AortThoracicAort = 1;
        _echo.AtriumAorticRootSize = 1;

        _echo.MitralRegurgitationSeverity = 1;
        _echo.MitralStenosisType = 1;
        _echo.AortStenosisType = 1;
    }

    private async Task AsyncSave()
    {
        _EnableSave = false;
        LoadingPanelText = "در حال ذخیره ...";
        PanelVisible = true;

        await Task.Run(() => DoSave());
        await ClearEchoVoiceHighlightsAsync();

        PanelVisible = false;
        _EnableSave = true;
    }

    private async Task AsyncPrint()
    {
        LoadingPanelText = "در حال ایجاد گزارش ...";
        PanelVisible = true;

        await Task.Run(() => DoPrint());
        PanelVisible = false;

        _PopupReportDialogVisible = true;
    }

    private string _VoiceApplySummary = "";
    private EchoVoiceDraftInput? _EchoVoiceInput;

    private Task OpenEchoVoiceFromToolbarAsync() =>
        _EchoVoiceInput?.OpenFromToolbarAsync() ?? Task.CompletedTask;

    private async Task ApplyVoiceTranscriptAsync(string transcript)
    {
        var options = new Dictionary<string, List<BLL.Models.ADR>>
        {
            ["AdrSFEchoLASizeList"] = AdrSFEchoLASizeList,
            ["AdrSFEchoRASizeList"] = AdrSFEchoRASizeList,
            ["AdrSFEchoAorticRootSizeList"] = AdrSFEchoAorticRootSizeList,
            ["AdrSFEchoLVSizeList"] = AdrSFEchoLVSizeList,
            ["AdrSFEchoLVFunctionList"] = AdrSFEchoLVFunctionList,
            ["AdrSFEchoLVThicknessList"] = AdrSFEchoLVThicknessList,
            ["AdrSFEchoDiastolicFunctionList"] = AdrSFEchoDiastolicFunctionList,
            ["AdrSFEchoRVSizeList"] = AdrSFEchoRVSizeList,
            ["AdrSFEchoRVFunctionList"] = AdrSFEchoRVFunctionList,
            ["AdrSFEchoRegurgitationSeverityList"] = AdrSFEchoRegurgitationSeverityList,
            ["AdrSFEchoStenosisTypeList"] = AdrSFEchoStenosisTypeList,
            ["AdrSFEchoThoracicAortList"] = AdrSFEchoThoracicAortList,
            ["AdrSFEchoSPAPSeverityList"] = AdrSFEchoSPAPSeverityList,
            ["AdrSFEchoIVCStatus"] = AdrSFEchoIVCStatus,
            ["AdrSFEchoIVCRespiratoryCollapse"] = AdrSFEchoIVCRespiratoryCollapse,
            ["AdrSFEchoPericardiumList"] = AdrSFEchoPericardiumList,
            ["AdrSFEchoPEGradeList"] = AdrSFEchoPEGradeList
        };

        _echo.VoiceTranscript = transcript;
        var result = EchoVoiceFieldUpdater.Apply(_echo, transcript, options);
        _VoiceApplySummary = result.AppliedCount == 0
            ? "No form fields matched the spoken field names. No fields changed."
            : $"Updated {result.AppliedCount} field(s): {string.Join(", ", result.Applied)}. Not saved. Review before using Save.";
        if (result.Skipped.Count > 0)
            _VoiceApplySummary += $" Skipped {result.Skipped.Count} field(s) with unclear or invalid values.";

        await InvokeAsync(StateHasChanged);
        try
        {
            var module = await JSRuntime.InvokeAsync<IJSObjectReference>("import", "./js/localLvefVoice.js");
            try { await module.InvokeVoidAsync("applyEchoVoiceHighlights", result.AppliedProperties, result.SkippedProperties); }
            finally { await module.DisposeAsync(); }
        }
        catch { /* Keep field updates even if visual highlighting is unavailable. */ }
    }

    private async Task ClearEchoVoiceHighlightsAsync()
    {
        _VoiceApplySummary = "";
        try
        {
            var module = await JSRuntime.InvokeAsync<IJSObjectReference>("import", "./js/localLvefVoice.js");
            try { await module.InvokeVoidAsync("clearEchoVoiceHighlights"); }
            finally { await module.DisposeAsync(); }
        }
        catch { }
        await InvokeAsync(StateHasChanged);
    }

    protected void DoSave()
    {
        _echo.CRUD = 0;

        if (_echo.SFHeartEchoID > 0)
            _echo.CRUD = 2;

        if (SFRecID == -1)
        {
            _echo.EncID = _AppDataState.EncCur.EncID;
            _echo.PageID = _AppDataState.PageState.PageID;
            _echo.ServiceCode = _AppDataState.DrState.SRID;
        }

        _echo.UserPersID = _AppDataState.Oper.OperPersID;

        _echo = _bllSFHeartEcho.SFHeartEchoCUD(_echo);

        if (_echo.Date != null) _echoDate = "Date:" + _echo.Date.Substring(0, 10);

        MyToast.ToastShow("ذخیره گردید", null);
    }

    protected void DoPrint()
    {
        _PopupReportHeaderText = "ریپورت اکو";
        _RepID = "100021";
        _Connstr = CSet.cnStringHIS;
        _var1 = _echo.SFHeartEchoID.ToString();
    }

    private void PopupReportClosed()
    {
        _PopupReportDialogVisible = false;
    }

    protected void DoCancel()
    {
        _CloseConfirmResult = false;
        _CloseConfirmSaveRequested = false;
        _CloseConfirmPopupVisible = true;
    }

    private Task CloseConfirmResultChanged(bool result)
    {
        _CloseConfirmResult = result;
        _CloseConfirmSaveRequested = result;
        return Task.CompletedTask;
    }

    private async Task CloseConfirmClosed()
    {
        _CloseConfirmPopupVisible = false;

        if (_CloseConfirmSaveRequested)
        {
            _EnableSave = false;
            LoadingPanelText = "در حال ذخیره ...";
            PanelVisible = true;

            await Task.Run(() => DoSave());
            await ClearEchoVoiceHighlightsAsync();

            PanelVisible = false;
            _EnableSave = true;
        }

        await CloseWithoutConfirm();
    }

    private async Task CloseWithoutConfirm()
    {
        if (SFRecID == -1)
        {
            NavigationManager.NavigateTo("./Page");
            return;
        }

        if (SFRecID >= 0)
            await SFClose();
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}