using System.Data;
using API.APP;
using API.APP.HTML;
using APP;
using BLL;
using BLL.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using UI.APK;
using ADR = BLL.ADR;
using Dep = BLL.Dep;
using Insurance = BLL.Insurance;
using List = BLL.List;

namespace UI.Components.Pages.Sch;

public partial class Sch : ComponentBase
{
    protected HTML _appHtml = new();
    protected MaskValid _appMaskValid = new();
    protected ADR _bllADR = new();
    protected Dep _bllDep = new();
    protected BLL.Dr _bllDr = new();
    protected BLL.Enc _bllEnc = new();
    protected Insurance _bllInsurance = new();
    protected List _bllList = new();
    protected Reflection _bllReflection = new();

    protected BLL.Sch _bllSch = new();

    protected bool _buttonSchSaveClick;
    protected int _CountEnc;
    protected int _CountIsSelected;

    protected string _Date1, _Date2;
    protected BLL.Models.Dep _dep = new();
    protected List<BLL.Models.Dep> _DepList = new();
    protected BLL.Models.Dep _depSchSearch = new();

    protected BLL.Models.Dr _dr = new();
    protected List<BLL.Models.Dr> _DrList = new();
    protected BLL.Models.Dr _drSchSearch = new();

    protected DataTable _dtDep;
    protected int _FuncType;
    protected bool _IsConfirm;
    protected bool _IsSchCopy;
    protected bool _IsSchCut;
    protected List<BLL.Models.Sch> _IsSelectedList = new();
    protected bool _IsShowSchToolbar;
    protected string _Name, _Family, _NationalCode, _Mobile;
    protected bool _PopupSchDataVisible;
    protected bool _PopupSchSearchVisible;
    protected int _RecNo;
    protected BLL.Models.Sch _sch = new();
    protected SchDef _schDef = new();
    protected int _SchDefID;
    protected List<SchDef> _SchDefList = new();
    protected int _SchID;
    protected List<BLL.Models.Sch> _SchList = new();
    protected string _SchListTitle = "نوبت ";
    protected string _SchSearchDate1, _SchSearchDate2;
    protected int _SelectedEncID;
    protected List<BLL.Models.ADR> AdrBirthAreaList = new();
    protected List<BLL.Models.ADR> AdrChiefComplaintList = new();
    protected List<BLL.Models.ADR> AdrCityList = new();
    protected List<BLL.Models.ADR> AdrCountryList = new();
    protected List<BLL.Models.ADR> AdrEncUnderlyingDiseaseList = new();

    protected List<BLL.Models.ADR> AdrGenderList = new();
    protected List<BLL.Models.ADR> AdrRefDRList = new();
    protected List<BLL.Models.ADR> AdrReligionList = new();
    protected List<BLL.Models.ADR> AdrServiceList = new();
    protected BLL.Models.Enc enc = new();
    protected List<BLL.Models.Enc> EncList = new();
    protected string errorLClassLabel = "badge bg-danger";
    protected List<BLL.Models.Insurance> InsuranceList = new();
    private DateTimeOffset? MyVal;
    protected string PageTitle = "/ وقت دهی";
    private string parameter = "true";
    protected bool PopupPatientSearchVisible;

    protected string _PopupBodyMassage { get; set; }
    protected string _PopupHeaderText { get; set; }
    protected string _ButtonText1 { get; set; }
    protected string _ButtonText2 { get; set; }
    protected bool _PopupDialogVisible { get; set; }
    protected bool _IsWarningMessage { get; set; }


    protected bool _PopupResult { get; set; }
    protected bool _IsSelectAll { get; set; }
    protected bool _IsCancelShow { get; set; }
    protected bool IsOpen { get; set; } = false;

    protected override void OnInitialized()
    {
        FormSetting();

        SDate appSDate = new();
        _Date1 = appSDate.ShamsiDate();
        _Date2 = appSDate.AddDate(30);

        _DrList = _bllDr.GetDrList(null);
        _DepList = _bllDep.GetDepList(null);

        _dep = _DepList.Where(dep => dep.DepID == _AppDataState.DS.DepID).FirstOrDefault();

        SchDefSearch();

        AdrGenderList = _bllADR.GetAdrList("Gender", null);
        AdrCountryList = _bllADR.GetAdrList("Country", null);
        AdrReligionList = _bllADR.GetAdrList("Religion", null);
        AdrCityList = _bllADR.GetAdrList("City", null);
        AdrServiceList = _bllADR.GetAdrList("EncService", null);
        AdrChiefComplaintList = _bllADR.GetAdrList("ChiefComplaint", null);
        AdrEncUnderlyingDiseaseList = _bllADR.GetAdrList("UnderlyingDisease", null);
        InsuranceList = _bllInsurance.GetInsuranceList(null);
    }

    protected void NaionalCode_OnKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter") PatientSearchByNationalCode();
    }

    protected void PatientSearchByNationalCode()
    {
        if (!IsValidNationalCode())
            return;

        var nationalCode = _sch.NationalCode;
        enc = new BLL.Models.Enc();

        enc.CRUD = 1;
        enc.NationalCode = nationalCode;

        EncList = _bllEnc.PatientList(enc);


        var firstOrDefault = EncList.FirstOrDefault();
        if (firstOrDefault != null) SelectEnc(firstOrDefault.LastEncID);
    }

    protected bool IsValidNationalCode()
    {
        var isValid = true;
        RequiredErrorNationalCode = "";

        if (string.IsNullOrEmpty(_sch.NationalCode) ||
            !_appMaskValid.NationalCodeCValidate(_sch.NationalCode))
            isValid = false;


        if (!isValid)
            RequiredErrorNationalCode = errorLClassLabel;

        return isValid;
    }

    protected void FatherName_OnKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter")
            PatientSearchByName();
    }

    protected void PatientSearchByName()
    {
        var firstName = _sch.FirstName;
        var lastName = _sch.LastName;
        var fatherName = _sch.FatherName;

        enc = new BLL.Models.Enc();
        enc.CRUD = 1;
        enc.FirstName = firstName;
        enc.LastName = lastName;
        enc.FatherName = fatherName;

        EncList = _bllEnc.PatientList(enc);

        if (EncList.Count > 0)
        {
            PopupPatientSearchVisible = true;
            _SelectedEncID = 0;
        }
    }

    protected void PatientSearchPopupClose()
    {
        PopupPatientSearchVisible = false;
        SelectEnc(_SelectedEncID);
    }

    protected void SelectEnc(int EncID)
    {
        if (EncID == 0)
            return;

        enc = new BLL.Models.Enc();

        enc.CRUD = 1;
        enc.EncID = EncID;
        enc = _bllEnc.EncCRUD(enc);

        _bllReflection.CopyProperties(enc, _sch);
    }

    protected void PopupPatientSearchClosed()
    {
        var a = 1;
    }


    protected void CheckedIsSelectedAllChanged(bool value)
    {
        _IsSelectAll = value;
        foreach (var sch in _SchList.Where(r => r.SchID != 0 && r.EncID == 0 && r.RecNo > 0)) sch.IsSelected = value;
    }

    protected void CheckedChanged(bool value, int sId, int recNo)
    {
        _SchID = sId;
        if (_SchID == 0)
            foreach (var sch in _SchList.Where(r => r.RecNo == recNo))
            {
                sch.IsSelected = value;
                _RecNo = sch.RecNo;
            }
        else
            foreach (var sch in _SchList.Where(r => r.SchID == _SchID && r.SchID != 0))
                sch.IsSelected = value;
    }

    protected void CheckedCancelShow(bool value)
    {
        if (_SchList.Count == 0) return;
        _IsCancelShow = value;
        SchListLoad(_SchDefID, value);
    }

    protected void SchDefSearch()
    {
        _schDef = new SchDef();

        _schDef.CRUD = 1;
        _schDef.FuncType = 1;

        _schDef.DepID = _dep.DepID;
        _schDef.DrID = _dr.DrID;

        _SchDefList = _bllSch.SchDefLoad(_schDef, _Date1, _Date2);
        _SchList = new List<BLL.Models.Sch>();
        _SchListTitle = "نوبت ";
        _IsSelectAll = false;
        _IsCancelShow = false;
        _IsShowSchToolbar = false;
    }

    private void SchListLoad(int sdId, bool ShowCancel)
    {
        _IsShowSchToolbar = true;
        _SchDefID = sdId;
        _SchList = _bllSch.SchLoad(1, _SchDefID);

        if (!ShowCancel)
            _SchList = _SchList.Where(Sch => Sch.RecNo > 0).ToList();

        foreach (var sch in _SchList) sch.IsSelected = false;

        _schDef = _SchDefList.Find(schDef => schDef.SchDefID == _SchDefID);

        _SchListTitle = "نوبت ";
        if (_SchDefList.Count == 0) return;
        _SchListTitle = _SchListTitle + _schDef.Date + _schDef.WeekDayName + " / " + _schDef.DepName + " / " +
                        _schDef.DrName;

        List<BLL.Models.ADR> AdrRefDRList = new();
    }

    protected void DoSchDel()
    {
        _FuncType = 1;
        if (_SchList.Count == 0) return;

        _CountEnc = 0;
        _CountIsSelected = 0;

        _CountEnc = _SchList.Where(r => r.IsSelected && r.EncID > 0).Count();
        _CountIsSelected = _SchList.Where(r => r.IsSelected && r.EncID == 0).Count();

        _PopupBodyMassage = "";
        if (_CountEnc > 0) _PopupBodyMassage = "تعداد" + " " + _CountEnc + " " + " نوبت دارای پذیرش می باشد" + "  ";

        if (_CountIsSelected > 0) _PopupBodyMassage += "تعداد" + " " + _CountIsSelected + " " + "نوبت حذف گردد؟";

        _PopupHeaderText = "حذف نوبت";
        _ButtonText1 = "تائید";
        _ButtonText2 = "انصراف";
        _IsWarningMessage = false;

        _PopupDialogVisible = true;
    }

    protected void SchDel()
    {
        foreach (var sch in _SchList.Where(r => r.IsSelected && r.EncID == 0)) sch.CRUD = 4;

        SchListSave();
    }

    protected void SchListSave()
    {
        foreach (var sch in _SchList.Where(r => r.CRUD != 1)) _bllSch.SchListSave(sch);

        SchDefSearch();
        SchListLoad(_SchDefID, false);
    }

    private void DoSchConfirm()
    {
        _FuncType = 2;
        _IsConfirm = true;

        if (_SchList.Count == 0)
            return;

        _CountIsSelected = _SchList.Where(r => r.IsSelected && r.EncID == 0).Count();

        if (_CountIsSelected == 1) _PopupBodyMassage = "نوبت" + " " + _sch.FullName + " " + "تائید گردد؟";

        if (_CountIsSelected > 1) _PopupBodyMassage = "تعداد" + " " + _CountIsSelected + " " + "نوبت تائید گردد؟";

        _PopupHeaderText = "تائید نوبت";
        _ButtonText1 = "تائید";
        _ButtonText2 = "انصراف";
        _IsWarningMessage = false;

        _PopupDialogVisible = true;
    }

    private void DoSchUnConfirm()
    {
        _FuncType = 2;
        _IsConfirm = false;

        if (_SchList.Count == 0)
            return;

        _CountIsSelected = _SchList.Where(r => r.IsSelected && r.EncID == 0).Count();

        if (_CountIsSelected == 1) _PopupBodyMassage = "نوبت" + " " + _sch.FullName + " " + "بازگشت از تائید گردد؟";

        if (_CountIsSelected > 1) _PopupBodyMassage = "تعداد" + " " + _CountIsSelected + " " + "نوبت بازگشت از تائید؟";

        _PopupHeaderText = "بازگشت از تائید";
        _ButtonText1 = "تائید";
        _ButtonText2 = "انصراف";
        _IsWarningMessage = false;

        _PopupDialogVisible = true;
    }

    protected void SchConfirm()
    {
        _CountIsSelected = _SchList.Where(r => r.IsSelected && r.EncID == 0).Count();
        if (_CountIsSelected == 0)
            return;

        foreach (var sch in _SchList.Where(r => r.IsSelected && r.EncID == 0))
        {
            sch.IsConfirm = _IsConfirm;
            _bllSch.SchConfirm(-1, sch, 2);
        }

        SchDefSearch();
        SchListLoad(_SchDefID, false);
    }


    protected void DoSchCancel()
    {
        _FuncType = 3;

        if (_SchList.Count == 0)
            return;

        _CountIsSelected = _SchList.Where(r => r.IsSelected && r.EncID == 0 && !r.IsConfirm)
            .Count();

        if (_CountIsSelected == 1) _PopupBodyMassage = "نوبت" + " " + _sch.FullName + " " + "کنسل گردد؟";

        if (_CountIsSelected > 1) _PopupBodyMassage = "تعداد" + " " + _CountIsSelected + " " + "نوبت کنسل گردد؟";

        _PopupHeaderText = "کنسل نوبت";
        _ButtonText1 = "تائید";
        _ButtonText2 = "انصراف";
        _IsWarningMessage = false;
        _PopupDialogVisible = true;
    }

    protected void SchCancel()
    {
        _CountIsSelected = _SchList.Where(r => r.IsSelected && r.EncID == 0 && !r.IsConfirm)
            .Count();
        if (_CountIsSelected == 0)
            return;

        foreach (var sch in _SchList.Where(r => r.IsSelected && r.EncID == 0 && !r.IsConfirm))
        {
            sch.IsCancel = true;
            _bllSch.SchCancel(-1, sch);
        }

        SchDefSearch();
        SchListLoad(_SchDefID, false);
    }

    protected void DoSchCut()
    {
        if (_SchList.Count == 0 && _IsSelectAll)
            return;
        _CountIsSelected = _SchList.Where(r => r.IsSelected && r.EncID == 0 && !r.IsConfirm)
            .Count();
        _IsSelectedList = _SchList.Where(r => r.IsSelected && r.EncID == 0 && !r.IsConfirm)
            .ToList();

        _IsSchCut = true;
        _IsSchCopy = false;
    }

    protected void DoSchCopy()
    {
        if (_SchList.Count == 0 && _IsSelectAll)
            return;
        _CountIsSelected = _SchList.Where(r => r.IsSelected).Count();
        _IsSelectedList = _SchList.Where(r => r.IsSelected).ToList();

        _IsSchCut = false;
        _IsSchCopy = true;
    }

    protected void DoSchPaste()
    {
        if (_SchID > 0) return;

        foreach (var sch in _IsSelectedList.Where(r => r.IsSelected))
            _bllSch.SchRecPaste(-1, sch, _SchDefID, _RecNo, _IsSchCut, _IsSchCopy);

        _IsSchCut = false;
        _IsSchCopy = false;

        SchDefSearch();
        SchListLoad(_SchDefID, false);
    }

    private void PopupClosed()
    {
        _PopupDialogVisible = false;

        if (!_PopupResult)
            return;

        switch (_FuncType)
        {
            case 1:
                SchDel();
                break;

            case 2:
                SchConfirm();
                break;

            case 3:
                SchCancel();
                break;
        }
    }

    protected void DoSchSearch()
    {
        _depSchSearch.DepID = 0;
        _drSchSearch.DrID = 0;
        _SchSearchDate1 = string.Empty;
        _SchSearchDate2 = string.Empty;
        _Name = string.Empty;
        _Family = string.Empty;
        _Mobile = string.Empty;
        _NationalCode = string.Empty;

        _PopupSchSearchVisible = true;
    }

    protected void SchSearch(bool IsSearch)
    {
        if (IsSearch)
        {
            _schDef = new SchDef();
            _SchList = new List<BLL.Models.Sch>();
            _SchListTitle = "نوبت ";
            _IsSelectAll = false;
            _IsCancelShow = false;

            _SchList = _bllSch.SchSearch(5, _SchSearchDate1, _SchSearchDate2, _drSchSearch.DrID,
                _depSchSearch.DepID, _NationalCode, _Mobile, _Name, _Family);
            _IsShowSchToolbar = true;
        }

        _PopupSchSearchVisible = false;
    }

    protected void DoSch(BLL.Models.Sch sch)
    {
        _sch = sch;

        //_schOld = (BLL.Models.Sch) _sch.Clone();

        _dep.DepID = sch.DepID;

        if (_sch.SchID == 0)
            AdrRefDRList = new List<BLL.Models.ADR>();
        else
            AdrRefDRList = _bllList.ListLoad("SamanHIS", "*", "Adr", "ADID = 53 AND ID = " + _sch.RefDrID, "Name",
                null);

        _PopupSchDataVisible = true;
    }

    protected void DoSave()
    {
        if (!CheckValidation()) return;

        _sch.CRUD = 0;

        if (_sch.SchID > 0) _sch.CRUD = 2;

        _bllSch.SchSave(_sch, _AppDataState.Oper.OperPersID);

        SchListLoad(_SchDefID, false);
        _PopupSchDataVisible = false;

        _buttonSchSaveClick = true;
    }

    protected void DoCancel()
    {
        _buttonSchSaveClick = false;
        _PopupSchDataVisible = false;
    }

    protected void PopupSchClosed()
    {
        if (_buttonSchSaveClick)
            return;

        _buttonSchSaveClick = false;
        ;
        SchListLoad(_SchDefID, false);
    }

    protected void AdrRefTextChanged(ChangeEventArgs e)
    {
        var search = e.Value.ToString();

        if (search.Length >= 3)
            AdrRefDRList = _bllList.ListLoad("SamanHIS", "*", "Adr", "ADID = 53", "Name", search);
        else
            AdrRefDRList = new List<BLL.Models.ADR>();
    }

    protected void DoEnc(BLL.Models.Sch sch)
    {
        if (sch.SchID == 0) return;

        if (!sch.IsConfirm)
        {
            _PopupBodyMassage = "وقت تائید نشده است";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;

            return;
        }

        if (sch.EncID > 0)
        {
            _PopupBodyMassage = sch.FullName + " " + "دارای پذیرش است";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;

            return;
        }

        _AppDataState.EncState.Sch = sch;
        UriHelper.NavigateTo("./Enc");
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion

    #region Validation

    protected string RequiredErrorNationalCode,
        RequiredErrorFirstName,
        RequiredErrorLastName,
        RequiredErrorFatherName,
        RequiredErrorGender,
        RequiredErrorMarital,
        RequiredErrorCountry,
        RequiredErrorBirthDate,
        RequiredErrorIDCardNumber,
        RequiredErrorBirthArea,
        RequiredErrorEducationLevel,
        RequiredErrorPassportID,
        RequiredErrorReligion,
        RequiredErrorJob,
        RequiredErrorMobile,
        RequiredErrorCity,
        RequiredErrorStreet,
        RequiredErrorTel,
        RequiredErrorCompanionAddress,
        RequiredErrorCompanionTel,
        RequiredErrorCompanionFullName,
        RequiredErrorEmail,
        RequiredErrorEncDep,
        RequiredErrorEncService,
        RequiredErrorEncDr,
        RequiredErrorEncChiefComplaint,
        RequiredErrorEncUnderlyingDisease,
        RequiredErrorRefDrID,
        RequiredErrorDescription,
        RequiredErrorInsurance,
        RequiredErrorInsuranceNumber,
        RequiredErrorInsurancePageNumber,
        RequiredErrorInsuranceExpireDate,
        RequiredErrorPresDate,
        RequiredErrorInsurance2,
        RequiredErrorInsuranceNumber2;

    protected bool CheckValidation()
    {
        var isValid = true;

        RequiredErrorNationalCode = "";
        RequiredErrorFirstName = "";
        RequiredErrorLastName = "";
        RequiredErrorFatherName = "";
        RequiredErrorGender = "";
        RequiredErrorMarital = "";
        RequiredErrorCountry = "";
        RequiredErrorBirthDate = "";
        RequiredErrorIDCardNumber = "";
        RequiredErrorBirthArea = "";
        RequiredErrorEducationLevel = "";
        RequiredErrorPassportID = "";
        RequiredErrorReligion = "";
        RequiredErrorJob = "";
        RequiredErrorMobile = "";
        RequiredErrorCity = "";
        RequiredErrorStreet = "";
        RequiredErrorTel = "";
        RequiredErrorCompanionAddress = "";
        RequiredErrorCompanionTel = "";
        RequiredErrorCompanionFullName = "";
        RequiredErrorEmail = "";
        RequiredErrorEncDep = "";
        RequiredErrorEncService = "";
        RequiredErrorEncDr = "";
        RequiredErrorEncChiefComplaint = "";
        RequiredErrorEncUnderlyingDisease = "";
        RequiredErrorRefDrID = "";
        RequiredErrorDescription = "";
        RequiredErrorInsurance = "";
        RequiredErrorInsuranceNumber = "";
        RequiredErrorInsurancePageNumber = "";
        RequiredErrorInsuranceExpireDate = "";
        RequiredErrorPresDate = "";
        RequiredErrorInsurance2 = "";
        RequiredErrorInsuranceNumber2 = "";


        if ((uiNationalCodeRequired || _sch.Country == 1) && string.IsNullOrEmpty(_sch.NationalCode))
        {
            RequiredErrorNationalCode = errorLClassLabel;
            isValid = false;
        }

        if (uiNationalCodeRequired && !IsValidNationalCode())
        {
            RequiredErrorNationalCode = errorLClassLabel;
            isValid = false;
        }

        if (uiFirstNameRequired && string.IsNullOrEmpty(_sch.FirstName))
        {
            RequiredErrorFirstName = errorLClassLabel;
            isValid = false;
        }

        if (uiLastNameRequired && string.IsNullOrEmpty(_sch.LastName))
        {
            RequiredErrorLastName = errorLClassLabel;
            isValid = false;
        }

        if (uiFatherNameRequired && string.IsNullOrEmpty(_sch.FatherName))
        {
            RequiredErrorFatherName = errorLClassLabel;
            isValid = false;
        }

        if (uiGenderRequired && _sch.Gender == 0)
        {
            RequiredErrorGender = errorLClassLabel;
            isValid = false;
        }

        if (uiCountryRequired && _sch.Country == 0)
        {
            RequiredErrorCountry = errorLClassLabel;
            isValid = false;
        }

        if (uiCityRequired && _sch.City == 0)
        {
            RequiredErrorCity = errorLClassLabel;
            isValid = false;
        }

        if (uiTelRequired && string.IsNullOrEmpty(_sch.Tel))
        {
            RequiredErrorTel = errorLClassLabel;
            isValid = false;
        }

        if (uiEncDepRequired && _sch.DepID == 0)
        {
            RequiredErrorEncDep = errorLClassLabel;
            isValid = false;
        }

        if (uiEncServiceRequired && _sch.EncService == 0)
        {
            RequiredErrorEncService = errorLClassLabel;
            isValid = false;
        }

        if (uiEncDrRequired && _sch.DrID == 0)
        {
            RequiredErrorEncDr = errorLClassLabel;
            isValid = false;
        }

        if (uiEncChiefComplaintRequired && _sch.ChiefComplaint == 0)
        {
            RequiredErrorEncChiefComplaint = errorLClassLabel;
            isValid = false;
        }

        if (uiEncUnderlyingDiseaseRequired && enc.UnderlyingDisease == 0)
        {
            RequiredErrorEncUnderlyingDisease = errorLClassLabel;
            isValid = false;
        }

        if (uiEncRefDrIDRequired && _sch.RefDrID == 0)
        {
            RequiredErrorRefDrID = errorLClassLabel;
            isValid = false;
        }

        if (uiInsuranceRequired && _sch.Insurance == 0)
        {
            RequiredErrorInsurance = errorLClassLabel;
            isValid = false;
        }

        if ((uiMobileRequired && string.IsNullOrEmpty(_sch.Mobile)) ||
            !_appMaskValid.MobileValidate(_sch.Mobile))
        {
            RequiredErrorMobile = errorLClassLabel;
            isValid = false;
        }

        return isValid;
    }

    #endregion

    #region FormSetting

    private readonly int _FormID = 3;
    private readonly BLL.FormSetting _bllFormSetting = new();
    private DataTable _dtFormSetting = new();

    protected string uiProfileTitle,
        uiNationalCodeCaption,
        uiFirstNameCaption,
        uiLastNameCaption,
        uiFatherNameCaption,
        uiGenderCaption,
        uiMaritalStatusCaption,
        uiCountryCaption,
        uiBirthDateCaption,
        uiAgeCaption,
        uiBirthAreaCaption,
        uiIDCardNumberCaption,
        uiEducationLevelCaption,
        uiPassportIDCaption,
        uiReligionCaption,
        uiJobCaption,
        uiContactTitleCaption,
        uiMobileCaption,
        uiCityCaption,
        uiStreetCaption,
        uiTelCaption,
        uiCompanionAddressCaption,
        uiCompanionTelCaption,
        uiCompanionFullNameCaption,
        uiEmailCaption,
        uiEncReferralTitleCaption,
        uiEncDepCaption,
        uiEncServiceCaption,
        uiEncDrCaption,
        uiEncChiefComplaintCaption,
        uiEncUnderlyingDiseaseCaption,
        uiEncIsEmergCaption,
        uiEncRefDrIDCaption,
        uiDescriptionCaption,
        uiInsuranceTitleCaption,
        uiInsuranceCaption,
        uiInsuranceNumberCaption,
        uiInsurancePageNumberCaption,
        uiInsuranceExpireDateCaption,
        uiPresDateCaption,
        uiInsurance2Caption,
        uiInsuranceNumber2Caption,
        uiWeightCaption,
        uiHeightCaption,
        uiSchDrugDoseCaption,
        uiSpecialDiseaseCaption,
        uiSchAnesCaption;

    protected bool uiNationalCodeRequired,
        uiFirstNameRequired,
        uiLastNameRequired,
        uiFatherNameRequired,
        uiGenderRequired,
        uiMaritalStatusRequired,
        uiCountryRequired,
        uiBirthDateRequired,
        uiAgeRequired,
        uiBirthAreaRequired,
        uiIDCardNumberRequired,
        uiEducationLevelRequired,
        uiPassportIDRequired,
        uiReligionRequired,
        uiJobRequired,
        uiContactTitleRequired,
        uiMobileRequired,
        uiCityRequired,
        uiStreetRequired,
        uiTelRequired,
        uiCompanionAddressRequired,
        uiCompanionTelRequired,
        uiCompanionFullNameRequired,
        uiEmailRequired,
        uiEncReferralTitleRequired,
        uiEncDepRequired,
        uiEncServiceRequired,
        uiEncDrRequired,
        uiEncChiefComplaintRequired,
        uiEncUnderlyingDiseaseRequired,
        uiEncIsEmergRequired,
        uiEncRefDrIDRequired,
        uiDescriptionRequired,
        uiInsuranceTitleRequired,
        uiInsuranceRequired,
        uiInsuranceNumberRequired,
        uiInsurancePageNumberRequired,
        uiInsuranceExpireDateRequired,
        uiPresDateRequired,
        uiInsurance2Required,
        uiInsuranceNumber2Required,
        uiWeightRequired,
        uiHeightRequired,
        uiSchDrugDoseRequired,
        uiSpecialDiseaseRequired,
        uiSchAnesRequired;

    protected bool uiNationalCodeVisible,
        uiFirstNameVisible,
        uiLastNameVisible,
        uiFatherNameVisible,
        uiGenderVisible,
        uiMaritalStatusVisible,
        uiCountryVisible,
        uiBirthDateVisible,
        uiAgeVisible,
        uiBirthAreaVisible,
        uiIDCardNumberVisible,
        uiEducationLevelVisible,
        uiPassportIDVisible,
        uiReligionVisible,
        uiJobVisible,
        uiContactTitleVisible,
        uiMobileVisible,
        uiCityVisible,
        uiStreetVisible,
        uiTelVisible,
        uiCompanionAddressVisible,
        uiCompanionTelVisible,
        uiCompanionFullNameVisible,
        uiEmailVisible,
        uiEncReferralTitleVisible,
        uiEncDepVisible,
        uiEncServiceVisible,
        uiEncDrVisible,
        uiEncChiefComplaintVisible,
        uiEncUnderlyingDiseaseVisible,
        uiEncIsEmergVisible,
        uiEncRefDrIDVisible,
        uiDescriptionVisible,
        uiInsuranceTitleVisible,
        uiInsuranceVisible,
        uiInsuranceNumberVisible,
        uiInsurancePageNumberVisible,
        uiInsuranceExpireDateVisible,
        uiPresDateVisible,
        uiInsurance2Visible,
        uiInsuranceNumber2Visible,
        uiWeightVisible,
        uiHeightVisible,
        uiSchDrugDoseVisible,
        uiSpecialDiseaseVisible,
        uiSchAnesVisible;

    private void FormSetting()
    {
        _dtFormSetting = _bllFormSetting.FormSettingLoad(_FormID);
        FormSettingUI();
    }

    private void FormSettingUI()
    {
        string UiName, UiCaption, UiTypePrefix;
        int UiType = 0, FormSubID = 0, UiRecNo = 0;
        bool UiRequired, UiVisible;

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

            if (UiName == "PatientProfileTitle") uiProfileTitle = UiCaption;

            if (UiName == "NationalCode")
            {
                uiNationalCodeCaption = UiCaption;
                uiNationalCodeRequired = UiRequired;
                uiNationalCodeVisible = UiVisible;
            }

            if (UiName == "FirstName")
            {
                uiFirstNameCaption = UiCaption;
                uiFirstNameRequired = UiRequired;
                uiFirstNameVisible = UiVisible;
            }

            if (UiName == "LastName")
            {
                uiLastNameCaption = UiCaption;
                uiLastNameRequired = UiRequired;
                uiLastNameVisible = UiVisible;
            }

            if (UiName == "FatherName")
            {
                uiFatherNameCaption = UiCaption;
                uiFatherNameRequired = UiRequired;
                uiFatherNameVisible = UiVisible;
            }

            if (UiName == "Gender")
            {
                uiGenderCaption = UiCaption;
                uiGenderRequired = UiRequired;
                uiGenderVisible = UiVisible;
            }

            if (UiName == "MaritalStatus")
            {
                uiMaritalStatusCaption = UiCaption;
                uiMaritalStatusRequired = UiRequired;
                uiMaritalStatusVisible = UiVisible;
            }

            if (UiName == "Country")
            {
                uiCountryCaption = UiCaption;
                uiCountryRequired = UiRequired;
                uiCountryVisible = UiVisible;
            }

            if (UiName == "BirthDate")
            {
                uiBirthDateCaption = UiCaption;
                uiBirthDateRequired = UiRequired;
                uiBirthDateVisible = UiVisible;
            }

            if (UiName == "Age")
            {
                uiAgeCaption = UiCaption;
                uiAgeRequired = UiRequired;
                uiAgeVisible = UiVisible;
            }

            if (UiName == "BirthArea")
            {
                uiBirthAreaCaption = UiCaption;
                uiBirthAreaRequired = UiRequired;
                uiBirthAreaVisible = UiVisible;
            }

            if (UiName == "IDCardNumber")
            {
                uiIDCardNumberCaption = UiCaption;
                uiIDCardNumberRequired = UiRequired;
                uiIDCardNumberVisible = UiVisible;
            }

            if (UiName == "EducationLevel")
            {
                uiEducationLevelCaption = UiCaption;
                uiEducationLevelRequired = UiRequired;
                uiEducationLevelVisible = UiVisible;
            }

            if (UiName == "PassportID")
            {
                uiPassportIDCaption = UiCaption;
                uiPassportIDRequired = UiRequired;
                uiPassportIDVisible = UiVisible;
            }

            if (UiName == "Religion")
            {
                uiReligionCaption = UiCaption;
                uiReligionRequired = UiRequired;
                uiReligionVisible = UiVisible;
            }

            if (UiName == "Job")
            {
                uiJobCaption = UiCaption;
                uiJobRequired = UiRequired;
                uiJobVisible = UiVisible;
            }

            if (UiName == "ContactTitle")
            {
                uiContactTitleCaption = UiCaption;
                uiContactTitleRequired = UiRequired;
                uiContactTitleVisible = UiVisible;
            }

            if (UiName == "Mobile")
            {
                uiMobileCaption = UiCaption;
                uiMobileRequired = UiRequired;
                uiMobileVisible = UiVisible;
            }

            if (UiName == "City")
            {
                uiCityCaption = UiCaption;
                uiCityRequired = UiRequired;
                uiCityVisible = UiVisible;
            }

            if (UiName == "Street")
            {
                uiStreetCaption = UiCaption;
                uiStreetRequired = UiRequired;
                uiStreetVisible = UiVisible;
            }

            if (UiName == "Tel")
            {
                uiTelCaption = UiCaption;
                uiTelRequired = UiRequired;
                uiTelVisible = UiVisible;
            }

            if (UiName == "CompanionAddress")
            {
                uiCompanionAddressCaption = UiCaption;
                uiCompanionAddressRequired = UiRequired;
                uiCompanionAddressVisible = UiVisible;
            }

            if (UiName == "CompanionTel")
            {
                uiCompanionTelCaption = UiCaption;
                uiCompanionTelRequired = UiRequired;
                uiCompanionTelVisible = UiVisible;
            }

            if (UiName == "CompanionFullName")
            {
                uiCompanionFullNameCaption = UiCaption;
                uiCompanionFullNameRequired = UiRequired;
                uiCompanionFullNameVisible = UiVisible;
            }

            if (UiName == "Email")
            {
                uiEmailCaption = UiCaption;
                uiEmailRequired = UiRequired;
                uiEmailVisible = UiVisible;
            }

            if (UiName == "EncReferralTitle")
            {
                uiEncReferralTitleCaption = UiCaption;
                uiEncReferralTitleRequired = UiRequired;
                uiEncReferralTitleVisible = UiVisible;
            }

            if (UiName == "EncDep")
            {
                uiEncDepCaption = UiCaption;
                uiEncDepRequired = UiRequired;
                uiEncDepVisible = UiVisible;
            }

            if (UiName == "EncService")
            {
                uiEncServiceCaption = UiCaption;
                uiEncServiceRequired = UiRequired;
                uiEncServiceVisible = UiVisible;
            }

            if (UiName == "EncDr")
            {
                uiEncDrCaption = UiCaption;
                uiEncDrRequired = UiRequired;
                uiEncDrVisible = UiVisible;
            }

            if (UiName == "EncChiefComplaint")
            {
                uiEncChiefComplaintCaption = UiCaption;
                uiEncChiefComplaintRequired = UiRequired;
                uiEncChiefComplaintVisible = UiVisible;
            }

            if (UiName == "UnderlyingDisease")
            {
                uiEncUnderlyingDiseaseCaption = UiCaption;
                uiEncUnderlyingDiseaseRequired = UiRequired;
                uiEncUnderlyingDiseaseVisible = UiVisible;
            }

            if (UiName == "EncIsEmerg")
            {
                uiEncIsEmergCaption = UiCaption;
                uiEncIsEmergRequired = UiRequired;
                uiEncIsEmergVisible = UiVisible;
            }

            if (UiName == "EncRefDrID")
            {
                uiEncRefDrIDCaption = UiCaption;
                uiEncRefDrIDRequired = UiRequired;
                uiEncRefDrIDVisible = UiVisible;
            }

            if (UiName == "Description")
            {
                uiDescriptionCaption = UiCaption;
                uiDescriptionRequired = UiRequired;
                uiDescriptionVisible = UiVisible;
            }

            if (UiName == "InsuranceTitle")
            {
                uiInsuranceTitleCaption = UiCaption;
                uiInsuranceTitleRequired = UiRequired;
                uiInsuranceTitleVisible = UiVisible;
            }

            if (UiName == "Insurance")
            {
                uiInsuranceCaption = UiCaption;
                uiInsuranceRequired = UiRequired;
                uiInsuranceVisible = UiVisible;
            }

            if (UiName == "InsuranceNumber")
            {
                uiInsuranceNumberCaption = UiCaption;
                uiInsuranceNumberRequired = UiRequired;
                uiInsuranceNumberVisible = UiVisible;
            }

            if (UiName == "InsurancePageNumber")
            {
                uiInsurancePageNumberCaption = UiCaption;
                uiInsurancePageNumberRequired = UiRequired;
                uiInsurancePageNumberVisible = UiVisible;
            }

            if (UiName == "InsuranceExpireDate")
            {
                uiInsuranceExpireDateCaption = UiCaption;
                uiInsuranceExpireDateRequired = UiRequired;
                uiInsuranceExpireDateVisible = UiVisible;
            }

            if (UiName == "PresDate")
            {
                uiPresDateCaption = UiCaption;
                uiPresDateRequired = UiRequired;
                uiPresDateVisible = UiVisible;
            }

            if (UiName == "Insurance2")
            {
                uiInsurance2Caption = UiCaption;
                uiInsurance2Required = UiRequired;
                uiInsurance2Visible = UiVisible;
            }

            if (UiName == "InsuranceNumber2")
            {
                uiInsuranceNumber2Caption = UiCaption;
                uiInsuranceNumber2Required = UiRequired;
                uiInsuranceNumber2Visible = UiVisible;
            }

            if (UiName == "Weight")
            {
                uiWeightCaption = UiCaption;
                uiWeightRequired = UiRequired;
                uiWeightVisible = UiVisible;
            }

            if (UiName == "Height")
            {
                uiHeightCaption = UiCaption;
                uiHeightRequired = UiRequired;
                uiHeightVisible = UiVisible;
            }

            if (UiName == "SchDrugDose")
            {
                uiSchDrugDoseCaption = UiCaption;
                uiSchDrugDoseRequired = UiRequired;
                uiSchDrugDoseVisible = UiVisible;
            }

            if (UiName == "SpecialDisease")
            {
                uiSpecialDiseaseCaption = UiCaption;
                uiSpecialDiseaseRequired = UiRequired;
                uiSpecialDiseaseVisible = UiVisible;
            }

            if (UiName == "SchAnes")
            {
                uiSchAnesCaption = UiCaption;
                uiSchAnesRequired = UiRequired;
                uiSchAnesVisible = UiVisible;
            }
        }
    }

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

    #region FormMask

    //protected string KeyBoardEventHandler(KeyboardEventArgs e, Regex regEx)
    //{
    //    string retVal = null;

    //    if (!regEx.IsMatch(e.Key))
    //    {
    //        e.Key = string.Empty;
    //    }
    //    retVal += e.Key;
    //    return retVal;
    //}
    //protected void National_keypress(KeyboardEventArgs e)
    //{
    //    var regex = new Regex(APP.MaskValid.MaskNum);
    //    enc.NationalCode += KeyBoardEventHandler(e, regex);
    //}

    #endregion
}