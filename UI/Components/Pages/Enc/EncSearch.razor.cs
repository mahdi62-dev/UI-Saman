using System.Data;
using API.APP.HTML;
using BLL;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;
using UI.Components.Shared.UC.Enc;

namespace UI.Components.Pages.Enc;

public partial class EncSearch : ComponentBase
{
    protected HTML _appHtml = new();
    protected Dep _bllDep = new();

    protected BLL.Dr _bllDr = new();
    protected BLL.Enc _bllEnc = new();
    protected Insurance _bllInsurance = new();
    protected BLL.Models.Dep _dep = new();
    protected BLL.Models.Dr _dr = new();

    protected List<BLL.Models.Dr> _DrList = new();
    protected DataTable _dtDrReportListSearch;
    protected BLL.Models.Enc _enc = new();
    protected List<BLL.Models.Enc> _EncList = new();
    protected EncSidebar _encSidebar;

    protected BLL.Models.Page _page = new();
    protected List<BLL.Models.Dep> EncDepList = new();
    protected List<BLL.Models.Dr> EncDrList = new();
    protected List<BLL.Models.Insurance> InsuranceList = new();
    protected string PageTitle = "/ جستجو بیمار";
    private IReadOnlyList<object> SelectedGridRows { get; set; }
    private IGrid MyGrid { get; set; }
    protected bool _ISEndDate { get; set; } = false;


    protected override void OnInitialized()
    {
        FormSetting();
        Load();
    }

    protected void Load()
    {
        EncDepList = _bllDep.GetDepList("ModID = " + _AppDataState.DS.ModID);
        EncDrList = _bllDr.GetDrList(null);
        InsuranceList = _bllInsurance.GetInsuranceList(null);
    }

    protected void DoEncSearch()
    {
        _EncList = new List<BLL.Models.Enc>();

        //_enc.StartDateRange = _enc.StartDate +" "+ _enc.StartDate1;
        //_enc.EndDateRange = _enc.EndDate + " " + _enc.EndDate1;

        _EncList = _bllEnc.EncList(_enc);
    }

    protected void Grid_CustomizeGroupValueDisplayText(GridCustomizeGroupValueDisplayTextEventArgs e)
    {
        if (e.FieldName == "PatientID")
        {
            var i = e.VisibleIndex;
            e.DisplayText =
                MyGrid.GetRowValue(i, "PatientID") + " / " +
                MyGrid.GetRowValue(i, "FirstName") + " " +
                MyGrid.GetRowValue(i, "LastName") + " / " +
                MyGrid.GetRowValue(i, "GenderName") + " " +
                MyGrid.GetRowValue(i, "Age") + " سال / " + " کد ملی " +
                MyGrid.GetRowValue(i, "NationalCode");
        }
    }

    private void OnRowClick(GridRowClickEventArgs e)
    {
        _encSidebar.EncSearch(Convert.ToInt32(e.Grid.GetRowValue(e.VisibleIndex, "EncID")));
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion

    #region FormSetting

    private readonly int _FormID = 2;
    private readonly FormSetting _bllFormSetting = new();
    private DataTable _dtFormSetting = new();

    protected string uiPageTopCaption;

    protected bool uiPageDateRequired;

    protected string uiPageDateCss;


    private void FormSetting()
    {
        _dtFormSetting = _bllFormSetting.FormSettingLoad(_FormID);
        FormSettingUI();
    }

    private readonly string _ClassCaptionError = "badge badge-opacity-danger";

    private void FormSettingUI()
    {
        string UiName, UiCaption, UiTypePrefix, UiVisiblestr = "";
        int UiType = 0, FormSubID = 0, UiRecNo = 0;
        bool UiRequired, UiVisible, UiEnable;

        var drFormSetting = _dtFormSetting.Select("IsUI=1");

        foreach (var row in drFormSetting)
        {
            FormSubID = Convert.ToInt32(row["FormSubID"]);
            UiName = row["UiName"].ToString();
            UiType = Convert.ToInt32(row["Uitype"]);
            UiTypePrefix = row["UiTypePrefix"].ToString();

            UiCaption = row["UiCaption"].ToString();
            UiRecNo = Convert.ToInt32(row["RecNo"]);
            UiRequired = Convert.ToBoolean(row["IsRequired"]);
            UiVisible = Convert.ToBoolean(row["Visible"]);

            if (UiName == "ServiceRegIsOIC")
            {
                uiPageTopCaption = UiCaption;
                uiPageDateRequired = UiRequired;
                uiPageDateCss = _appHtml.ClassVisible(uiPageDateCss, UiVisible);
            }
        }
    }

    #endregion

    #region Validation

    protected string CaptionPageDateCss;

    protected bool CheckValidation()
    {
        var isValid = true;

        CaptionPageDateCss = "";

        if (_dr.DrID == 0)
        {
            CaptionPageDateCss = _appHtml.ClassChange(CaptionPageDateCss, _ClassCaptionError, true);
            isValid = false;
        }


        return isValid;
    }

    #endregion
}