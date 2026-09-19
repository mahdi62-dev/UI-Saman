using System.Data;
using APP;
using API.APP.HTML;
using BLL;
using DAL;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Pages.Cash;

public partial class CashReport : ComponentBase
{
    protected bool _IsShowReport;
    protected string _StartDate, _EndDate;

    protected string PageTitle = "/ گزارش صندوق";
    protected bool _reportPopupVisible;
    protected string _reportConnstr = "";
    private IGrid MyGrid { get; set; }

    #region Cash

    protected HTML _appHtml = new();
    protected Dep _bllDep = new();
    protected ADR _bllADR = new();
    protected BLL.Dr _bllDr = new();
    protected BLL.Models.Cash _Cash = new();
    protected BLL.Models.Cash _CashSidbar = new();

    protected BLL.Cash _bllCash = new();

    protected List<BLL.Models.ADR> _AdrTransTypeList = new();
    protected List<BLL.Models.ADR> _AdrPayTypeList = new();
    protected List<BLL.Models.ADR> _AdrPayGroupList = new();
    protected List<BLL.Models.ADR> _AdrBankList = new();
    protected List<BLL.Models.ADR> _AdrAboutList = new();
    protected List<BLL.Models.Dr> _DrList = new();
    protected List<BLL.Models.Cash> _CashList = new();

    protected long TotalGetAmount => _CashList.Where(x => x.PayAmount > 0).Sum(x => x.PayAmount);
    protected long TotalReturnAmount => Math.Abs(_CashList.Where(x => x.PayAmount < 0).Sum(x => x.PayAmount));
    protected long NetAmount => _CashList.Sum(x => x.PayAmount);
    protected int ReceiptCount => _CashList.Count;
    protected long CashPayAmount => _CashList.Where(x => x.PayType == 2 && x.PayAmount > 0).Sum(x => x.PayAmount);
    protected long NonCashPayAmount => _CashList.Where(x => x.PayType != 2 && x.PayAmount > 0).Sum(x => x.PayAmount);

    protected override void OnInitialized()
    {
        var today = new API.APP.SDate().ShamsiDate().Substring(0, 10);
        _StartDate = today + " 00:00";
        _EndDate = today + " 23:59";
    }

    protected void DoSearch()
    {
        _CashList = _bllCash.GetCashDataReport(_StartDate, _EndDate);
    }

    private void OnRowClickGridCash(GridRowClickEventArgs e)
    {
        var cashID = Convert.ToInt32(e.Grid.GetRowValue(e.VisibleIndex, "CashID"));
        _CashSidbar = _CashList.Where(cashid => cashid.CashID == cashID).FirstOrDefault();
    }

    protected void DoPrint()
    {
        if (string.IsNullOrWhiteSpace(_StartDate) || string.IsNullOrWhiteSpace(_EndDate))
        {
            DoSearch();
        }

        _reportConnstr = CSet.cnStringHIS;
        _reportPopupVisible = true;
    }

    protected void CloseReportPopup()
    {
        _reportPopupVisible = false;
    }

    private void DoPrintLegacyReference()
    {
        //            string Date1 = datStartCashDate.Text;
        //            string Date2 = datEndCashDate.Text;

        //            StiLicense.Key =
        //                "6vJhGtLLLz2GNviWmUTrhSqnOItdDwjBylQzQcAOiHl2AD0gPVknKsaW0un+3PuM6TTcPMUAWEURKXNso0e5OFPaZYasFtsxNoDemsFOXbvf7SIcnyAkFX/4u37NTfx7g+0IqLXw6QIPolr1PvCSZz8Z5wjBNakeCVozGGOiuCOQDy60XNqfbgrOjxgQ5y/u54K4g7R/xuWmpdx5OMAbUbcy3WbhPCbJJYTI5Hg8C/gsbHSnC2EeOCuyA9ImrNyjsUHkLEh9y4WoRw7lRIc1x+dli8jSJxt9C+NYVUIqK7MEeCmmVyFEGN8mNnqZp4vTe98kxAr4dWSmhcQahHGuFBhKQLlVOdlJ/OT+WPX1zS2UmnkTrxun+FWpCC5bLDlwhlslxtyaN9pV3sRLO6KXM88ZkefRrH21DdR+4j79HA7VLTAsebI79t9nMgmXJ5hB1JKcJMUAgWpxT7C7JUGcWCPIG10NuCd9XQ7H4ykQ4Ve6J2LuNo9SbvP6jPwdfQJB6fJBnKg4mtNuLMlQ4pnXDc+wJmqgw25NfHpFmrZYACZOtLEJoPtMWxxwDzZEYYfT";

        //            string FirstDayOfMonth = Date1.Substring(0, 8) + "01 00:00";

        //            string tsqlVCashBook =
        //                @"
        //SELECT 
        //ISNULL(SUM(c.PayAmount),0) AS TotalCashPayAmount,
        //COUNT(*) AS CashCount
        //FROM dbo.Cash c
        //WHERE CashDate BETWEEN '1402/04/01 00:00' AND dbo.SDateAdd('DAY', -1, @Date2)
        //AND c.PayType=2 --AND c.PayGroup IN (1,4)

        //";

        //            tsqlVCashBook = tsqlVCashBook.Replace("@Date1", "'" + FirstDayOfMonth + "'");
        //            tsqlVCashBook = tsqlVCashBook.Replace("@Date2", "'" + Date2 + "'");

        //            string tsqlVCashReport =
        //                @"
        // SELECT *
        //	,CASE WHEN PayAmount<0 THEN N'برگشتی' ELSE N'' END AS PayAmountStatus
        //FROM [dbo].[vCashReport]
        //Where 
        //CashDate between @Date1 AND @Date2
        //--AND PayGroup =1

        // ORDER BY CashID

        //";

        //            tsqlVCashReport = tsqlVCashReport.Replace("@Date1", "'" + Date1 + "'");
        //            tsqlVCashReport = tsqlVCashReport.Replace("@Date2", "'" + Date2 + "'");


        //            string tsqlVCashBook2 =
        //                @"
        // SELECT
        //TotalPayAmount,
        //TotalPayAmountClinic,
        //TotalGetAmount,
        //TotalRetAmount,
        //TotalClinicNaghdiGetAmount,
        //TotalClinicNaghdiRetAmount,
        //TotalCashPayAmountNaghdiGet,
        //TotalCashPayAmountNaghdiRet,
        //TotalBankPayAmountGheyrNaghdiGet,
        //TotalBankPayAmountGheyrNaghdiRet,
        //BankPasargadPos,
        //BankTejaratPos,
        //BankPasargadFish,
        //BankTejaratFish
        //FROM
        //(
        // SELECT  
        // ISNULL(SUM(CAST(c.PayAmount AS BIGINT)),0) AS TotalPayAmount
        //,ISNULL(SUM(CASE WHEN c.PayGroup=1 THEN CAST(c.PayAmount AS BIGINT) ELSE 0 END),0) AS TotalPayAmountClinic

        //,ISNULL(SUM(CASE WHEN c.PayAmount>0 THEN CAST(c.PayAmount AS BIGINT) ELSE 0 END),0) AS TotalGetAmount
        //,ISNULL(SUM(CASE WHEN c.PayAmount<0 THEN CAST(c.PayAmount AS BIGINT) ELSE 0 END),0) AS TotalRetAmount

        //,ISNULL(SUM(CASE WHEN c.PayAmount>0 AND c.PayType=2 AND c.PayGroup=1 THEN CAST(c.PayAmount AS BIGINT) ELSE 0 END),0) AS TotalClinicNaghdiGetAmount
        //,ISNULL(SUM(CASE WHEN c.PayAmount<0 AND c.PayType=2 AND c.PayGroup=1 THEN CAST(c.PayAmount AS BIGINT) ELSE 0 END),0) AS TotalClinicNaghdiRetAmount

        //,ISNULL(SUM(CASE WHEN c.PayAmount>0 AND c.PayType=2  THEN CAST(c.PayAmount AS BIGINT) ELSE 0 END),0) AS TotalCashPayAmountNaghdiGet
        //,ISNULL(SUM(CASE WHEN c.PayAmount<0 AND c.PayType=2  THEN CAST(c.PayAmount AS BIGINT) ELSE 0 END),0) AS TotalCashPayAmountNaghdiRet

        //,ISNULL(SUM(CASE WHEN c.PayAmount>0 AND c.PayType<>2 AND c.PayGroup=1 THEN CAST(c.PayAmount AS BIGINT) ELSE 0 END),0) AS TotalBankPayAmountGheyrNaghdiGet
        //,ISNULL(SUM(CASE WHEN c.PayAmount<0 AND c.PayType<>2 AND c.PayGroup=1 THEN CAST(c.PayAmount AS BIGINT) ELSE 0 END),0) AS TotalBankPayAmountGheyrNaghdiRet


        //,ISNULL(SUM(CASE WHEN c.PayType IN (1) AND c.PayGroup=1 AND c.Bank=7 THEN CAST(c.PayAmount AS BIGINT) ELSE 0 END),0) AS BankPasargadPos
        //,ISNULL(SUM(CASE WHEN c.PayType IN (1) AND c.PayGroup=1 AND c.Bank=16 THEN CAST(c.PayAmount AS BIGINT) ELSE 0 END),0) AS BankTejaratPos


        //,ISNULL(SUM(CASE WHEN c.PayType IN (3) AND c.PayGroup=1 AND c.Bank=7 THEN CAST(c.PayAmount AS BIGINT) ELSE 0 END),0) AS BankPasargadFish
        //,ISNULL(SUM(CASE WHEN c.PayType IN (3) AND c.PayGroup=1 AND c.Bank=16 THEN CAST(c.PayAmount AS BIGINT) ELSE 0 END),0) AS BankTejaratFish

        //FROM dbo.Cash c
        //WHERE CashDate BETWEEN @Date1 AND @Date2
        //--AND c.PayGroup =1
        // ) AS T
        //";
        //            tsqlVCashBook2 = tsqlVCashBook2.Replace("@Date1", "'" + Date1 + "'");
        //            tsqlVCashBook2 = tsqlVCashBook2.Replace("@Date2", "'" + Date2 + "'");
        //            tsqlVCashBook2 = tsqlVCashBook2.Replace("@FirstDayOfMonth", "'" + FirstDayOfMonth + "'");

        //            string RptProperty =
        //                @"  SELECT
        //            dbo.SCurDateTime() AS PrintDate
        //            ,'@DateRange' as DateRange
        //            ,'@ReportUserName' AS ReportUserName ";

        //            RptProperty = RptProperty.Replace("@DateRange", Date1.Substring(0, 10) + " تا " + Date2.Substring(0, 10));
        //            RptProperty = RptProperty.Replace("@ReportUserName", GL.UserPersName);


        //            Stimulsoft.Report.StiReport report = _bllReport.RepRptFileLoad(100005);

        //            StiSqlDatabase sti = new StiSqlDatabase("SamanServer", cSet.cnStringA);
        //            report.Dictionary.Databases[0] = sti;

        //            ////var t = report.Dictionary.DataSources.Items;


        //            ((StiSqlSource)report.Dictionary.DataSources["vCashBook"]).SqlCommand = tsqlVCashBook;
        //            ((StiSqlSource)report.Dictionary.DataSources["vCashBook2"]).SqlCommand = tsqlVCashBook2;
        //            ((StiSqlSource)report.Dictionary.DataSources["vCashReport"]).SqlCommand = tsqlVCashReport;

        //            ((StiSqlSource)report.Dictionary.DataSources["RptProperty"]).SqlCommand = RptProperty;


        //            report.Show();
    }

    #endregion

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion

    #region FormSetting

    private readonly int _FormID = 2;
    private readonly FormSetting _bllFormSetting = new();
    private DataTable _dtFormSetting = new();

    protected string _ClassCaptionError = "badge bg-danger";


    protected bool uiDiscountReferTypeRequired,
        uiDiscountActionTakenRequired,
        uiDiscountTypeRequired,
        uiDiscountAmountRequired;

    private void FormSetting()
    {
        _dtFormSetting = _bllFormSetting.FormSettingLoad(_FormID);
        FormSettingUI();
    }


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


            if (UiName == "DiscountReferType") uiDiscountReferTypeRequired = UiRequired;

            if (UiName == "DiscountActionTaken") uiDiscountActionTakenRequired = UiRequired;

            if (UiName == "DiscountType") uiDiscountTypeRequired = UiRequired;

            if (UiName == "DiscountAmount") uiDiscountAmountRequired = UiRequired;
        }
    }

    #endregion

    #region Validation

    protected string
        CaptionPayAmountCss,
        CaptionPayGroupCss,
        CaptionPayTypeCss,
        CaptionBankCss,
        CaptionTransTypeCss,
        CaptionCashDateCss;

    protected bool CheckValidation()
    {
        var isValid = true;

        CaptionPayAmountCss = "";
        CaptionPayGroupCss = "";
        CaptionPayTypeCss = "";
        CaptionBankCss = "";
        CaptionTransTypeCss = "";
        CaptionCashDateCss = "";

        if (_Cash.PayGroup == 0)
        {
            CaptionPayGroupCss = _appHtml.ClassChange(CaptionPayGroupCss, _ClassCaptionError, true);
            isValid = false;
        }


        if (_Cash.PayAmount.ToString() == "0" || string.IsNullOrEmpty(_Cash.PayAmount.ToString()))
        {
            CaptionPayAmountCss = _appHtml.ClassChange(CaptionPayAmountCss, _ClassCaptionError, true);
            isValid = false;
        }

        if (_Cash.PayType == 0)
        {
            CaptionPayTypeCss = _appHtml.ClassChange(CaptionPayTypeCss, _ClassCaptionError, true);
            isValid = false;
        }

        if ((_Cash.PayType == 1 || _Cash.PayType == 3) && _Cash.Bank == 0)
        {
            CaptionBankCss = _appHtml.ClassChange(CaptionBankCss, _ClassCaptionError, true);
            isValid = false;
        }

        if (_Cash.PayGroup == 0)
        {
            CaptionPayGroupCss = _appHtml.ClassChange(CaptionPayGroupCss, _ClassCaptionError, true);
            isValid = false;
        }


        if (_Cash.TransType == 0)
        {
            CaptionTransTypeCss = _appHtml.ClassChange(CaptionTransTypeCss, _ClassCaptionError, true);
            isValid = false;
        }

        //if (string.IsNullOrEmpty(_Cash.CashDate.ToString()))
        //{
        //    CaptionCashDateCss = _appHtml.ClassChange(CaptionCashDateCss, _ClassCaptionError, true);
        //    isValid = false;
        //}


        return isValid;
    }

    #endregion
}