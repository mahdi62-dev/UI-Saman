using API.APP;
using BLL;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using UI.APK;
using UI.Components.Shared.UC.Enc;

namespace UI.Components.Shared.UC.SidebarSetting;

public partial class DrDeskSidebarSetting : ComponentBase
{
    protected ADR _bllADR = new();
    protected Dep _bllDep = new();
    protected EncInfo _bllEncInfo = new();
    protected int _encCountQ, _encCountInVisit, _encCountFinishVisit;
    protected BLL.Models.EncInfo _encInfo = new();
    protected BLL.Models.EncInfo _encInfoItem = new();

    protected List<BLL.Models.EncInfo> _EncInfoList = new();

    protected string _PatientFullName;
    protected string _FilterDate;
    protected int _selectedEncInfoID;
    protected int _selectedEncID;
    protected SDate _sDate = new();

    private IGrid Grid { get; set; }
    protected List<BLL.Models.ADR> AdrSFHeartChiefComplaint { get; set; }
    protected string _PopupBodyMassage { get; set; }
    protected string _PopupHeaderText { get; set; }
    protected string _ButtonText1 { get; set; }
    protected string _ButtonText2 { get; set; } = null;
    protected bool _PopupDialogVisible { get; set; }
    protected bool _IsWarningMessage { get; set; }
    protected bool _IsShowList { get; set; }

    [CascadingParameter] public EncSidebar MainPage { get; set; }

    protected override void OnInitialized()
    {
        _FilterDate = _sDate.ShamsiDate();
        Load();

        _AppDataState.DS.DepCur.DepID = _AppDataState.DS.DepID;
        _AppDataState.DS.DepCur = _bllDep.DepCRUD(_AppDataState.DS.DepCur);
    }

    public void Load()
    {
        _EncInfoList = _bllEncInfo.LoadDrDeskList(_AppDataState.DS.DepID, _FilterDate)
            .Where(enc => enc.InfoStatus == 101 || enc.InfoStatus == 102 || enc.InfoStatus == 103)
            .ToList();

        _encInfoItem = _EncInfoList.FirstOrDefault(enc => enc.InfoStatus == 102);

        _encCountQ = _EncInfoList.Count(enc => enc.InfoStatus == 101);
        _encCountInVisit = _EncInfoList.Count(enc => enc.InfoStatus == 102);
        _encCountFinishVisit = _EncInfoList.Count(enc => enc.InfoStatus == 103);

        if (_selectedEncInfoID > 0 && _EncInfoList.All(x => x.EncInfoID != _selectedEncInfoID))
        {
            _selectedEncInfoID = 0;
            _selectedEncID = 0;
        }
    }

    private void OnPatientRowClick(GridRowClickEventArgs e)
    {
        _selectedEncInfoID = Convert.ToInt32(e.Grid.GetRowValue(e.VisibleIndex, "EncInfoID"));
        _selectedEncID = Convert.ToInt32(e.Grid.GetRowValue(e.VisibleIndex, "EncID"));
    }

    private void SaveNote(int encInfoID, string note)
    {
        if (encInfoID <= 0) return;
        _bllEncInfo.UpdateNote(encInfoID, note, _AppDataState.Oper.OperPersID);

        var row = _EncInfoList.FirstOrDefault(x => x.EncInfoID == encInfoID);
        if (row != null) row.Note = note;
    }

    private void MoveSelectedUp() => MoveRow(_selectedEncInfoID, -1);

    private void MoveSelectedDown() => MoveRow(_selectedEncInfoID, 1);

    private void MoveRow(int encInfoID, int direction)
    {
        if (encInfoID <= 0) return;
        var index = _EncInfoList.FindIndex(x => x.EncInfoID == encInfoID);
        if (index < 0) return;
        var otherIndex = direction < 0 ? index - 1 : index + 1;
        if (otherIndex < 0 || otherIndex >= _EncInfoList.Count) return;

        _bllEncInfo.SwapSort(_EncInfoList[index].EncInfoID, _EncInfoList[otherIndex].EncInfoID);
        Load();
        _selectedEncInfoID = encInfoID;
        StateHasChanged();
    }


    private void FilterDateChanged(string value)
    {
        _FilterDate = value;
        Load();
    }

    private void PreviousDate()
    {
        _FilterDate = _sDate.AddDateDay(_FilterDate, -1);
        Load();
    }

    private void NextDate()
    {
        _FilterDate = _sDate.AddDateDay(_FilterDate, 1);
        Load();
    }

    private void Today()
    {
        _FilterDate = _sDate.ShamsiDate();
        Load();
    }

    private void SelectEnc(int encid, int infostatus)
    {
        if (_encInfoItem != null)
            if (_encInfoItem.InfoStatus == 102 && _encInfoItem.EncID != encid)
            {
                _PopupBodyMassage = "بیمار" + " " + _encInfoItem.FullName + " " + "در حال ویزیت می باشد";
                _PopupHeaderText = "پیام";
                _ButtonText1 = "تائید";
                _IsWarningMessage = true;
                _PopupDialogVisible = true;
                return;
            }

        _encInfo.CRUD = 2;
        _encInfo.EncID = encid;
        _encInfo.DepID = _AppDataState.DS.DepID;
        _encInfo.InfoStatus = infostatus;
        _encInfo.UserPersID = _AppDataState.Oper.OperPersID;
        _EncInfoList = _bllEncInfo.EncInfoCRUD(_encInfo);
        Load();
    }

    private async Task ChooseEnc(int encid)
    {
        if (MainPage is not null) MainPage.EncSearch(encid);
        _IsShowList = false;
    }

    private void PopupClosed()
    {
        _PopupDialogVisible = false;
    }

    public void LoadList()
    {
        _IsShowList = true;
        Load();
    }

    private void PopupShowPListClosed()
    {
        _IsShowList = false;
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion

    #region HTML

    private string SettingPanelCss = "settings-panel";

    private void ChangeSettingPanelCss(string funcType)
    {
        SettingPanelCss = funcType == "open" ? "settings-panel open" : "settings-panel";
    }

    #endregion
}
