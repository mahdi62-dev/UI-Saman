using System.Text.Encodings.Web;
using System.Text.Json;
using BLL.Models;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;
using ADR = BLL.ADR;

namespace UI.Components.Shared.UC.Dr;

public partial class DrVisit : ComponentBase
{
    protected ADR _bllADR = new();
    protected BLL.DrVisit _bllDrVisit = new();
    protected BLL.Models.DrVisit _drVisit = new();

    protected List<object> _selList = new();

    protected string _selStringName = "";
    protected List<BLL.Models.ADR> AdrDiagnosisItem = new();

    protected List<BLL.Models.ADR> AdrFollowupPeriod = new();
    protected string LoadingPanelText;

    //private  DxDataGrid<BLL.Models.ADR> MyGrid;

    private DxGrid MyGrid;

    private Toast MyToast = new();
    protected bool PanelVisible, _EnableSave = true;
    protected List<BLL.Models.ADR> SelectedVisit = new();

    protected IEnumerable<BLL.Models.ADR> SelectedVisitItem = new List<BLL.Models.ADR>();
    [Parameter] public VisitItem _VisitItem { get; set; } = new();
    [Parameter] public EventCallback<string> OnLoad { get; set; }
    [Parameter] public EventCallback OnClose { get; set; }
    private IReadOnlyList<object> _selectedDataItems = new List<object>();
    private IReadOnlyList<object> SelectedDataItems
    {
        get => _selectedDataItems;
        set
        {
            _selectedDataItems = value ?? new List<object>();
            UpdateSelectedVisitText();
        }
    }
    protected List<BLL.Models.ADR> AdrVisitItem { get; set; }
    protected bool ShowAdrPopup { get; set; }

    public Task OnSaveLoad()
    {
        return OnLoad.InvokeAsync();
    }

    protected override void OnInitialized()
    {
        AdrFollowupPeriod = _bllADR.GetAdrList("FollowupPeriod", null);
        AdrVisitItem = _bllADR.GetAdrList("DrVisitItem", "isDisable = 0", "SortID");
        AdrDiagnosisItem = _bllADR.GetAdrList("ICD", "isDisable = 0", "SortID");

        Load();
    }

    protected void Load()
    {
        _drVisit = new BLL.Models.DrVisit();

        _drVisit.CRUD = 1;
        _drVisit.EncID = _AppDataState.EncCur.EncID;

        _drVisit = _bllDrVisit.DrVisitCRUD(_drVisit);

        if (!string.IsNullOrEmpty(_drVisit.F1))
            _VisitItem = JsonSerializer.Deserialize<VisitItem>(_drVisit.F1) ?? new VisitItem();

    }

    protected void DataLoad()
    {
        var selItems = _drVisit.VisitItem;

        SelectedDataItems = new List<object>();

        if (!string.IsNullOrWhiteSpace(selItems))
        {
            var items = selItems
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(int.Parse)
                .ToList();

            var myList = SelectedDataItems.ToList();

            foreach (var item in items)
            {
                var adr = AdrVisitItem.Find(r => r.ID == item);
                if (adr != null) myList.Add(adr);
            }

            SelectedDataItems = myList;
        }

        UpdateSelectedVisitText();
        StateHasChanged();
    }

    private void UpdateSelectedVisitText()
    {
        if (SelectedDataItems == null || SelectedDataItems.Count == 0)
        {
            _selStringName = string.Empty;
            return;
        }

        _selStringName = string.Join("، ", SelectedDataItems
            .OfType<BLL.Models.ADR>()
            .Select(x => x.Name)
            .Where(x => !string.IsNullOrWhiteSpace(x)));
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender) DataLoad();
    }

    protected void GetValue()
    {
        if (SelectedDataItems != null)
        {
            _drVisit.VisitItem = string.Empty;
            _selList = SelectedDataItems.ToList();

            foreach (var item in _selList)
            {
                if (item is not BLL.Models.ADR n) continue;

                _drVisit.VisitItem = _drVisit.VisitItem + n.ID + ",";
            }
        }

        UpdateSelectedVisitText();
        if (_drVisit.VisitItem == "") _drVisit.VisitItem = null;
    }

    private void SetDiscountSuggestion(string code, bool isChecked)
    {
        if (isChecked)
            _VisitItem.DiscountSuggestionCode = code;
        else if (_VisitItem.DiscountSuggestionCode == code)
            _VisitItem.DiscountSuggestionCode = null;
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

        var jso = new JsonSerializerOptions();
        jso.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
        _drVisit.F1 = JsonSerializer.Serialize(_VisitItem, jso);

        _drVisit.CRUD = 0;

        if (_drVisit.DrVisitID > 0)
            _drVisit.CRUD = 2;

        _drVisit.EncID = _AppDataState.EncCur.EncID;
        _drVisit.DepID = _AppDataState.EncCur.DepID;
        _drVisit.UserPersID = _AppDataState.Oper.OperPersID;
        _bllDrVisit.DrVisitCRUD(_drVisit);

        MyToast.ToastShow("ذخیره گردید", null);

        Load();
    }

    private async Task DoCancel()
    {
        await OnClose.InvokeAsync();
    }

    private void PopupAdrClosed()
    {
        ShowAdrPopup = false;
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}