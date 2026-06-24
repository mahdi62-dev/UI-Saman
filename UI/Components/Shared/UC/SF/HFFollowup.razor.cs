using System.Text.Encodings.Web;
using System.Text.Json;
using BLL;
using BLL.Models;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;
using ADR = BLL.ADR;
using SFForm = BLL.SFForm;

namespace UI.Components.Shared.UC.SF;

public partial class HFFollowup : ComponentBase
{
    protected ADR _bllADR = new();

    protected HeartFailureFollowup _bllHeartFailureFollowup = new();

    protected SFForm _bllSFForm = new();

    protected bool _EnableSave = true;

    protected BLL.Models.SFHeartEST _est = new();
    protected BLL.Models.SFForm _form = new();
    protected List<HeartFailureFollowupHistoryItem> _HeartFailureFollowupHistoryItemList = new();
    protected List<HeartFailureFollowupHistoryItem> _HeartFailureFollowupHistoryItemList1 = new();

    protected HFFormFollowup _HFFormFollowup = new();
    protected bool _IsSaveEnable = true;

    protected IEnumerable<BLL.Models.ADR> AdrPN = new List<BLL.Models.ADR>();
    protected IEnumerable<BLL.Models.ADR> AdrQ1 = new List<BLL.Models.ADR>();
    protected IEnumerable<BLL.Models.ADR> AdrQ2 = new List<BLL.Models.ADR>();
    protected IEnumerable<BLL.Models.ADR> AdrQ3 = new List<BLL.Models.ADR>();
    protected IEnumerable<BLL.Models.ADR> AdrQ4 = new List<BLL.Models.ADR>();
    protected IEnumerable<BLL.Models.ADR> AdrQ5 = new List<BLL.Models.ADR>();
    protected IEnumerable<BLL.Models.ADR> AdrQ6 = new List<BLL.Models.ADR>();
    protected IEnumerable<BLL.Models.ADR> AdrQ7 = new List<BLL.Models.ADR>();
    protected IEnumerable<BLL.Models.ADR> AdrQ8 = new List<BLL.Models.ADR>();

    protected string LoadingPanelText;

    private Toast MyToast = new();
    protected bool PanelVisible;
    private IGrid MyGrid { get; set; }
    [Parameter] public EventCallback OnSFClose { get; set; }
    [Parameter] public int EncID { get; set; }
    [Parameter] public string Title1 { get; set; }
    [Parameter] public string _TitleInfo { get; set; }


    [Parameter] public string Date { get; set; }
    [Parameter] public bool _PopupDialogVisible { get; set; }
    [Parameter] public EventCallback PopupClosed { get; set; }

    protected string _PopMsgBodyMessage { get; set; } = "";
    protected string _PopMsgHeaderText { get; set; } = "";
    protected string _ButtonText1 { get; set; } = "";
    protected bool _PopMsgVisible { get; set; }
    protected bool _IsWarningMessage { get; set; } = false;


    protected override void OnParametersSet()
    {
        OnInitialized();
    }

    protected override void OnInitialized()
    {
        Load();

        AdrPN = _bllADR.GetAdrList("PositiveNegative", null);


        AdrQ1 = _bllADR.GetAdrList("SFHeartFailureFollowUp", "ID IN(0,3,4,5)");
        AdrQ2 = _bllADR.GetAdrList("SFHeartFailureFollowUp", "ID IN(0,1,2)");
        AdrQ3 = _bllADR.GetAdrList("SFHeartFailureFollowUp", "ID IN(0,1,2)");
        AdrQ4 = _bllADR.GetAdrList("SFHeartFailureFollowUp", "ID IN(0,1,2)");
        AdrQ5 = _bllADR.GetAdrList("SFHeartFailureFollowUp", "ID IN(0,2,6,9)");
        AdrQ6 = _bllADR.GetAdrList("SFHeartFailureFollowUp", "ID IN(0,2,7,8)");
        AdrQ7 = _bllADR.GetAdrList("SFHeartFailureFollowUp", "ID IN(0,1,2)");
        AdrQ8 = _bllADR.GetAdrList("SFHeartFailureFollowUp", "ID IN(0,1,2)");
    }

    protected void Load()
    {
        _HeartFailureFollowupHistoryItemList =
            _bllHeartFailureFollowup.DrPrescriptionItemListLoadByEncID(1, 1, EncID, Date);

        _HeartFailureFollowupHistoryItemList1 =
            _bllHeartFailureFollowup.DrPrescriptionItemListLoadByEncID(1, 2, EncID, Date);


        if (_HeartFailureFollowupHistoryItemList.Count == 0)
        {
            _TitleInfo = "";
            _IsSaveEnable = false;
        }

        LoadForm();
    }

    protected void LoadForm()
    {
        _form = new BLL.Models.SFForm();
        _HFFormFollowup = new HFFormFollowup();

        _form.CRUD = 1;
        _form.EncID = EncID;

        _form = _bllSFForm.SFFormCRUD(_form);

        if (!string.IsNullOrEmpty(_form.F2)) _HFFormFollowup = JsonSerializer.Deserialize<HFFormFollowup>(_form.F2);
    }

    private void PopupDialogClose()
    {
        _PopupDialogVisible = false;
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
        //if (_HeartFailureFollowupHistoryItemList.Count == 0)
        //{
        //    _PopMsgBodyMessage = "ابتدا دارو تزریق را وارد نمائید";
        //    _PopMsgHeaderText = "پیام";
        //    _ButtonText1 = "تائید";
        //    _IsWarningMessage = true;
        //    _PopMsgVisible = true;

        //    return;
        //}

        _form = new BLL.Models.SFForm();


        _form.CRUD = 0;

        if (_HeartFailureFollowupHistoryItemList.Count > 0)
            _form.ID = _HeartFailureFollowupHistoryItemList.FirstOrDefault().ID;


        if (_form.ID > 0)
            _form.CRUD = 2;

        _form.EncID = EncID;
        _form.PageID = 0;
        _form.Date = Date;
        _form.CentID = 1;
        _form.FormID = 35;

        var jso = new JsonSerializerOptions();
        jso.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;

        _form.F1 = JsonSerializer.Serialize(_HeartFailureFollowupHistoryItemList, jso);

        jso = new JsonSerializerOptions();
        jso.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;

        _form.F2 = JsonSerializer.Serialize(_HFFormFollowup, jso);


        _form.UserPersID = _AppDataState.Oper.OperPersID;

        _form = _bllSFForm.SFFormCRUD(_form);
        MyToast.ToastShow("ذخیره گردید", null);

        Load();
    }

    private async Task AsyncSaveForm()
    {
        _EnableSave = false;
        LoadingPanelText = "در حال ذخیره ...";
        PanelVisible = true;

        await Task.Run(() => DoSave());

        PanelVisible = false;
        _EnableSave = true;
    }

    protected void PopMsgClosed()
    {
        _PopMsgVisible = false;
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}