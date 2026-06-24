using BLL;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;

namespace UI.Components.Pages.Dash;

public partial class Clinic : ComponentBase
{
    private readonly ADR _bllADR = new();

    private readonly double? diameter = null;
    private readonly double innerDiameter = 0.5;
    private readonly RelativePosition labelPosition = RelativePosition.Outside;
    private readonly bool showLabels = true;
    protected BLL.Dash.Dash _bllDash = new();

    protected int _year = 1402, _mon = 5;
    private List<BLL.Models.ADR> AdrMonList = new();

    private List<BLL.Models.ADR> AdrYearList = new();
    protected BLL.Models.Dash Dash = new();

    protected IEnumerable<BLL.Models.Dash> DashChart1;
    protected IEnumerable<BLL.Models.Dash> DashChart2;
    protected string PageTitle = "/ میز کار پزشک";

    protected override void OnInitialized()
    {
        AdrYearList = _bllADR.GetAdrListSP("Year");
        AdrMonList = _bllADR.GetAdrListSP("Month");

        LoadData();
    }

    protected void LoadData()
    {
        Dash.CRUD = 1;
        Dash.CenterID = 2;
        Dash.QID = 1000;
        Dash.Year = _year;
        Dash.Mon = _mon;
        Dash = _bllDash.GetMartDash(Dash);

        Dash.CRUD = 1;
        Dash.CenterID = 1;
        Dash.QID = 2004;
        Dash.Year = _year;
        Dash.Mon = _mon;
        DashChart1 = _bllDash.GetMartDashList(Dash);

        Dash.CRUD = 1;
        Dash.CenterID = 1;
        Dash.QID = 2003;
        Dash.Year = _year;
        Dash.Mon = _mon;
        DashChart2 = _bllDash.GetMartDashList(Dash);
    }

    protected void OnYearValueChanged(int newValue)
    {
        _year = newValue;
        LoadData();
    }

    protected void OnMonValueChanged(int newValue)
    {
        _mon = newValue;
        LoadData();
    }
}