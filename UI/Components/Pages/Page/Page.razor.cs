using System.Data;
using API.APP.HTML;
using BLL;
using BLL.Models;
using DAL;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;
using UI.Components.Shared.UC.Enc;
using ADR = BLL.ADR;
using Dep = BLL.Dep;
using DrPrescription = BLL.DrPrescription;
using InvStorage = BLL.InvStorage;
using Personnel = BLL.Personnel;
using Service = BLL.Service.Service;
using ServicePrice = BLL.ServicePrice;
using ServiceReg = BLL.ServiceReg;

namespace UI.Components.Pages.Page;

public partial class Page : ComponentBase
{
    private readonly ADR _bllADR = new();
    protected HTML _appHtml = new();
    protected BLL.Cash _bllCash = new();
    protected Dep _bllDep = new();
    protected BLL.Dr _bllDr = new();
    protected DrPrescription _bllDrPrescription = new();

    protected BLL.Page _bllPage = new();
    protected Personnel _bllPersonnel = new();
    protected BLL.Report _bllReport = new();
    protected Service _bllService = new();
    protected ServicePrice _bllServicePrice = new();
    protected ServiceReg _bllServiceReg = new();
    protected InvStorage _bllStorage = new();
    protected BLL.Models.Cash _cash = new();
    protected BLL.Models.Dep _dep = new();
    protected BLL.Models.Dr _dr = new();

    protected List<BLL.Models.Dr> _DrList = new();
    protected BLL.Models.DrPrescription _DrPrescription = new();
    protected DataTable _dtDrReportListSearch;
    protected DataTable _dtReportApp;
    protected EncSidebar _encSidebar;
    protected InvPage _InvPageInfo = new();
    protected bool _IsBool = false;
    protected bool _IsDrug;

    protected BLL.Models.Page _page = new();
    protected BLL.Models.Personnel _personnel = new();
    protected bool _PopupShowReport;
    protected BLL.Models.Service _selService = new();
    protected List<BLL.Models.Service> _ServiceList = new();

    protected List<BLL.Models.Service> _ServicePackageList = new();
    protected List<BLL.Models.Service> _ServicePackageList1 = new();
    protected BLL.Models.ServicePrice _servicePrice = new();
    protected BLL.Models.ServiceReg _serviceReg = new();
    protected List<BLL.Models.ServiceReg> _ServiceRegList = new();
    private string _sqlWhere;
    protected List<BLL.Models.Personnel> _TechPersList = new();

    private List<BLL.Models.ADR> AdrPageService = new();

    protected string InvInfo = "";
    protected string PageTitle = "/ ثبت سرویس";
    protected bool PopupDrReportList;
    private IReadOnlyList<object> SelectedGridRows { get; set; }
    private IGrid MyGrid { get; set; }
    protected bool IsNotManualPriceInput { get; set; } = true;
    protected string _PopupBodyMassage { get; set; }
    protected string _PopupHeaderText { get; set; }
    protected string _ButtonText1 { get; set; }
    protected string _ButtonText2 { get; set; } = null;
    protected bool _PopupDialogVisible { get; set; }
    protected bool _IsWarningMessage { get; set; }
    protected bool _PopupResult { get; set; }

    protected bool _PopupReportDialogVisible { get; set; }
    protected string _PopupReportHeaderText { get; set; }
    protected string _RepID { get; set; } = "";
    protected string _var1 { get; set; }
    protected string _var2 { get; set; }
    protected bool _IsVarRaplace { get; set; }
    protected bool _PageServiceEnabled { get; set; } = true;
    protected string _Connstr { get; set; }
    protected bool _IsEnableRepList { get; set; }
    protected bool ShowCashPagePopup { get; set; }
    protected string _HeaderCashText { get; set; } = "";
    protected string _PageServiceName { get; set; } = "";

    protected override void OnInitialized()
    {
        FormSetting();
        Load();
        _DrList = _bllDr.GetDrList(null);
        _TechPersList = _bllPersonnel.GetPersList("PersType = 5 AND IsDisable=0", "SortID");
        AdrPageService = _bllADR.GetAdrListSP("PageService");
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
            if (_page.PageID > 0)
            {
                _PageServiceEnabled = false;
                StateHasChanged();
            }
    }

    protected void Load()
    {
        LoadDepStorage();

        OnPageChanged();

        ComboBoxDefaultValue();

        ServiceListLoad();

        LoadReportApp();
    }

    public void LoadDepStorage()
    {
        _AppDataState.DS.DepCur.DepID = _AppDataState.DS.DepID;
        _AppDataState.DS.DepCur = _bllDep.DepCRUD(_AppDataState.DS.DepCur);
        _AppDataState.InvStorage.StorageID = _AppDataState.DS.DepCur.StorageID;
        _AppDataState.InvStorage.StoragePeriodID = _AppDataState.DS.DepCur.StoragePeriodID;
    }


    public void ComboBoxDefaultValue()
    {
        _dr.DrID = uiRegDrDefaultValue;
        _page.PageService = uiPageServiceDefaultValue;
    }

    public void ServiceListLoad()
    {
        BLL.Models.Service s = new();

        s.DepID = _AppDataState.DS.DepID;
        s.FuncType = 2;
        _ServiceList = _bllService.ServiceCRUD(s);
    }

    public void LoadReportApp()
    {
        //_dtDrReportListSearch = _bllReport.GetReportAppList(_page.PageID);
        //if (_dtDrReportListSearch.Rows.Count > 0)
        //{
        //    PopupDrReportList = true;
        //}
    }

    protected void ServiceListTextChanged(ChangeEventArgs e)
    {
        BLL.Models.Service s = new();

        s.DepID = _AppDataState.DS.DepID;
        s.Name = e.Value.ToString();
        s.FuncType = 1; //Search

        if (s.Name.Length > 0)
            _ServiceList = _bllService.ServiceCRUD(s);
        else
            ServiceListLoad();
    }

    protected void SelectServiceChanged(BLL.Models.Service s)
    {
        _serviceReg = new BLL.Models.ServiceReg();

        if (s == null)
            return;

        var serviceType = s.ServiceType;

        if (s.ServiceID > 0 && serviceType > 0)
        {
            if (s.ServiceCategory == 41 || s.ServiceCategory == 51)
            {
                _IsDrug = true;

                _InvPageInfo = _bllStorage.GetItemData(_AppDataState.InvStorage.StorageID,
                    _AppDataState.InvStorage.StoragePeriodID,
                    s.ServiceCategory, s.ServiceCode);

                InvInfo = s.Name + " موجودی : " + _InvPageInfo.StockNum + " " + s.ServiceUnitName;
            }
            else
            {
                _IsDrug = false;
                InvInfo = "";
            }

            _serviceReg.ServiceID = s.ServiceID;
            _serviceReg.ServiceCode = s.ServiceCode;
            _serviceReg.ServiceName = s.Name;
            //_serviceReg.Num 
            _serviceReg.ServiceCategory = s.ServiceCategory;
            //_serviceReg.DrID 
            //_serviceReg.PersID
            //_serviceReg.PersID2
            //_serviceReg.IsOIC 
            _serviceReg.ServiceUnitName = s.ServiceUnitName;
            _serviceReg.IsManualPrice = s.IsManualPrice;

            _servicePrice = new BLL.Models.ServicePrice();
            _servicePrice.CRUD = 1;
            _servicePrice.FuncType = 100;
            _servicePrice.RegDate = _page.Date;
            _servicePrice.ServiceID = _serviceReg.ServiceID;
            _servicePrice.EncID = _AppDataState.EncCur.EncID;
            _servicePrice.DrID = _serviceReg.DrID;
            _servicePrice.IsOIC = _serviceReg.IsOIC;
            _servicePrice.ManualPrice = 0;
            _servicePrice.IsOpr = false;

            _servicePrice = _bllServicePrice.ServicePriceCRUD(_servicePrice);

            if (!_serviceReg.IsManualPrice)
                _serviceReg.TotalPrice = _servicePrice.TotalPrice;


            _serviceReg.RecNO = _ServiceRegList.Count + 1;

            IsNotManualPriceInput = false;
            if (_serviceReg.IsManualPrice)
            {
                IsNotManualPriceInput = true;
                _serviceReg.TotalAmount = 0;
            }
        }

        //for ServicePackage
        else if (s.ServiceID > 0 && serviceType < 0)
        {
            ServicePackageItemLoad(s.ServiceID);

            _ServicePackageList1 = new List<BLL.Models.Service>();
            _ServicePackageList = new List<BLL.Models.Service>();
        }
    }

    protected void SelectPageServiceChanged(BLL.Models.ADR ps)
    {
        var depid = _AppDataState.DS.DepID;

        _PageServiceName = ps.Name;

        _AppDataState.DS.DepID = ps.Val1;

        ServiceListLoad();

        _AppDataState.DS.DepID = depid;
    }

    protected void ServicePackageItemLoad(int servicePackageID)
    {
        _ServicePackageList = _bllService.ServicePakageItem(servicePackageID);

        foreach (var s in _ServicePackageList)
            _ServicePackageList1.Add(_ServiceList.Where(r => r.ServiceCode == s.ServiceCode).FirstOrDefault());

        if (_ServicePackageList1.Count > 0)
            foreach (var s in _ServicePackageList1)
            {
                _serviceReg.ServiceID = s.ServiceID;
                _serviceReg.ServiceCode = s.ServiceCode;
                _serviceReg.ServiceName = s.Name;
                _serviceReg.ServiceCategory = s.ServiceCategory;
                _serviceReg.ServiceUnitName = s.ServiceUnitName;
                _serviceReg.IsManualPrice = s.IsManualPrice;

                _servicePrice = new BLL.Models.ServicePrice();
                _servicePrice.CRUD = 1;
                _servicePrice.FuncType = 100;
                _servicePrice.RegDate = _page.Date;
                _servicePrice.ServiceID = _serviceReg.ServiceID;
                _servicePrice.EncID = _AppDataState.EncCur.EncID;
                _servicePrice.DrID = _serviceReg.DrID;
                _servicePrice.IsOIC = _serviceReg.IsOIC;
                _servicePrice.ManualPrice = 0;
                _servicePrice.IsOpr = false;

                _servicePrice = _bllServicePrice.ServicePriceCRUD(_servicePrice);

                if (!_serviceReg.IsManualPrice)
                    _serviceReg.TotalPrice = _servicePrice.TotalPrice;


                _serviceReg.RecNO = _ServiceRegList.Count + 1;

                IsNotManualPriceInput = false;
                if (_serviceReg.IsManualPrice)
                {
                    IsNotManualPriceInput = true;
                    _serviceReg.TotalAmount = 0;
                }

                DoAdd();
            }
    }

    protected void DoAdd()
    {
        if (!CheckValidation()) return;

        if (_IsDrug)
        {
            double stokNumAfter = 0;
            stokNumAfter = _InvPageInfo.StockNum - double.Parse(_serviceReg.Num.ToString());
            if (stokNumAfter < 0)
            {
                _PopupBodyMassage = "تعداد ثبتی " + Math.Abs(stokNumAfter) + " از موجودی " + _InvPageInfo.StockNum +
                                    " بیشتر می باشد!!!";
                _PopupHeaderText = "پیام";
                _ButtonText1 = "تائید";
                _IsWarningMessage = true;
                _PopupDialogVisible = true;
                return;
            }

            //if (_ModID == 28)
            //{
            //    ServiceCategory += 1; //تبدیل به دارو و لوازم اتاق عمل
            //}
        }

        InvInfo = "";

        if (_serviceReg.ServiceID == 0) return;

        _serviceReg.DrID = _dr.DrID;
        _serviceReg.DrName = _dr.Name;
        _serviceReg.PersID = _personnel.PersID;
        _serviceReg.TotalAmount = Convert.ToInt64(_serviceReg.TotalPrice * _serviceReg.Num);

        _ServiceRegList.Add(_serviceReg);

        _serviceReg = new BLL.Models.ServiceReg();
        _selService = new BLL.Models.Service();

        DoPageSave();
        ServiceListLoad();

        _PageServiceEnabled = false;
    }

    protected void DoDel()
    {
        if (SelectedGridRows != null)
        {
            foreach (BLL.Models.ServiceReg sr in SelectedGridRows)
                _ServiceRegList.Where(w => w.RecNO == sr.RecNO).ToList().ForEach(i => i.CRUD = 4);

            DoPageSave();
        }
    }

    private void DoPageNew()
    {
        _page = new BLL.Models.Page();
        _page.EncID = _AppDataState.EncCur.EncID;
        _serviceReg = new BLL.Models.ServiceReg();
        _ServiceRegList = new List<BLL.Models.ServiceReg>();

        _encSidebar.PageNew(_page);

        DoChechIsEnableRepList();
        ComboBoxDefaultValue();

        _PageServiceEnabled = true;
    }

    private void DoReport()
    {
        _dtDrReportListSearch = _bllServiceReg.DrReportListSearch(_page.PageID);
        if (_dtDrReportListSearch.Rows.Count > 0) PopupDrReportList = true;
    }

    protected void DrReportListPopupClose()
    {
        PopupDrReportList = false;
        _AppDataState.PageState.PageID = _page.PageID;
        NavigationManager.NavigateTo("./DrReport");
    }

    protected void DoPageSave()
    {
        var crud = 0;
        if (_page.PageID > 0)
            crud = 2;

        _page.CRUD = crud;
        _page.EncID = _AppDataState.EncCur.EncID;

        _page.ModID = _AppDataState.DS.ModID;
        _page.DepID = _AppDataState.DS.DepID;
        _page.StorageID = _AppDataState.InvStorage.StorageID;
        _page.StoragePeriodID = _AppDataState.InvStorage.StoragePeriodID;
        _page.UserPersID = _AppDataState.Oper.OperPersID;

        _page = _bllPage.PageCRUD(_page);

        ServiceRegSave();
        _bllPage.PageAmountSave(_page.PageID);
        _encSidebar.PageList(_page.PageCode);

        _ServiceRegList = _bllServiceReg.ServiceRegLoadList(1, _page.PageID);

        MyGrid.ClearSelection();
        MyGrid.Reload();

        if (_ServiceRegList.Count == 0)
            _PageServiceEnabled = true;
    }

    private void ServiceRegSave()
    {
        var serviceRegListSave =
            _ServiceRegList.Where(serviceReg => serviceReg.CRUD != 1).ToList();

        if (serviceRegListSave.Count == 0)
            return;

        foreach (var sr in serviceRegListSave)
        {
            if (sr.IsManualPrice)
                sr.TotalAmountManual = sr.TotalAmount;

            _bllServiceReg.ServiceRegSave(
                sr.CRUD,
                _page.PageID,
                _AppDataState.InvStorage.StorageID,
                _AppDataState.InvStorage.StoragePeriodID,
                _dr.DrID,
                _personnel.PersID,
                sr.SRID,
                sr.ServiceID,
                sr.Num,
                sr.ServiceCategory,
                sr.TotalAmountManual);
        }
    }

    protected void DoEncCur()
    {
        NavigationManager.NavigateTo("./EncCur");
    }

    private void OnPageChanged()
    {
        ServiceRegLoad(_page.PageID);
        DoChechIsEnableRepList();
    }

    private void ServiceRegLoad(int pageID)
    {
        _ServiceRegList = new List<BLL.Models.ServiceReg>();
        _ServiceRegList = _bllServiceReg.ServiceRegLoadList(1, _AppDataState.PageCur.PageID);

        if (_ServiceRegList.Count == 0)
            _PageServiceEnabled = true;
    }

    private void DoCash()
    {
        if (_AppDataState.Center.Name == "دکتر عبدالوهاب برادران")
        {
            _PopupBodyMassage = "به این آیتم دسترسی ندارید";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;
            return;
        }

        _cash = new BLL.Models.Cash();

        _cash.CRUD = 0;
        _cash.ModID = _AppDataState.DS.ModID;
        _cash.CashType = 1;
        _cash.EncID = _page.EncID;
        _cash.PageID = _page.PageID;
        _cash.PayType = 1;
        _cash.PayGroup = 1;
        _cash.TransType = 1;
        _cash.PayAmount = _page.ResultAmount;
        _cash.DepID = _page.DepID;
        _cash.UserPersID = _AppDataState.Oper.OperPersID;

        _cash = _bllCash.CashCRUD(_cash);

        DoPageListServiceRegListLoad();

        DoSms();

        MyGrid.ClearSelection();
        MyGrid.Reload();
    }

    private void DoPageListServiceRegListLoad()
    {
        _encSidebar.PageList(_page.PageCode);
        _ServiceRegList = _bllServiceReg.ServiceRegLoadList(1, _page.PageID);

        if (_ServiceRegList.Count == 0)
            _PageServiceEnabled = true;
    }

    private void DoCashPage()
    {
        _HeaderCashText = _AppDataState.EncCur.EncID + " : " + _AppDataState.EncCur.FirstName + " " +
                          _AppDataState.EncCur.LastName;
        ShowCashPagePopup = true;
    }

    private void PopupCashPageClosed()
    {
        _HeaderCashText = "";
        ShowCashPagePopup = false;
    }

    protected void DoSms()
    {
        // ارسال پیامک
        _bllDrPrescription.DrPrescriptionCRUD(0, 1, _DrPrescription, _AppDataState.EncCur.EncID);

        //_PopupBodyMassage = "پیامک راهنمای دارو ارسال گردید";
        //_PopupHeaderText = "پیام";
        //_ButtonText1 = "تائید";
        //_IsWarningMessage = true;
        //_PopupDialogVisible = true;
    }


    private void DoDiscount()
    {
        NavigationManager.NavigateTo("./Discount");
    }

    protected void DoCashPrint()
    {
        _PopupReportHeaderText = "صورتحساب بیمار";
        _RepID = "100023";
        _Connstr = CSet.cnStringHIS;
        _var1 = _page.PageID.ToString();
        _PopupReportDialogVisible = true;
    }

    protected void PopupShowReportClosed()
    {
        _PopupShowReport = false;
    }

    private void PopupReportClosed()
    {
        _PopupReportDialogVisible = false;
    }

    private void PopupClosed()
    {
        _PopupDialogVisible = false;

        if (!_PopupResult) return;
    }

    protected void DoPrintRepSurgDesc()
    {
        if (_AppDataState.PageCur.PageID > 0)
        {
            _PopupReportHeaderText = "فرم گزارش شرح عمل جراحی";
            _RepID = "100027";
            _Connstr = CSet.cnStringHIS;
            _var1 = _page.PageID.ToString();
            _PopupReportDialogVisible = true;
        }
    }

    protected void DoPrintIns2Bill(string ReportID)
    {
        if (_AppDataState.PageCur.PageID > 0 && SelectedGridRows != null)
        {
            _PopupReportHeaderText = "صورتحساب بیمه تکمیلی";
            _RepID = ReportID;
            _Connstr = CSet.cnStringHIS;
            _var1 = _page.PageID.ToString();

            _var2 = string.Join(", ", SelectedGridRows.OfType<BLL.Models.ServiceReg>().Select(x => x.SRID));
            ;

            _IsVarRaplace = true;
            _PopupReportDialogVisible = true;
        }
    }

    protected void DoChechIsEnableRepList()
    {
        if (_AppDataState.PageCur.PageID > 0)
            _IsEnableRepList = true;
        else
            _IsEnableRepList = false;
    }

    public void ShowDetails(GridDataColumnCellDisplayTemplateContext context)
    {
        _AppDataState.DrState.SRID = (int)context.GetRowValue("SRID");

        _dtDrReportListSearch = _bllServiceReg.DrReportListSearch(_page.PageID);

        if (_dtDrReportListSearch.Rows.Count == 0 || _dtDrReportListSearch is null) return;

        _dtDrReportListSearch = _bllServiceReg.DrReportListSearch(_page.PageID);
        _AppDataState.DrState.DrReportID = _dtDrReportListSearch.Select("SRID = " + _AppDataState.DrState.SRID)
            .FirstOrDefault().Field<int>("ID");
        _AppDataState.PageState.PageID = _page.PageID;

        NavigationManager.NavigateTo("./DrReport");
    }


    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion

    #region HTML

    protected string _navMenuCssClass;

    protected async Task ToggleNavMenu()
    {
        _navMenuCssClass = await JSRuntime.InvokeAsync<string>("GetElementClassName", "body");

        if (_navMenuCssClass == "rtl")
            await JSRuntime.InvokeVoidAsync("addCssClassToBody", "sidebar-icon-only");
        else
            await JSRuntime.InvokeVoidAsync("setCssClassOfBody", "rtl");
    }

    protected string _navMenumdiCssClass = "sidebar sidebar-offcanvas";

    protected void TogglemdiNavMenu()
    {
        _navMenumdiCssClass = _navMenumdiCssClass == "sidebar sidebar-offcanvas active"
            ? "sidebar sidebar-offcanvas"
            : "sidebar sidebar-offcanvas active";
    }

    #endregion

    #region FormSetting

    private readonly int _FormID = 2;
    private readonly BLL.FormSetting _bllFormSetting = new();
    private DataTable _dtFormSetting = new();

    protected string uiPageTopCaption,
        uiPageDateCaption,
        uiPageDate2Caption,
        uiPageDate3Caption,
        uiPageIsEmergCaption,
        uiPageDrTechAssistCaption,
        uiPageServiceCaption,
        uiServiceRegDrCaption,
        uiServiceRegPersIDCaption,
        uiServiceRegPersID2Caption,
        uiServiceRegIsOICCaption;

    protected bool uiPageDateRequired,
        uiPageDate2Required,
        uiPageDate3Required,
        uiPageTechRequired,
        uiPageIsEmergRequired,
        uiPageDrAssistRequired,
        uiPageDrTechAssistRequired,
        uiPageServiceRequired,
        uiServiceRegDrRequired,
        uiServiceRegPersIDRequired,
        uiServiceRegPersID2Required,
        uiServiceRegIsOICRequired;

    protected bool uiPageDateVisible,
        uiPageDate2Visible,
        uiPageDate3Visible,
        uiPageIsEmergVisible,
        uiPageDrTechAssistVisible,
        uiPageServiceVisible,
        uiServiceRegDrVisible,
        uiServiceRegPersIDVisible,
        uiServiceRegPersID2Visible,
        uiServiceRegIsOICVisible;

    protected int uiPageServiceDefaultValue, uiRegDrDefaultValue, uiRegTechPersDefaultValue;

    private void FormSetting()
    {
        _dtFormSetting = _bllFormSetting.FormSettingLoad(_FormID);
        FormSettingUI();
    }

    private readonly string _ClassCaptionError = "badge bg-danger";

    private void FormSettingUI()
    {
        string UiName, UiCaption, UiTypePrefix, UiVisiblestr = "";
        int UiType = 0, FormSubID = 0, UiRecNo = 0, UiDefaultValue = 0;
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

            if (row["DefaultValue"] != DBNull.Value) UiDefaultValue = Convert.ToInt32(row["DefaultValue"]);


            if (UiName == "DrTechAssist")
            {
                uiPageDrTechAssistCaption = UiCaption;
                uiPageDrTechAssistRequired = UiRequired;
                uiPageDateVisible = UiVisible;
                uiRegTechPersDefaultValue = UiDefaultValue;
            }

            if (UiName == "PageDate")
            {
                uiPageDateCaption = UiCaption;
                uiPageDateRequired = UiRequired;
                uiPageDateVisible = UiVisible;
            }

            if (UiName == "PageDate2")
            {
                uiPageDate2Caption = UiCaption;
                uiPageDate2Required = UiRequired;
                uiPageDate2Visible = UiVisible;
            }

            if (UiName == "PageDate3")
            {
                uiPageDate3Caption = UiCaption;
                uiPageDate3Required = UiRequired;
                uiPageDate3Visible = UiVisible;
            }

            if (UiName == "PageIsEmerg")
            {
                uiPageIsEmergCaption = UiCaption;
                uiPageIsEmergRequired = UiRequired;
                uiPageIsEmergVisible = UiVisible;
            }

            if (UiName == "PageService")
            {
                uiPageServiceCaption = UiCaption;
                uiPageServiceRequired = UiRequired;
                uiPageServiceVisible = UiVisible;
                uiPageServiceDefaultValue = UiDefaultValue;
            }

            if (UiName == "ServiceRegDr")
            {
                uiServiceRegDrCaption = UiCaption;
                uiServiceRegDrRequired = UiRequired;
                uiServiceRegDrVisible = UiVisible;
                uiRegDrDefaultValue = UiDefaultValue;
            }

            if (UiName == "ServiceRegPersID")
            {
                uiServiceRegPersIDCaption = UiCaption;
                uiServiceRegPersIDRequired = UiRequired;
                uiServiceRegPersIDVisible = UiVisible;
            }


            if (UiName == "ServiceRegPersID2")
            {
                uiServiceRegPersID2Caption = UiCaption;
                uiServiceRegPersID2Required = UiRequired;
                uiServiceRegPersID2Visible = UiVisible;
            }


            if (UiName == "ServiceRegIsOIC")
            {
                uiServiceRegIsOICCaption = UiCaption;
                uiServiceRegIsOICRequired = UiRequired;
                uiServiceRegIsOICVisible = UiVisible;
            }
        }
    }

    #endregion

    #region Validation

    protected string CaptionPageDateCss,
        CaptionPageDate2Css,
        CaptionPageDate3Css,
        CaptionPageTechCss,
        CaptionRegDrCss,
        CaptionPageDrTechAssistCss,
        CaptionPageIsEmergCss,
        CaptionServiceRegDrCss,
        CaptionServiceRegPersIDCss,
        CaptionServiceRegPersID2Css,
        CaptionServiceRegIsOICCss,
        CaptionServiceCss;

    protected bool CheckValidation()
    {
        var isValid = true;

        CaptionPageDateCss = "";
        CaptionPageDate2Css = "";
        CaptionPageDate3Css = "";
        CaptionPageTechCss = "";
        CaptionRegDrCss = "";
        CaptionPageDrTechAssistCss = "";
        CaptionPageIsEmergCss = "";
        CaptionServiceRegDrCss = "";
        CaptionServiceRegPersIDCss = "";
        CaptionServiceRegPersID2Css = "";
        CaptionServiceRegIsOICCss = "";
        CaptionServiceCss = "";

        if (!_IsDrug)
        {
            if (uiServiceRegDrRequired && _dr.DrID == 0)
            {
                CaptionRegDrCss = _appHtml.ClassChange(CaptionRegDrCss, _ClassCaptionError, true);
                isValid = false;
            }

            if (uiServiceRegPersIDRequired && _personnel.PersID == 0)
            {
                CaptionServiceRegPersIDCss = _appHtml.ClassChange(CaptionServiceRegPersIDCss, _ClassCaptionError, true);
                isValid = false;
            }
        }

        if (_selService.ServiceCode == 0)
        {
            CaptionServiceCss = _appHtml.ClassChange(CaptionServiceCss, _ClassCaptionError, true);
            isValid = false;
        }

        return isValid;
    }

    #endregion
}