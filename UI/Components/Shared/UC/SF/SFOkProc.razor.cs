using System.Text.Encodings.Web;
using System.Text.Json;
using BLL.Models;
using DAL;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;
using ADR = BLL.ADR;
using SFForm = BLL.SFForm;

namespace UI.Components.Shared.UC.SF;

public partial class SFOkProc : ComponentBase
{
    protected ADR _bllADR = new();

    protected SFForm _bllSFForm = new();
    protected BLL.Models.SFForm _form = new();

    protected bool _isSaved = true;

    protected List<DrugItem> _ListDrug = new();
    protected OkProc _okproc = new();
    protected OkProc _okProcdata = new();

    protected List<object> _recList = new();
    private List<BLL.Models.ADR> AdrNumberList = new();
    private List<BLL.Models.ADR> AdrNumberList1 = new();
    protected IEnumerable<BLL.Models.ADR> AdrProcRisk = new List<BLL.Models.ADR>();

    private List<BLL.Models.ADR> AdrProcTypeList = new();

    protected IEnumerable<BLL.Models.ADR> AdrYN = new List<BLL.Models.ADR>();
    private List<BLL.Models.ADR> DrugList = new();
    protected string LoadingPanelText;
    private Toast MyToast = new();
    protected bool PanelVisible, _EnableSave = true;
    private IGrid MyGrid { get; set; }
    protected bool _PopupDialogVisible { get; set; }
    protected bool _PopupReportDialogVisible { get; set; }
    protected string _PopupReportHeaderText { get; set; }
    protected string _RepID { get; set; } = "";
    protected string _var1 { get; set; }
    protected string _Connstr { get; set; }
    [Parameter] public int SFRecID { get; set; } = -1;
    [Parameter] public EventCallback<int> SFRecIDChanged { get; set; }
    [Parameter] public EventCallback OnSFClose { get; set; }
    protected List<BLL.Models.ADR> AdProcRec { get; set; }
    private IReadOnlyList<object> SelectProcRec { get; set; }
    private IReadOnlyList<object> SelectedGridRows { get; set; }
    protected string _PopupBodyMassage { get; set; }
    protected string _PopupHeaderText { get; set; }
    protected string _ButtonText1 { get; set; }
    protected string _ButtonText2 { get; set; } = null;
    protected bool _IsWarningMessage { get; set; }
    protected bool _PopupResult { get; set; }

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

        AdrProcTypeList = _bllADR.GetAdrList("ProcType", "ID > 0");
        AdrNumberList = _bllADR.GetAdrList("Number", "ID BETWEEN 0 AND 6");
        DrugList = _bllADR.GetAdrList("DrPrescriptionItem", "Val1=1");
        AdrNumberList1 = _bllADR.GetAdrList("Number", "ID BETWEEN 1 AND 7");
        AdProcRec = _bllADR.GetAdrList("ProcRecommendation", "ID > 0", "ID");
        AdrProcRisk = _bllADR.GetAdrList("ProcRisk", "ID > 0");
        AdrYN = _bllADR.GetAdrList("YesNo", "ID > 0");

        ProcRecDataLoad();
        DrugListDataLoad();
    }

    protected void Load()
    {
        _form = new BLL.Models.SFForm();
        _form.EncID = _AppDataState.EncCur.EncID;

        //if (_form.ID == 0)
        //{
        _okProcdata.CRUD = 1;
        _okProcdata.FuncType = 1033;
        _okProcdata.EncID = _AppDataState.EncCur.EncID;
        _okProcdata = _bllSFForm.SFProcOkCRUD(_okProcdata);
        //}


        if (_AppDataState.PageState.PageID > 0)
        {
            _form.CRUD = 1;
            _form.FormID = 33;
            _form.PageID = _AppDataState.PageState.PageID;
            _form.ServiceCode = _AppDataState.DrState.SRID;
            _form = _bllSFForm.SFFormCRUD(_form);
            if (!string.IsNullOrEmpty(_form.F1)) _okproc = JsonSerializer.Deserialize<OkProc>(_form.F1);
        }

        if (SFRecID > 0)
        {
            _form.CRUD = 1;
            _form.ID = SFRecID;
            _form.EncID = 0;
            _form = _bllSFForm.SFFormCRUD(_form);
            if (!string.IsNullOrEmpty(_form.F1)) _okproc = JsonSerializer.Deserialize<OkProc>(_form.F1);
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
        if (!_isSaved)
        {
            _PopupBodyMassage = "دارو ذخیره نشده دارید";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;
            return;
        }

        _form.CRUD = 0;

        if (_form.ID > 0)
            _form.CRUD = 2;

        if (SFRecID == -1)
        {
            _okproc.EncID = _form.EncID = _AppDataState.EncCur.EncID;
            _okproc.PageID = _form.PageID = _AppDataState.PageState.PageID;
            _form.ServiceCode = _AppDataState.DrState.SRID;
        }

        _form.CentID = 1;
        _form.FormID = 33;

        DrugListGetValue();
        ProcRecGetValue();

        var jso = new JsonSerializerOptions();
        jso.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;

        _form.F1 = JsonSerializer.Serialize(_okproc, jso);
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
        _PopupReportHeaderText = "Procedure OK Report";
        _RepID = "100028";
        _Connstr = CSet.cnStringHIS;
        _var1 = _form.ID.ToString();
    }

    private void PopupReportClosed()
    {
        _PopupReportDialogVisible = false;
    }

    private void Grid_CustomizeEditModel(GridCustomizeEditModelEventArgs e)
    {
        _isSaved = false;

        //if (e.IsNew)
        //{
        //    var newEmployee = (DrugItem)e.EditModel;
        //}
    }

    private async Task Grid_EditModelSaving(GridEditModelSavingEventArgs e)
    {
        if (e.IsNew)
        {
            var ditem = (DrugItem)e.EditModel;

            if (ditem.DrugID == 0 || ditem.PeriodID == 0)
            {
                _PopupBodyMassage = "دارو و روز را انتخاب نمائید";
                _PopupHeaderText = "پیام";
                _ButtonText1 = "تائید";
                _IsWarningMessage = true;
                _PopupDialogVisible = true;
                return;
            }

            ditem.DrugName = DrugList.Find(x => x.ID == ditem.DrugID).Name;
            ditem.PeriodName = AdrNumberList1.Find(x => x.ID == ditem.PeriodID).Name;

            _ListDrug.Add(ditem);
            Grid_RecNo();
        }
        else
        {
            var ditem = (DrugItem)e.EditModel;

            if (ditem.DrugID == 0 || ditem.PeriodID == 0)
            {
                _PopupBodyMassage = "دارو و روز را انتخاب نمائید";
                _PopupHeaderText = "پیام";
                _ButtonText1 = "تائید";
                _IsWarningMessage = true;
                _PopupDialogVisible = true;
                return;
            }

            var obj = _ListDrug.Find(x => x.RecNO == ditem.RecNO);
            if (obj != null)
            {
                obj.DrugID = ditem.DrugID;
                obj.DrugName = DrugList.Find(x => x.ID == ditem.DrugID).Name;
                obj.PeriodID = ditem.PeriodID;
                obj.PeriodName = AdrNumberList1.Find(x => x.ID == ditem.PeriodID).Name;
            }
        }

        _isSaved = true;
    }

    private async Task Grid_DataItemDeleting(object DataItem)
    {
        var ditem = (DrugItem)DataItem;
        _ListDrug.Remove(ditem);

        Grid_RecNo();
    }

    private void Grid_RecNo()
    {
        for (var i = 0; i < _ListDrug.Count; i++) _ListDrug[i].RecNO = i + 1;
    }

    protected void DrugListGetValue()
    {
        if (_ListDrug.Count == 0)
            return;

        _okproc.DrugID = null;
        _okproc.DrugPeriod = null;

        foreach (var item in _ListDrug)
        {
            _okproc.DrugID = _okproc.DrugID + "," + item.DrugID;
            _okproc.DrugPeriod = _okproc.DrugPeriod + "," + item.PeriodID;
        }

        var lenDugID = _okproc.DrugID.Length;
        var lenPeriodID = _okproc.DrugPeriod.Length;

        if (lenDugID > 0)
            _okproc.DrugID = _okproc.DrugID.Remove(0, 1);

        if (lenPeriodID > 0)
            _okproc.DrugPeriod = _okproc.DrugPeriod.Remove(0, 1);
    }

    protected void DrugListDataLoad()
    {
        if (string.IsNullOrEmpty(_okproc.DrugID) && string.IsNullOrEmpty(_okproc.DrugPeriod))
            return;

        var items = _okproc.DrugID?.Split(',')?.Select(int.Parse)?.ToList();
        var perioditems = _okproc.DrugPeriod?.Split(',')?.Select(int.Parse)?.ToList();

        _ListDrug = new List<DrugItem>();

        for (var i = 0; i < items.Count; i++)
        {
            DrugItem ditem = new();
            ditem.DrugID = items[i];
            ditem.DrugName = DrugList.Find(x => x.ID == items[i]).Name;

            ditem.PeriodID = perioditems[i];
            ditem.PeriodName = AdrNumberList1.Find(x => x.ID == perioditems[i]).Name;

            _ListDrug.Add(ditem);
        }

        Grid_RecNo();
    }

    private void PopupClosed()
    {
        _PopupDialogVisible = false;

        if (!_PopupResult) return;
    }

    protected void ProcRecGetValue()
    {
        if (SelectProcRec != null)
        {
            _okproc.Recommend = string.Empty;
            _recList = SelectProcRec.ToList();

            foreach (var item in _recList)
            {
                var n = (BLL.Models.ADR)item;

                _okproc.Recommend = _okproc.Recommend + n.ID + ",";
            }
        }

        if (_okproc.Recommend.Length > 0)
            _okproc.Recommend = _okproc.Recommend.Remove(_okproc.Recommend.Length - 1, 1);

        if (_okproc.Recommend == "") _okproc.Recommend = null;
    }

    protected void ProcRecDataLoad()
    {
        var selItems = _okproc.Recommend;

        SelectProcRec = new List<object>();

        if (!string.IsNullOrEmpty(selItems))
        {
            var items = selItems?.Split(',')?.Select(int.Parse)?.ToList();

            var myList = SelectProcRec.ToList();

            foreach (var item in items) myList.Add(AdProcRec.Find(r => r.ID == item));
            SelectProcRec = myList;
        }
    }

    public class DrugItem
    {
        public long RecNO { get; set; } // int, not null
        public int DrugID { get; set; }
        public string DrugName { get; set; }
        public int PeriodID { get; set; }
        public string PeriodName { get; set; }
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}