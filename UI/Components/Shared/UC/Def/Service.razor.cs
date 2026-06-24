using System.Text.RegularExpressions;
using APP;
using BLL;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Shared.UC.Def;

public partial class Service : ComponentBase
{
    private const string ExportFileName = "ExportResult";

    protected MaskValid _appMaskValid = new();
    protected BLL.ADR _bllADR = new();

    protected Dep _bllDep = new();
    protected BLL.Service.Service _bllService = new();

    protected bool _IsEnabled;
    protected BLL.Models.Service _Ser = new();
    protected List<BLL.Models.Service> _ServiceList = new();

    private List<BLL.Models.ADR> AdrServicePriceTypeList = new();
    private List<BLL.Models.ADR> AdrServiceStatusList = new();
    private List<BLL.Models.ADR> AdrServiceUnit2List = new();
    private List<BLL.Models.ADR> AdrServiceUnitList = new();

    protected string errorLClassLabel = "badge bg-danger";
    protected string PageTitle = "/ تعریف خدمات";
    private IGrid MyGrid { get; set; }

    protected override void OnInitialized()
    {
        ServiceListLoad();
        AdrServicePriceTypeList = _bllADR.GetAdrListSP("ServicePriceType");
        AdrServiceUnitList = _bllADR.GetAdrListSP("Unit");
        AdrServiceUnit2List = _bllADR.GetAdrListSP("Unit");
        AdrServiceStatusList = _bllADR.GetAdrListSP("ServiceStatus");
    }

    public void ServiceListLoad()
    {
        BLL.Models.Service s = new();
        s.DepID = _AppDataState.DS.DepID;
        s.FuncType = 5;
        _ServiceList = _bllService.ServiceCRUD(s);
    }

    private void OnRowClick(GridRowClickEventArgs e)
    {
        _Ser = new BLL.Models.Service();
        _Ser = _ServiceList.Find(r => r.ServiceID == (int)e.Grid.GetRowValue(e.VisibleIndex, "ServiceID"));
        _IsEnabled = true;
    }

    protected void DoNew()
    {
        _Ser = new BLL.Models.Service();


        _IsEnabled = true;
    }

    protected void DoSave()
    {
        //if (!CheckValidation())
        //{
        //    return;
        //}

        if (_Ser.ServiceID > 0)
            _Ser.CRUD = 2;
        else
            _Ser.CRUD = 0;

        _Ser.UserPersID = _AppDataState.Oper.OperPersID;
        _bllService.ServiceCRUD(_Ser);

        OnInitialized();
    }

    private void ColumnChooserButton_Click()
    {
        MyGrid.ShowColumnChooser();
    }

    private async Task ExportXlsxItem_Click()
    {
        await MyGrid.ExportToXlsxAsync(ExportFileName);
    }

    #region FormMask

    protected string KeyBoardEventHandler(KeyboardEventArgs e, Regex regEx)
    {
        string retVal = null;

        if (!regEx.IsMatch(e.Key)) e.Key = string.Empty;

        retVal += e.Key;
        return retVal;
    }

    #endregion

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion

    #region Validation

    protected string
        RequiredErrorNationalCode,
        RequiredErrorFirstName;

    protected bool CheckValidation()
    {
        var isValid = true;

        RequiredErrorNationalCode = "";
        RequiredErrorFirstName = "";


        //if (uiFirstNameRequired && (string.IsNullOrEmpty(_Pers.FirstName)))
        //{
        //    RequiredErrorFirstName = errorLClassLabel;
        //    isValid = false;
        //}

        //if (uiLastNameRequired && (string.IsNullOrEmpty(_Pers.LastName)))
        //{
        //    RequiredErrorLastName = errorLClassLabel;
        //    isValid = false;
        //}

        //if (uiFatherNameRequired && (string.IsNullOrEmpty(_Pers.FatherName)))
        //{
        //    RequiredErrorFatherName = errorLClassLabel;
        //    isValid = false;
        //}

        //if (string.IsNullOrEmpty(_Pers.NationalCode) || _appMaskValid.NationalCodeCValidate(_Pers.NationalCode) == false)
        //{
        //    RequiredErrorNationalCode = errorLClassLabel;
        //    isValid = false;
        //}

        return isValid;
    }

    #endregion
}