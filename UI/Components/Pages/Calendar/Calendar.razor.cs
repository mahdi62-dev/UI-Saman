using API.APP;
using BLL;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;
using UI.Components.Shared.UC.Enc;

namespace UI.Components.Pages.Calendar;

public partial class Calendar : ComponentBase
{
    private readonly SDate _sDate = new();
    protected Diary _bllDiary = new();
    protected BLL.Models.Diary _diary = new();

    protected List<BLL.Models.Diary> _DiaryList = new();
    protected int _EncID;

    protected EncSidebar _encSidebar;
    protected string _FullName;
    protected bool _IsShowPopupEnc;
    protected string _Title;
    private DateTimeOffset? MyVal = new DateTimeOffset(DateTime.Today);

    protected string PageTitle = "/ میز کار پزشک";
    protected string sdatetime, sdatetimeStr;
    private IGrid Grid { get; set; }
    protected string _PopupBodyMassage { get; set; }
    protected string _PopupHeaderText { get; set; }
    protected string _ButtonText1 { get; set; }
    protected bool _PopupDialogVisible { get; set; }
    protected bool _IsWarningMessage { get; set; }
    protected string _Date { get; set; }

    [Parameter] public EventCallback<string> SDateTimeChanged { get; set; }

    private void OnEncChanged()
    {
        Load();
    }

    protected override void OnInitialized()
    {
        sdatetime = _sDate.MOffsetDate2S(DateTimeOffset.Now);
        sdatetimeStr = _sDate.ShamsiDateFullTextFromSDate(sdatetime);

        Load();
    }

    private void Load()
    {
        _diary = new BLL.Models.Diary();

        _diary.CRUD = 1;
        _diary.DFuncType = 100;
        _diary.Date = sdatetime;
        _DiaryList = _bllDiary.DiaryCRUD(_diary);
    }

    public async Task SetSDateTime(DateTimeOffset? MDateTimeOffset)
    {
        sdatetime = _sDate.MOffsetDate2S(MDateTimeOffset); // + " " + "00:00";

        sdatetimeStr = _sDate.ShamsiDateFullTextFromSDate(sdatetime);

        await SDateTimeChanged.InvokeAsync(sdatetime);

        Load();
    }

    public void DateNavigate(int day)
    {
        if (day == 0)
        {
            sdatetime = _sDate.MOffsetDate2S(DateTimeOffset.Now);
            sdatetimeStr = _sDate.ShamsiDateFullTextFromSDate(sdatetime);
            MyVal = _sDate.S2MOffsetDate(sdatetime);
        }

        if (day == -1)
        {
            sdatetime = _sDate.AddDateDay(sdatetime, -1); // + " " + "00:00";
            sdatetimeStr = _sDate.ShamsiDateFullTextFromSDate(sdatetime);
            MyVal = _sDate.S2MOffsetDate(sdatetime);
        }

        if (day == 1)
        {
            sdatetime = _sDate.AddDateDay(sdatetime, 1); // + " " + "00:00";
            sdatetimeStr = _sDate.ShamsiDateFullTextFromSDate(sdatetime);
            MyVal = _sDate.S2MOffsetDate(sdatetime);
        }

        Load();
    }

    private async Task ChooseEnc(int encid, string explain, Guid id)
    {
        _encSidebar.EncSearch(encid);
        _IsShowPopupEnc = true;
        _EncID = encid;
        _FullName = explain;
        _Title = sdatetimeStr + "  -  " + _FullName;

        Select(id, 2);
    }

    private void Select(Guid id, int infostatus)
    {
        _diary.CRUD = 2;
        _diary.DFuncType = 100;
        _diary.FuncType = 2;
        _diary.ID = id;
        _diary.ActionType = infostatus;
        _diary.Date = sdatetime;
        _DiaryList = _bllDiary.DiaryCRUD(_diary);

        Load();
    }

    private void Grid_CustomizeElement(GridCustomizeElementEventArgs e)
    {
        if (e.ElementType == GridElementType.DataRow && (int)e.Grid.GetRowValue(e.VisibleIndex, "ActionType") == 2)
            e.CssClass = "highlighted-item-Calendar-Complete";
        //e.Style = "font-weight: 800";
        if (e.ElementType == GridElementType.DataRow && (int)e.Grid.GetRowValue(e.VisibleIndex, "ActionType") == 0)
            e.CssClass = "highlighted-item-Calendar-None";
        //e.Style = "font-weight: 800";
    }

    private void PopupClosed()
    {
        _PopupDialogVisible = false;
        _IsShowPopupEnc = false;
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}