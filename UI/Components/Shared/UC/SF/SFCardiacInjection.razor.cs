using System.Text.Encodings.Web;
using System.Text.Json;
using API.APP.HTML;
using BLL.Models;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;
using ADR = BLL.ADR;
using SFForm = BLL.SFForm;

namespace UI.Components.Shared.UC.SF;

public partial class SFCardiacInjection : ComponentBase
{
    protected ADR _bllADR = new();

    //----------------------------------
    protected SFForm _bllSFForm = new();

    protected BLL.Models.SFCardiacInjection _cj = new();
    protected List<DrPrescriptionItem> _drPresciptionItemList = new();
    protected DrPrescriptionItem _DrugItem = new();

    protected BLL.Models.SFForm _form = new();
    protected BLL.Models.ADR _Item = new();
    protected BLL.Models.ADR _UseDose = new();

    protected List<BLL.Models.ADR> AdrDrugItem = new();
    protected List<BLL.Models.ADR> AdrDrugUseDose = new();

    protected string LoadingPanelText;
    private Toast MyToast = new();
    protected bool PanelVisible, _EnableSave = true;

    private TimeSpan Time = TimeSpan.Zero;
    private IGrid MyGrid { get; set; }


    private IReadOnlyList<object> SelectedGridRows { get; set; }
    protected bool _PopupDialogVisible { get; set; } = false;
    protected bool _PopupReportDialogVisible { get; set; }
    protected string _PopupReportHeaderText { get; set; } = null;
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
        AdrDrugItem = _bllADR.GetAdrList("DrPrescriptionItem", "Val1= 3", "Name");
        AdrDrugUseDose = _bllADR.GetAdrList("DrPrescriptionUseDose", null);

        Load();
    }

    protected void Load()
    {
        _DrugItem = new DrPrescriptionItem();

        _form = new BLL.Models.SFForm();
        _form.EncID = _AppDataState.EncCur.EncID;

        if (_AppDataState.PageState.PageID > 0)
        {
            _form.CRUD = 1;
            _form.FormID = 34;
            _form.PageID = _AppDataState.PageState.PageID;
            _form.ServiceCode = _AppDataState.DrState.SRID;
            _form = _bllSFForm.SFFormCRUD(_form);
            if (!string.IsNullOrEmpty(_form.F1))
                _cj = JsonSerializer.Deserialize<BLL.Models.SFCardiacInjection>(_form.F1);
            LoadTime();
        }

        if (SFRecID > 0)
        {
            _form.CRUD = 1;
            _form.ID = SFRecID;
            _form.EncID = 0;
            _form = _bllSFForm.SFFormCRUD(_form);
            if (!string.IsNullOrEmpty(_form.F1))
                _cj = JsonSerializer.Deserialize<BLL.Models.SFCardiacInjection>(_form.F1);
            LoadTime();
        }

        DrugListDataLoad();
        Grid_RecNo();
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
        DrugListGetValue();

        _form.CRUD = 0;

        if (_form.ID > 0)
            _form.CRUD = 2;

        if (SFRecID == -1)
        {
            _cj.EncID = _form.EncID = _AppDataState.EncCur.EncID;
            _cj.PageID = _form.PageID = _AppDataState.PageState.PageID;
            _form.ServiceCode = _AppDataState.DrState.SRID;
        }

        _form.CentID = 1;
        _form.FormID = 34;


        var jso = new JsonSerializerOptions();
        jso.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;

        _form.F1 = JsonSerializer.Serialize(_cj, jso);
        _form.UserPersID = _AppDataState.Oper.OperPersID;

        _form = _bllSFForm.SFFormCRUD(_form);

        MyToast.ToastShow("ذخیره گردید", null);

        _cj.DrugNote = string.Empty;

        Load();
    }

    protected void DoCancel()
    {
        if (SFRecID == -1) NavigationManager.NavigateTo("./Page");

        if (SFRecID >= 0) SFClose();
    }

    private async Task AsyncPrint()
    {
        _EnableSave = false;
        LoadingPanelText = "در حال ایجاد گزارش ...";
        PanelVisible = true;

        await Task.Run(() => DoPrint());
        PanelVisible = false;

        _PopupReportDialogVisible = true;
        _EnableSave = true;
    }

    protected void DoPrint()
    {
    }

    private void PopupReportClosed()
    {
        _PopupReportDialogVisible = false;
    }

    public void OnTimeChanged(TimeSpan newValue)
    {
        _cj.Time = newValue.ToString().Substring(0, 5);
    }

    public void LoadTime()
    {
        if (string.IsNullOrEmpty(_cj.Time)) return;
        Time = TimeSpan.Parse(_cj.Time);
    }

    protected void DoAdd(int itemid, string itemname)
    {
        if (!CheckValidation()) return;

        //if (_DrPrescriptionItem == null) return;

        _DrugItem.ItemID = _Item.ID;
        _DrugItem.ItemName = _Item.Name;

        _DrugItem.UseDose = _UseDose.ID;
        _DrugItem.UseDoseName = _UseDose.Name;

        _DrugItem.DrugNote = _cj.DrugNote;

        _DrugItem.RecNO = _drPresciptionItemList.Count + 1;

        _drPresciptionItemList.Add(_DrugItem);


        _DrugItem = new DrPrescriptionItem();
        _Item = new BLL.Models.ADR();
        _UseDose = new BLL.Models.ADR();
        _cj.DrugNote = string.Empty;
        Grid_RecNo();
    }

    protected void DoDel(int all)
    {
        if (SelectedGridRows == null) return;

        foreach (DrPrescriptionItem dpl in SelectedGridRows)
            _drPresciptionItemList.RemoveAll(w => w.RecNO == dpl.RecNO);

        SelectedGridRows = new List<object>();
        _cj.DrugNote = string.Empty;
        Grid_RecNo();
    }

    protected void DrugListGetValue()
    {
        if (_drPresciptionItemList.Count == 0)
        {
            _cj.DrugID = null;
            _cj.DrugDose = null;
            _cj.DrugNote = null;
            return;
        }

        _cj.DrugID = null;
        _cj.DrugDose = null;
        var drugnote = string.Empty;

        foreach (var item in _drPresciptionItemList)
        {
            _cj.DrugID = _cj.DrugID + "," + item.ItemID;
            _cj.DrugDose = _cj.DrugDose + "," + item.UseDose;
            drugnote = drugnote + "," + item.DrugNote;
        }

        var lenDugID = _cj.DrugID.Length;
        var lenPeriodID = _cj.DrugDose.Length;
        var lenDrugNote = drugnote.Length;

        if (lenDugID > 0)
            _cj.DrugID = _cj.DrugID.Remove(0, 1);

        if (lenPeriodID > 0)
            _cj.DrugDose = _cj.DrugDose.Remove(0, 1);

        _cj.DrugNote = string.Empty;

        if (lenDrugNote > 0)
            _cj.DrugNote = drugnote.Remove(0, 1);
    }


    protected void DrugListDataLoad()
    {
        if (string.IsNullOrEmpty(_cj.DrugID) && string.IsNullOrEmpty(_cj.DrugDose))
            return;

        var items = _cj.DrugID?.Split(',')?.Select(int.Parse)?.ToList();
        var perioditems = _cj.DrugDose?.Split(',')?.Select(int.Parse)?.ToList();
        var drugnote = _cj.DrugNote.Split(',').ToList();

        _drPresciptionItemList = new List<DrPrescriptionItem>();

        for (var i = 0; i < items.Count; i++)
        {
            DrPrescriptionItem ditem = new();

            ditem.ItemID = items[i];
            ditem.ItemName = AdrDrugItem.Find(x => x.ID == items[i]).Name;

            ditem.UseDose = perioditems[i];
            ditem.UseDoseName = AdrDrugUseDose.Find(x => x.ID == perioditems[i]).Name;

            ditem.DrugNote = drugnote[i];

            _drPresciptionItemList.Add(ditem);
        }

        _cj.DrugNote = string.Empty;
    }

    private void Grid_RecNo()
    {
        for (var i = 0; i < _drPresciptionItemList.Count; i++) _drPresciptionItemList[i].RecNO = i + 1;
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion

    #region Validation

    protected string CaptionDrPrescriptionDate2Css, CaptionDrPrescriptionItemCss;
    private readonly string _ClassCaptionError = "badge bg-danger";
    protected HTML _appHtml = new();

    protected bool CheckValidation()
    {
        var isValid = true;
        CaptionDrPrescriptionDate2Css = "";
        CaptionDrPrescriptionItemCss = "";

        if (_UseDose.ID == 0)
        {
            CaptionDrPrescriptionDate2Css =
                _appHtml.ClassChange(CaptionDrPrescriptionDate2Css, _ClassCaptionError, true);
            isValid = false;
        }

        if (_Item.ID == 0)
        {
            CaptionDrPrescriptionItemCss =
                _appHtml.ClassChange(CaptionDrPrescriptionItemCss, _ClassCaptionError, true);
            isValid = false;
        }

        return isValid;
    }

    #endregion
}