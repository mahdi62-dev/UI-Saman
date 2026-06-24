using BLL;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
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

    //DxDataGrid<BLL.Models.EncInfo> MyGrid;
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
        Load();

        _AppDataState.DS.DepCur.DepID = _AppDataState.DS.DepID;
        _AppDataState.DS.DepCur = _bllDep.DepCRUD(_AppDataState.DS.DepCur);
    }

    public void Load()
    {
        _encInfo.CRUD = 1;
        _encInfo.DepID = _AppDataState.DS.DepID;
        _EncInfoList = _bllEncInfo.EncInfoCRUD(_encInfo);
        _EncInfoList = _EncInfoList
            .Where(enc => enc.InfoStatus == 101 || enc.InfoStatus == 102 || enc.InfoStatus == 103).ToList();
        //_EncInfoList = _EncInfoList.OrderBy(x=>x.StartDate.Substring(11)).ToList();


        _encInfoItem = _EncInfoList.Where(enc => enc.InfoStatus == 102).FirstOrDefault();

        _encCountQ = _EncInfoList.Where(enc => enc.InfoStatus == 101).Count();
        _encCountInVisit = _EncInfoList.Where(enc => enc.InfoStatus == 102).Count();
        _encCountFinishVisit = _EncInfoList.Where(enc => enc.InfoStatus == 103).Count();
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