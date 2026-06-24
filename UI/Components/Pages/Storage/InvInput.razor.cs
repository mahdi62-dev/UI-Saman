using System.Data;
using APP;
using BLL.Models;
using BLL.ServiceInv;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using UI.APK;
using ADR = BLL.ADR;
using InvStorage = BLL.InvStorage;
using Personnel = BLL.Personnel;
using Service = BLL.Service.Service;

namespace UI.Components.Pages.Storage;

public partial class InvInput : ComponentBase
{
    private const string ExportFileName = "ExportResult";
    private readonly ConvertDtToList _appConvertDtToList = new();
    private readonly ConvertListToDt _appConvertListToDt = new();
    private readonly ADR _bllADR = new();
    private readonly ServiceInv _bllInvService = new();
    private readonly Personnel _bllPers = new();
    private readonly Service _bllService = new();

    private readonly InvStorage _bllStorage = new();
    private List<BLL.Models.ADR> _AdrInvCategoryTypeList = new();
    private List<BLL.Models.ADR> _AdrSellerIDList = new();
    private List<BLL.Models.ADR> _AdrUnitList = new();
    protected string _cssInvInfo = "text-success";

    protected DataTable _dtInvPageItemList = new();
    protected bool _EnabledFactorUnit2;
    private InvPage _InvPage = new();
    protected int _invPageCodeLast;
    private InvPage _InvPageInfo = new();
    private InvPageItem _InvPageItem = new();
    private List<InvPageItem> _InvPageItemList = new();
    private List<InvPage> _InvPageList = new();
    private List<BLL.Models.Service> _InvServiceList = new();
    private List<BLL.Models.Personnel> _PersList = new();
    private BLL.Models.Service _selectService = new();

    private BLL.Models.Service _selInvService = new();
    protected int _ServiceUnit2;

    private long _TotalBuyAmount,
        _TotalSellAmount,
        _DiscountAmountItem,
        _DiscountAmount,
        _DiscountAmount2,
        _TotalDiscountAmount,
        _TaxAmountItem,
        _TaxAmount,
        _TaxAmount2,
        _TotalTaxAmount,
        _OtherAmount,
        _TotalBonusAmount,
        _TotalResultAmount;

    protected bool Enabled = true;
    protected string errorLClassLabel = "badge bg-danger";
    protected string InvInfo = "";

    protected string PageTitle = "/ ثبت سند ورودی";

    private List<BLL.Models.InvStorage> StorageList = new();

    private IReadOnlyList<object> SelectedGridRows { get; set; }
    private IGrid MyGrid { get; set; }
    protected string _PopupBodyMassage { get; set; }
    protected string _PopupHeaderText { get; set; }
    protected string _ButtonText1 { get; set; }
    protected string _ButtonText2 { get; set; }
    protected bool _PopupDialogVisible { get; set; }
    protected bool _IsWarningMessage { get; set; }
    protected bool _PopupResult { get; set; }

    protected override void OnInitialized()
    {
        Load();
        InvServiceListLoad();

        _AdrInvCategoryTypeList = _bllADR.GetAdrList("InvInputType", null);
        _AdrSellerIDList = _bllADR.GetAdrList("Seller", "isDisable = 0");
        _AdrUnitList = _bllADR.GetAdrList("Unit", null);

        _PersList = _bllPers.GetPersList(null, "PersID");
    }

    protected void Load()
    {
        FormNull();
        _InvPage = _bllStorage.PageDataLoad(_AppDataState.InvStorage.StorageID,
            _bllStorage.InvPageCodeLast(_AppDataState.InvStorage.StorageID));
        _invPageCodeLast = _InvPage.InvPageCode;
        ServiceRegLoad();

        CheckIsSign();
    }

    private void CheckIsSign()
    {
        if (_InvPage.IsSign)
            Enabled = false;
        else
            Enabled = true;
    }

    private void ServiceRegLoad()
    {
        _InvPageItemList = _bllStorage.InvServiceRegLoad(_InvPage.InvPageID);
        _dtInvPageItemList = _appConvertListToDt.ToDataTable(_InvPageItemList);
    }

    protected void InvPageCode_keyup(KeyboardEventArgs e)
    {
        if (e.Key == "Enter") ;
        _InvPage = _bllStorage.PageDataLoad(_AppDataState.InvStorage.StorageID, _InvPage.InvPageCode);
        ServiceRegLoad();
    }

    public void InvPageNavigate(int FuncType)
    {
        if (FuncType == 100) Load();

        if (FuncType == 101)
        {
            if (_InvPage.InvPageCode == _invPageCodeLast) return;
            FormNull();
            _InvPage = _bllStorage.PageDataLoad(_AppDataState.InvStorage.StorageID, _InvPage.InvPageCode + 1);
            ServiceRegLoad();
            CheckIsSign();
        }

        if (FuncType == 102)
        {
            if (_InvPage.InvPageCode == 1) return;
            FormNull();
            _InvPage = _bllStorage.PageDataLoad(_AppDataState.InvStorage.StorageID, _InvPage.InvPageCode - 1);
            ServiceRegLoad();
            CheckIsSign();
        }
    }

    private void FormNull()
    {
        List<BLL.Models.InvStorage> StorageList = new();
        List<InvPage> _InvPageList = new();
        List<BLL.Models.Service> _InvServiceList = new();

        InvPage _InvPage = new();
        InvPage _InvPageInfo = new();
        InvPageItem _InvPageItem = new();
        BLL.Models.Service _selInvService = new();
        BLL.Models.Service _selectService = new();
        _dtInvPageItemList.Clear();

        InvInfo = "";
    }

    private void DoPageNew()
    {
        _InvPage = new InvPage();
        FormNull();
        CheckIsSign();
    }

    private void DoReport()
    {
        //StiLicense.Key =
        //    "6vJhGtLLLz2GNviWmUTrhSqnOItdDwjBylQzQcAOiHl2AD0gPVknKsaW0un+3PuM6TTcPMUAWEURKXNso0e5OFPaZYasFtsxNoDemsFOXbvf7SIcnyAkFX/4u37NTfx7g+0IqLXw6QIPolr1PvCSZz8Z5wjBNakeCVozGGOiuCOQDy60XNqfbgrOjxgQ5y/u54K4g7R/xuWmpdx5OMAbUbcy3WbhPCbJJYTI5Hg8C/gsbHSnC2EeOCuyA9ImrNyjsUHkLEh9y4WoRw7lRIc1x+dli8jSJxt9C+NYVUIqK7MEeCmmVyFEGN8mNnqZp4vTe98kxAr4dWSmhcQahHGuFBhKQLlVOdlJ/OT+WPX1zS2UmnkTrxun+FWpCC5bLDlwhlslxtyaN9pV3sRLO6KXM88ZkefRrH21DdR+4j79HA7VLTAsebI79t9nMgmXJ5hB1JKcJMUAgWpxT7C7JUGcWCPIG10NuCd9XQ7H4ykQ4Ve6J2LuNo9SbvP6jPwdfQJB6fJBnKg4mtNuLMlQ4pnXDc+wJmqgw25NfHpFmrZYACZOtLEJoPtMWxxwDzZEYYfT";


        //string tsqlvInvInputPageFullName =
        //    @"select * 
        //    from vInvInputPageFullName
        //    where InvPageID = @InvPageID";

        //tsqlvInvInputPageFullName = tsqlvInvInputPageFullName.Replace("@InvPageID", _InvPageID.ToString());


        //string tsqlvInvInputPageItemFullName =
        //    @"select * 
        //    from vInvInputPageItemFullName
        //    where InvPageID = @InvPageID";

        //tsqlvInvInputPageItemFullName = tsqlvInvInputPageItemFullName.Replace("@InvPageID", _InvPageID.ToString());


        //string tsqlRptProperty =
        //    @"
        //   SELECT
        //   SamanHIS.dbo.SCurDateTime() AS PrintDate
        //   ,@UserPersName AS ReportUserName ";

        //tsqlRptProperty = tsqlRptProperty.Replace("@UserPersName", "'" + GL.UserPersName + "'");

        //Stimulsoft.Report.StiReport report = _bllReport.RepRptFileLoad(100015);

        //StiSqlDatabase sti = new StiSqlDatabase("SamanServer", cSet.cnStringERP);
        //report.Dictionary.Databases[0] = sti;

        //((StiSqlSource)report.Dictionary.DataSources["vInvInputPageFullName"]).SqlCommand =
        //    tsqlvInvInputPageFullName;
        //((StiSqlSource)report.Dictionary.DataSources["vInvInputPageItemFullName"]).SqlCommand =
        //    tsqlvInvInputPageItemFullName;
        //((StiSqlSource)report.Dictionary.DataSources["RptProperty"]).SqlCommand = tsqlRptProperty;

        //report.Show();
    }

    private void DoPageSign()
    {
        _PopupBodyMassage = "رسید ورود به شماره " + _InvPage.InvPageCode + "\n" + "\nامضا و بسته شود؟";
        _PopupHeaderText = "امضا رسید ورود";
        _ButtonText1 = "تائید";
        _ButtonText2 = "انصراف";
        _IsWarningMessage = false;
        _PopupDialogVisible = true;
    }

    private void PopupClosed()
    {
        _PopupDialogVisible = false;

        if (!_PopupResult) return;

        _bllStorage.InvPageSign(_InvPage.InvPageID);

        Load();
    }

    public void InvServiceListLoad()
    {
        BLL.Models.Service s = new();
        s.FuncType = 3;
        _InvServiceList = _bllService.ServiceCRUD(s);
    }

    protected void InvServiceListTextChanged(ChangeEventArgs e)
    {
        BLL.Models.Service s = new();
        s.Name = e.Value.ToString();
        s.FuncType = 4; //Search

        if (s.Name.Length > 0)
            _InvServiceList = _bllService.ServiceCRUD(s);
        else
            InvServiceListLoad();
    }

    protected void SelectInvServiceChanged(BLL.Models.Service s)
    {
        _selectService = s;

        _InvPageInfo = _bllStorage.GetItemData(0, _AppDataState.InvStorage.StoragePeriodID,
            s.ServiceCategory, s.ServiceCode);

        if (_InvPageInfo.StockNum > 0)
        {
            var _StockNumAll = _InvPageInfo.StockNum;
        }

        _InvPageInfo = _bllStorage.GetItemData(_AppDataState.InvStorage.StorageID,
            _AppDataState.InvStorage.StoragePeriodID,
            s.ServiceCategory, s.ServiceCode);

        if (_InvPageInfo.StockNum <= 0)
            _cssInvInfo = "text-danger";
        else
            _cssInvInfo = "text-success";

        _InvPageItem.UnitName = s.ServiceUnitName;
        _InvPageItem.Unit = s.ServiceUnit;

        InvInfo = s.Name + " موجودی : " + _InvPageInfo.StockNum + " " + _InvPageItem.UnitName + " / تعرفه خرید : " +
                  _InvPageInfo.BuyAmountLast + " ریال " + " / تعرفه فروش : " + s.Price + " ریال ";
    }

    private void OnNum2Changed(string newValue)
    {
        CalcTotalNum();
    }

    protected void OnfocusoutBuyFeeAmount2()
    {
        CalcSellAmount();
    }

    private void CalcTotalNum()
    {
        if (string.IsNullOrEmpty(_InvPageItem.Num2.ToString())) return;
        _InvPageItem.Num = _InvPageItem.Num2 * _InvPageItem.UnitKNum;
    }

    protected void SelectUnitChanged(BLL.Models.ADR u)
    {
        _ServiceUnit2 = u.ID;

        if (_InvServiceList.FirstOrDefault().ServiceUnit == _ServiceUnit2)
            _EnabledFactorUnit2 = false;
        else
            _EnabledFactorUnit2 = true;
    }

    private void OnBuyFactorFeePriceChanged(string newValue)
    {
        _InvPageItem.BuyFeeAmount = _InvPageItem.BuyFeeAmount2 / _InvPageItem.UnitKNum;
        if (_InvServiceList.FirstOrDefault().ServiceUnit == _ServiceUnit2)
            _InvPageItem.BuyFeeAmount = _InvPageItem.BuyFeeAmount2;

        CalcSellAmount();
    }

    private void CalcSellAmount()
    {
        if (string.IsNullOrEmpty(_InvPageItem.SellPer.ToString())) return;

        var sellPer = Convert.ToDouble(_InvPageItem.SellPer);

        if (sellPer > 1)
        {
            sellPer = (100 + Convert.ToDouble(_InvPageItem.SellPer)) / 100;

            _InvPageItem.SellFeeAmount = (long)(_InvPageItem.BuyFeeAmount * sellPer);
            _InvPageItem.SellFeeAmount2 = (long)(_InvPageItem.BuyFeeAmount2 * sellPer);


            _InvPageItem.BuyAmount = (long)(_InvPageItem.BuyFeeAmount * _InvPageItem.Num);
            _InvPageItem.BuyAmount2 = (long)(_InvPageItem.BuyFeeAmount2 * _InvPageItem.Num2);

            _InvPageItem.SellAmount = (long)(_InvPageItem.SellFeeAmount * _InvPageItem.Num);
            _InvPageItem.SellAmount2 = (long)(_InvPageItem.SellFeeAmount2 * _InvPageItem.Num2);
        }
        else
        {
            var sellFeeAmount = Convert.ToDouble(_InvPageItem.SellFeeAmount);

            _InvPageItem.SellFeeAmount = (long)sellFeeAmount;

            var unitknum = Convert.ToDouble(_InvPageItem.UnitKNum);

            _InvPageItem.SellFeeAmount2 = (long)(sellFeeAmount / unitknum);

            _InvPageItem.BuyAmount = (long)(_InvPageItem.BuyFeeAmount * _InvPageItem.Num);
            _InvPageItem.BuyAmount2 = (long)(_InvPageItem.BuyFeeAmount2 * _InvPageItem.Num2);

            _InvPageItem.SellAmount = (long)(_InvPageItem.SellFeeAmount * _InvPageItem.Num);
            _InvPageItem.SellAmount2 = (long)(_InvPageItem.SellFeeAmount2 * _InvPageItem.Num2);
        }
    }

    private void OnSellPerChanged(string newValue)
    {
        CalcSellAmount();
    }

    private void OnSellFeeAmountChanged(string newValue)
    {
        if (_InvPageItem.SellFeeAmount.ToString() != string.Empty)
        {
            //_InvPageItem.SellFeeAmount = string.Format("{0:N0}", double.Parse(_InvPageItem.SellFeeAmount.ToString().Replace(",", "")));
            //_InvPageItem.SellFeeAmount.Select(_InvPageItem.SellFeeAmount.Text.Length, 0);
        }
    }

    protected void OnfocusoutSellFeeAmount()
    {
        if (Convert.ToDouble(_InvPageItem.SellPer) < 1)
        {
            var sellPer = Convert.ToDouble(_InvPageItem.SellFeeAmount) / Convert.ToDouble(_InvPageItem.BuyFeeAmount2);
            CalcSellAmount();
        }
    }

    protected void OnfocusoutSellAmount2()
    {
        _InvPageItem.SellFeeAmount = (long)(_InvPageItem.SellFeeAmount2 / _InvPageItem.UnitKNum);

        _InvPageItem.SellAmount = (long)(_InvPageItem.SellFeeAmount * _InvPageItem.Num);
        _InvPageItem.SellAmount2 = (long)(_InvPageItem.SellFeeAmount2 * _InvPageItem.Num2);

        double sellPer = 0;
        sellPer = _InvPageItem.SellFeeAmount2 / Convert.ToDouble(_InvPageItem.BuyFeeAmount2);
        _InvPageItem.SellPer = sellPer;
    }

    protected void DoAdd()
    {
        if (!CheckValidationServiceAdd()) return;

        _EnabledFactorUnit2 = false;

        if (_selectService != null && _InvPageItem != null)
        {
            var rowService = _dtInvPageItemList.NewRow();

            if (_dtInvPageItemList.Rows.Count == 0)
                rowService["RecNO"] = 1;
            else
                rowService["RecNO"] = _dtInvPageItemList.Rows.Count + 1;

            rowService["CRUD"] = 0;
            rowService["InvDID"] = 0;

            rowService["ServiceID"] = _selectService.ServiceID;
            rowService["ServiceCode"] = _selectService.ServiceCode;
            rowService["ServiceName"] = _selectService.Name;

            rowService["Num2"] = _InvPageItem.Num2;
            rowService["Unit2"] = _selectService.ServiceUnit2;
            rowService["Unit2Name"] = _InvPageItem.Unit2Name;
            rowService["UnitKNum"] = _InvPageItem.UnitKNum;
            rowService["Unit"] = _selectService.ServiceUnit;
            rowService["UnitName"] = _selectService.ServiceUnitName;

            rowService["Num"] = _InvPageItem.Num;

            rowService["IsBonus"] = _InvPageItem.IsBonus;
            rowService["BuyFeeAmount2"] = _InvPageItem.BuyFeeAmount2;

            rowService["BuyAmount2"] = _InvPageItem.BuyAmount2;


            rowService["SellPer"] = _InvPageItem.SellPer;
            rowService["SellFeeAmount"] = _InvPageItem.SellFeeAmount;
            rowService["SellFeeAmount2"] = _InvPageItem.SellFeeAmount2;

            rowService["BuyFeeAmount"] = _InvPageItem.BuyFeeAmount;
            rowService["BuyAmount"] = _InvPageItem.BuyAmount;

            rowService["TaxAmount"] = _InvPageItem.TaxAmount;

            rowService["DiscountAmount"] = _InvPageItem.DiscountAmount;

            rowService["ExpirationDate"] = _InvPageItem.ExpirationDate;


            rowService["BuyAmountLast"] = _InvPageItem.BuyAmountLast;
            rowService["StockNum"] = _InvPageItem.StockNum;
            rowService["StockNumAll"] = _InvPageItem.StockNumAll;
            rowService["SellAmountLast"] = _InvPageItem.SellAmountLast;

            rowService["SellAmount"] = _InvPageItem.SellAmount;
            rowService["SellAmount2"] = _InvPageItem.SellAmount2;


            if (_InvPageItem.IsBonus)
                _InvPageItem.ResultAmount = 0;
            else
                _InvPageItem.ResultAmount =
                    _InvPageItem.BuyAmount + _InvPageItem.TaxAmount - _InvPageItem.DiscountAmount;

            rowService["ResultAmount"] = _InvPageItem.ResultAmount;


            _dtInvPageItemList.Rows.Add(rowService);

            //----Empty-----
            _selectService = new BLL.Models.Service();
            _InvPageItem = new InvPageItem();
            _selInvService = new BLL.Models.Service();
            InvInfo = "";
            //----End-----

            CalcTotalAmount();
        }
    }

    protected void OnfocusoutDiscountAmount2()
    {
        CalcTotalAmount();
    }

    protected void OnfocusoutOtherAmount()
    {
        CalcTotalAmount();
    }

    protected void OnfocusoutTaxAmount2()
    {
        CalcTotalAmount();
    }

    private void CalcTotalAmount()
    {
        _TotalBuyAmount = (long)Convert.ToUInt64(_dtInvPageItemList.Compute("Sum(BuyAmount)", "1=1"));
        _TotalSellAmount = (long)Convert.ToUInt64(_dtInvPageItemList.Compute("Sum(SellAmount)", "1=1"));
        _DiscountAmount = (long)Convert.ToUInt64(_dtInvPageItemList.Compute("Sum(DiscountAmount)", "1=1"));
        _TaxAmount = (long)Convert.ToUInt64(_dtInvPageItemList.Compute("Sum(TaxAmount)", "1=1"));

        if (!DBNull.Value.Equals(_dtInvPageItemList.Compute("Sum(BuyAmount)", "IsBonus=true")))
            _TotalBonusAmount = (long)Convert.ToUInt64(_dtInvPageItemList.Compute("Sum(BuyAmount)", "IsBonus=true"));

        _InvPage.BonusAmount = _TotalBonusAmount;

        CalcTotalAmount2();
    }

    private void CalcTotalAmount2()
    {
        _OtherAmount = Convert.ToInt64(_InvPage.OtherAmount);

        _DiscountAmount2 = (long)Convert.ToUInt64(_InvPage.DiscountAmount2);
        _TotalDiscountAmount = _DiscountAmount + _DiscountAmount2;
        _InvPage.TotalDiscountAmount = _TotalDiscountAmount;

        _TaxAmount2 = (long)Convert.ToUInt64(_InvPage.TaxAmount2);
        _TotalTaxAmount = _TaxAmount + _TaxAmount2;
        _InvPage.TotalTaxAmount = _TotalTaxAmount;

        _TotalResultAmount =
            _TotalBuyAmount - _TotalDiscountAmount - _TotalBonusAmount + _OtherAmount + _TotalTaxAmount;
        _InvPage.ResultAmount = _TotalResultAmount;
    }

    protected void DoDel()
    {
        //if (SelectedGridRows != null)
        //{
        //    int[] rows = _dtInvPageItemList.SelectedGridRows();


        //    foreach (var sr in SelectedGridRows)
        //    {
        //        var a=sr;
        //    }

        //}


        //foreach (var row in _InvPageItemList)
        //{

        //    int NO = Convert.ToInt32(_InvPageItemList.GetDataRow(i)["RecNo"].ToString());
        //    DataRow row = _dtServiceReg.Select("RecNo=" + NO)[0];

        //    if (Convert.ToInt32(row["InvDID"]) == 0)
        //    {
        //        row.Delete();
        //    }
        //    else
        //    {
        //        row["CRUD"] = 4;
        //    }
        //}


        //_InvPageItemList.Remove(row);
    }

    protected void DoSave()
    {
        if (!CheckValidation()) return;

        _InvPage.CRUD = 0;
        _InvPage.InvType = 1;
        _InvPage.StorageID = _AppDataState.InvStorage.StorageID;
        _InvPage.StoragePeriodID = _AppDataState.InvStorage.StoragePeriodID;
        _InvPage.UserPersID = _AppDataState.Oper.OperPersID;

        _InvPage = _bllInvService.InvPageCRUD(_InvPage);

        InvPageItemSave();

        _bllInvService.InvPageAmountSave(_InvPage.InvPageID, _InvPage.UserPersID);

        Load();
    }

    private void InvPageItemSave()
    {
        if (_dtInvPageItemList.Rows.Count == 0) return;

        _InvPageItemList = _appConvertDtToList.ConvertDataTable<InvPageItem>(_dtInvPageItemList);

        var crud = 0;

        foreach (var row in _InvPageItemList)
        {
            crud = Convert.ToInt32(row.CRUD);

            row.CRUD = crud;
            row.InvType = 1;
            row.InvPageID = _InvPage.InvPageID;
            row.InvCategoryType = _InvPage.InvCategoryType;
            row.StorageID = _InvPage.StorageID;
            row.StoragePeriodID = _InvPage.StoragePeriodID;

            _bllInvService.InvPageItemCRUD(row);

            if (crud == 0) row.CRUD = 2;

            if (crud == 4) _InvPageItemList.Remove(row);
        }
    }

    private void ColumnChooserButton_Click()
    {
        MyGrid.ShowColumnChooser();
    }

    private async Task ExportXlsxItem_Click()
    {
        await MyGrid.ExportToXlsxAsync(ExportFileName);
    }

    protected override void OnAfterRender(bool firstRender)
    {
        MyGrid.AutoFitColumnWidths();
        MyGrid.Reload();
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion

    #region Validation

    protected string RequiredErrorInvCategoryType,
        RequiredErrorInvService,
        RequiredErrorNum2,
        RequiredErrorUnit2,
        RequiredErrorBuyFeeAmount2,
        RequiredErrorTransfereeID,
        RequiredErrorInvoiceDate,
        RequiredErrorInvPageCode2,
        RequiredErrorSellerID;

    private bool CheckValidationServiceAdd()
    {
        var isValid = true;

        RequiredErrorInvCategoryType = "";
        RequiredErrorInvService = "";
        RequiredErrorNum2 = "";
        RequiredErrorUnit2 = "";
        RequiredErrorBuyFeeAmount2 = "";

        if (_InvPage.InvCategoryType == 0)
        {
            RequiredErrorInvCategoryType = errorLClassLabel;
            isValid = false;
        }

        if (_selInvService.ServiceCode == 0)
        {
            RequiredErrorInvService = errorLClassLabel;
            isValid = false;
        }

        if (Convert.ToDouble(_InvPageItem.Num2) == 0)
        {
            RequiredErrorNum2 = errorLClassLabel;
            isValid = false;
        }

        if (Convert.ToDouble(_InvPageItem.Unit2) == 0)
        {
            RequiredErrorUnit2 = errorLClassLabel;
            isValid = false;
        }

        if (_InvPageItem.BuyFeeAmount2 == 0 && _InvPage.InvCategoryType != 2)
        {
            RequiredErrorBuyFeeAmount2 = errorLClassLabel;
            isValid = false;
        }

        return isValid;
    }

    protected bool CheckValidation()
    {
        var isValid = true;

        RequiredErrorInvCategoryType = "";
        RequiredErrorSellerID = "";
        RequiredErrorTransfereeID = "";
        RequiredErrorInvoiceDate = "";
        RequiredErrorInvPageCode2 = "";

        if (_InvPage.InvCategoryType == 0)
        {
            RequiredErrorInvCategoryType = errorLClassLabel;
            isValid = false;
        }

        if (_InvPage.SellerID == 0)
        {
            RequiredErrorSellerID = errorLClassLabel;
            isValid = false;
        }

        if (_InvPage.TransfereeID == 0)
        {
            RequiredErrorTransfereeID = errorLClassLabel;
            isValid = false;
        }

        if (string.IsNullOrEmpty(_InvPage.Date2))
        {
            RequiredErrorInvoiceDate = errorLClassLabel;
            isValid = false;
        }

        if (string.IsNullOrEmpty(_InvPage.InvPageCode2))
        {
            RequiredErrorInvPageCode2 = errorLClassLabel;
            isValid = false;
        }

        return isValid;
    }

    #endregion
}