using System.Data;
using Microsoft.AspNetCore.Components;
using UI.APK;
using UI.Components.Shared.UC.Enc;

namespace UI.Components.Pages.Enc;

public partial class EncCur : IDisposable
{
    protected bool Can(string permissionKey) => _AppDataState.HasPermission(permissionKey);

    #region EncCur

    protected string PageTitle = "/ پروفایل";

    protected EncSidebar? _encSidebar;

    protected BLL.Enc _bllEnc = new();
    private readonly BLL.EncInpatient _bllEncInpatient = new();
    private readonly BLL.InpatientBedSetting _bllInpatientBedSetting = new();
    private readonly BLL.PatientDebtBLL _bllPatientDebt = new();

    protected BLL.Models.Enc enc = new();
    protected BLL.Models.EncInpatient _encInpatient = new();
    protected string _inpWardName = "";
    protected string _inpRoomName = "";
    protected string _inpBedName = "";
    protected string _inpBedClassName = "";
    private int _loadedInpatientEncID;
    protected List<BLL.Models.PatientDebt> _patientDebtList = new();
    protected bool _patientDebtPopupVisible;
    private int _loadedDebtEncID;
    protected bool HasPatientDebt => _patientDebtList.Any(x => x.RemainAmount > 0);

    // خیلی مهم: حالت نمایش EncCur باید فقط از مسیر/واحد جاری تشخیص داده شود، نه از EncCur قبلی داخل State.
    // اگر قبلاً در بستری بوده‌ایم و بعد وارد سرپایی شویم، EncCur قبلی ممکن است EncType=2 داشته باشد
    // و نباید صفحه سرپایی را شبیه بستری کند.
    protected bool IsInpatientContext => _AppDataState.DS.ModID == 1;
    protected bool IsDayCareContext => _AppDataState.DS.ModID == 7;
    private int DesiredEncType => IsInpatientContext ? 2 : (IsDayCareContext ? 1 : 0);

    //[Parameter] public string ReportName { get; set; }

    //bool _PopupShowReport = false;

    protected override void OnInitialized()
    {
        _AppDataState.OnChange += AppStateChanged;
        _AppDataState.EncState.PatientEditMode = false;
        _AppDataState.EncState.EncEditMode = false;

        if (_AppDataState.EncCur.EncID == 0 || _AppDataState.EncCur.EncType != DesiredEncType)
            EncLast();

        LoadInpatientSidebarInfo();
        LoadPatientDebt();
    }

    protected void EncLast()
    {
        EncNavigate(100);
    }

    private void EncNavigate(int FuncType)
    {
        var encIdOld = _AppDataState.EncCur.EncID;

        _AppDataState.EncCur = _bllEnc.EncNavigateByType(encIdOld, FuncType, DesiredEncType);
        _AppDataState.EncCur.ModID = _AppDataState.DS.ModID;
        _AppDataState.EncCur.EncType = DesiredEncType;
        LoadInpatientSidebarInfo();
        LoadPatientDebt();
    }

    private void LoadInpatientSidebarInfo()
    {
        if (!(IsInpatientContext || IsDayCareContext) || _AppDataState.EncCur.EncID <= 0)
        {
            _encInpatient = new BLL.Models.EncInpatient();
            _inpWardName = _inpRoomName = _inpBedName = _inpBedClassName = "";
            _loadedInpatientEncID = 0;
            return;
        }

        if (_loadedInpatientEncID == _AppDataState.EncCur.EncID) return;

        _loadedInpatientEncID = _AppDataState.EncCur.EncID;
        _encInpatient = _bllEncInpatient.Load(_AppDataState.EncCur.EncID);

        try
        {
            var wards = _bllInpatientBedSetting.WardCRUD(new BLL.Models.InpWard { CRUD = 1 });
            var rooms = _bllInpatientBedSetting.RoomCRUD(new BLL.Models.InpRoom { CRUD = 1 });
            var beds = _bllInpatientBedSetting.BedCRUD(new BLL.Models.InpBed { CRUD = 1 });
            var classes = _bllInpatientBedSetting.BedClassCRUD(new BLL.Models.InpBedClass { CRUD = 1 });

            _inpWardName = wards.FirstOrDefault(x => x.WardID == _encInpatient.WardID)?.WardName ?? "";
            _inpRoomName = rooms.FirstOrDefault(x => x.RoomID == _encInpatient.RoomID)?.RoomDisplayName ?? "";
            var bed = beds.FirstOrDefault(x => x.BedID == _encInpatient.BedID);
            _inpBedName = bed?.BedDisplayName ?? "";
            _inpBedClassName = classes.FirstOrDefault(x => x.BedClassID == (bed?.BedClassID ?? _encInpatient.BedClass))?.BedClassName ?? "";
        }
        catch
        {
            _inpWardName = _inpRoomName = _inpBedName = _inpBedClassName = "";
        }
    }

    protected override void OnAfterRender(bool firstRender)
    {
        if ((IsInpatientContext || IsDayCareContext) && _loadedInpatientEncID != _AppDataState.EncCur.EncID)
        {
            LoadInpatientSidebarInfo();
            StateHasChanged();
        }
    }


    private void LoadPatientDebt()
    {
        try
        {
            _loadedDebtEncID = _AppDataState.EncCur.EncID;
            var patientID = _AppDataState.EncCur.PatientID;
            _patientDebtList = patientID > 0 ? _bllPatientDebt.LoadByPatient(patientID) : new List<BLL.Models.PatientDebt>();
        }
        catch
        {
            _loadedDebtEncID = _AppDataState.EncCur.EncID;
            _patientDebtList = new List<BLL.Models.PatientDebt>();
        }
    }

    private void AppStateChanged()
    {
        if (_loadedDebtEncID != _AppDataState.EncCur.EncID)
        {
            LoadPatientDebt();
            _ = InvokeAsync(StateHasChanged);
        }
    }

    protected void ShowPatientDebt()
    {
        LoadPatientDebt();
        if (HasPatientDebt)
            _patientDebtPopupVisible = true;
    }

    protected void DebtEncSelected(int encID)
    {
        if (encID <= 0) return;
        var selected = _bllEnc.EncLoadByID(encID);
        if (selected.EncID <= 0) return;
        _AppDataState.EncCur = selected;
        _AppDataState.DS.ModID = selected.ModID > 0 ? selected.ModID : _AppDataState.DS.ModID;
        _AppDataState.DS.DepID = selected.DepID > 0 ? selected.DepID : _AppDataState.DS.DepID;
        LoadInpatientSidebarInfo();
        LoadPatientDebt();
        StateHasChanged();
    }

    protected void DoPaitentEdit()
    {
        if (_AppDataState.EncCur.EncID == 0) return;
        _AppDataState.EncState.PatientEditMode = true;
        _AppDataState.EncState.EncEditMode = false;

        NavigationManager.NavigateTo("Enc");
    }

    protected void DoEncEdit()
    {
        if (_AppDataState.EncCur.EncID == 0) return;
        _AppDataState.EncState.EncEditMode = true;
        _AppDataState.EncState.PatientEditMode = false;

        NavigationManager.NavigateTo("Enc");
    }

    protected void DoEncPrint()
    {
    }

    protected string _PopupBodyMassage { get; set; }
    protected string _PopupHeaderText { get; set; }
    protected string _ButtonText1 { get; set; }
    protected string _ButtonText2 { get; set; }
    protected bool _PopupDialogVisible { get; set; }
    protected bool _IsWarningMessage { get; set; }
    protected bool _PopupResult { get; set; }

    private DataTable _dtEncFinancial;

    protected void DoEncCancel()
    {
        if (_AppDataState.EncCur.EncStatus == 3 || _AppDataState.EncCur.EncStatus == 4)
        {
            _PopupBodyMassage = _AppDataState.EncCur.FirstName + " " + _AppDataState.EncCur.LastName +
                                "\n  ترخیص گردیده است";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;
            return;
        }

        if (_AppDataState.EncCur.EncStatus == 5)
        {
            _PopupBodyMassage = _AppDataState.EncCur.FirstName + " " + _AppDataState.EncCur.LastName +
                                "\n  کنسل گردیده است";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;
            return;
        }

        _dtEncFinancial = _bllEnc.GetEncFinancialData(_AppDataState.EncCur.EncID);
        var TotalPayAmount = Convert.ToInt64(_dtEncFinancial.Rows[0]["TotalPayAmount"]);
        var TotalDiscountAmount = Convert.ToInt64(_dtEncFinancial.Rows[0]["TotalDiscountAmount"]);
        var PageDrugCount = Convert.ToInt64(_dtEncFinancial.Rows[0]["PageDrugCount"]);


        if (TotalPayAmount > 0)
        {
            _PopupBodyMassage = _AppDataState.EncCur.FirstName + " " + _AppDataState.EncCur.LastName +
                                "\n  دارای پرداختی است لطفا تسویه فرمائید";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;
            return;
        }

        if (TotalDiscountAmount > 0)
        {
            _PopupBodyMassage = _AppDataState.EncCur.FirstName + " " + _AppDataState.EncCur.LastName +
                                "\n  دارای تخفیف است لطفا تسویه فرمائید";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;
            return;
        }

        if (PageDrugCount > 0)
        {
            _PopupBodyMassage = _AppDataState.EncCur.FirstName + " " + _AppDataState.EncCur.LastName +
                                "\n  دارای دارو و لوازم است لطفا حذف نمائید";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;
            return;
        }

        if (TotalDiscountAmount + TotalPayAmount + PageDrugCount > 0) return;

        if (_AppDataState.EncCur.EncStatus < 3)
        {
            _PopupBodyMassage = _AppDataState.EncCur.FirstName + " " + _AppDataState.EncCur.LastName +
                                "\n  کنسل گردد؟";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _ButtonText2 = "انصراف";
            _IsWarningMessage = false;
            _PopupDialogVisible = true;
        }
    }

    private void PopupClosed()
    {
        _PopupDialogVisible = false;

        if (!_PopupResult) return;

        _bllEnc.EncCancelSave(true, _AppDataState.EncCur.EncID, _AppDataState.Oper.OperPersID);
        _encSidebar.EncSearch(0);
    }

    public void Dispose()
    {
        _AppDataState.OnChange -= AppStateChanged;
    }

    #endregion


    #region Inject

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}