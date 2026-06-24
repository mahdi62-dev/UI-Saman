using System.Data;
using System.Text.RegularExpressions;
using API.APP;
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

namespace UI.Components.Pages.Enc;

public partial class Enc : ComponentBase
{
    private readonly MaskValid _appMaskValid = new();
    private readonly ADR _bllADR = new();
    private readonly Dep _bllDep = new();
    private readonly BLL.Dr _bllDr = new();

    private readonly BLL.Enc _bllEnc = new();
    private readonly Insurance _bllInsurance = new();
    private readonly Reflection _bllReflection = new();
    private readonly BLL.Sch _bllSch = new();

    private readonly ConvertNumberEnglish _ConvertNumberEnglish = new();
    protected SDate _appSDate = new();
    protected int _BirthDateDiff;
    private List _bllList = new();
    protected bool _IsSubmitting;

    protected string _PopupBodyMassage, _PopupHeaderText, _PopupButtonText1, _PopupButtonText2;
    protected bool _PopupIsWarningMessage, _PopupDialogVisible, _PopupResult;
    protected int _SelectedEncID;
    protected int _year;
    private List<BLL.Models.ADR> AdrBirthAreaList = new();
    private List<BLL.Models.ADR> AdrCityList = new();
    private List<BLL.Models.ADR> AdrCountryList = new();
    private List<BLL.Models.ADR> AdrEducationLevelList = new();
    private List<BLL.Models.ADR> AdrEncChiefComplaintList = new();
    private List<BLL.Models.ADR> AdrEncServiceList = new();
    private List<BLL.Models.ADR> AdrEncUnderlyingDiseaseList = new();
    private List<BLL.Models.ADR> AdrGenderList = new();
    private List<BLL.Models.ADR> AdrJobList = new();
    private List<BLL.Models.ADR> AdrMaritalList = new();
    private List<BLL.Models.ADR> AdrRecommenderList = new();
    private List<BLL.Models.ADR> AdrRefPRList = new();
    private List<BLL.Models.ADR> AdrReligionList = new();
    protected string curDateTime;


    private BLL.Models.Enc enc = new();
    private List<BLL.Models.Dep> EncDepList = new();
    private List<BLL.Models.Dr> EncDrList = new();
    protected bool EncEdit = true;
    private EncError encError = new();

    private List<BLL.Models.Enc> EncList = new();
    protected string errorLClassLabel = "badge bg-danger";
    private List<BLL.Models.Insurance> Insurance2List = new();
    private List<BLL.Models.Insurance> InsuranceList = new();
    protected string PageTitle = "/ پذیرش بیمار";

    protected bool PatientEdit = true;

    protected bool PopupPatientSearchVisible;
    protected bool ShowAdrPopup { get; set; }

    // ─── فیلدهای اضافه‌شده از WinForm ───
    // قد و وزن + BMI
    // ─── رشته‌های واسط برای int/long fields ───
    // DxMaskedInput فقط string قبول می‌کند
    protected string HeightStr
    {
        get => enc.Height > 0 ? enc.Height.ToString() : "";
        set { if (int.TryParse(value, out var v)) enc.Height = v; }
    }
    protected string WeightStr
    {
        get => enc.Weight > 0 ? enc.Weight.ToString() : "";
        set { if (int.TryParse(value, out var v)) enc.Weight = v; }
    }
    // مبلغ جراح ساده با جداکننده سه‌رقم (مثلاً ۱،۰۰۰،۰۰۰)
    protected string SDrFixAmountStr
    {
        get => enc.SDrFixAmount > 0
            ? enc.SDrFixAmount.ToString("N0")   // N0 = جداکننده هزارگان
            : "";
        set
        {
            // حذف کاما و فاصله قبل از parse
            var clean = value?.Replace(",", "").Replace("،", "").Trim() ?? "";
            if (long.TryParse(clean, out var v))
                enc.SDrFixAmount = v;
            else if (string.IsNullOrEmpty(clean))
                enc.SDrFixAmount = 0;
        }
    }

    // ─── BMI محاسبه‌شده ───
    protected double BmiValue => enc.Height > 0
        ? Math.Round(enc.Weight / Math.Pow(enc.Height / 100.0, 2), 1)
        : 0;

    protected string BmiText => BmiValue switch
    {
        0      => "",
        < 18.5 => "کمبود وزن",
        < 25   => "نرمال",
        < 30   => "اضافه وزن",
        < 35   => "چاقی کلاس ۱",
        < 40   => "چاقی کلاس ۲",
        _      => "چاقی کلاس ۳"
    };

    protected string BmiCssClass => BmiValue switch
    {
        0      => "",
        < 18.5 => "text-secondary",
        < 25   => "text-success",
        < 30   => "text-warning",
        _      => "text-danger"
    };

    // ─── UI متغیرهای فیلدهای جدید ───
    protected bool   uiOprReserveDateVisible  = false;
    protected string uiOprReserveDateCaption  = "تاریخ رزرو اتاق عمل";
    protected bool   uiOprReserveDateRequired = false;

    protected bool   uiSDrFixAmountVisible    = false;
    protected string uiSDrFixAmountCaption    = "مبلغ جراح ساده (ریال)";
    protected bool   uiSDrFixAmountRequired   = false;

    [Parameter]
    public string? param
    {
        set => OnLoad();
    }

    protected override void OnInitialized()
    {
        curDateTime = _appSDate.ShamsiDate();

        FormSetting();

        AdrGenderList = _bllADR.GetAdrListSP("Gender");
        AdrMaritalList = _bllADR.GetAdrListSP("MaritalStatus");
        AdrCountryList = _bllADR.GetAdrListSP("Country");
        AdrBirthAreaList = _bllADR.GetAdrListSP("City");
        AdrEducationLevelList = _bllADR.GetAdrListSP("EducationLevel");
        AdrReligionList = _bllADR.GetAdrListSP("Religion");
        AdrJobList = _bllADR.GetAdrListSP("Job");
        AdrCityList = _bllADR.GetAdrListSpTSQL("SELECT * FROM SamanHIS.dbo.vADRCity");
        AdrRecommenderList = _bllADR.GetAdrListSP("Recommender");
        EncDepList = _bllDep.GetDepList("ModID = " + _AppDataState.DS.ModID);
        AdrEncServiceList = _bllADR.GetAdrListSP("EncService");
        EncDrList = _bllDr.GetDrList(null);
        AdrEncChiefComplaintList = _bllADR.GetAdrListSP("ChiefComplaint");
        AdrEncUnderlyingDiseaseList = _bllADR.GetAdrListSP("UnderlyingDisease");
        InsuranceList = _bllInsurance.GetInsuranceList(null);
        Insurance2List = _bllInsurance.GetInsurance2List(null);
        AdrRefPRList = _bllADR.GetAdrListSP("RefPR");


        OnLoad();
    }

    public void ComboBoxDefaultValue()
    {
        enc.DepID = uiEncDepDefaultValue;
        enc.EncService = uiEncServiceDefaultValue;
        enc.DrID = uiEncDrDefaultValue;
        enc.ChiefComplaint = uiEncChiefComplaintDefaultValue;
        enc.Country = uiEncCountryDefaultValue;
        enc.City = uiEncCityDefaultValue;
        enc.Gender = uiEncGenderDefaultValue;
    }

    public void OnLoad()
    {
        //جدید کردن پذیرش با دکمه تولبار بالا
        NavigationManager.NavigateTo("./Enc");

        if (_AppDataState.EncState.EncEditMode || _AppDataState.EncState.PatientEditMode)
        {
            PatientAndEncLoad();
            return;
        }


        if (!_AppDataState.EncState.EncEditMode && !_AppDataState.EncState.PatientEditMode)
        {
            enc = _AppDataState.EncCur = new BLL.Models.Enc();
            ComboBoxDefaultValue();
        }

        if (_AppDataState.EncState.Sch != null) SchLoad();
    }

    protected void NaionalCode_OnKeyDown(KeyboardEventArgs e)
    {
        ComboBoxDefaultValue();

        if (e.Key == "Enter")
        {
            if (!IsValidNationalCode())
            {
                ComboBoxDefaultValue();
                return;
            }

            PatientSearchByNationalCode();
        }
    }

    protected void NaionalCode_OnFocusOut()
    {
        ComboBoxDefaultValue();

        if (!IsValidNationalCode())
        {
            ComboBoxDefaultValue();
            return;
        }

        PatientSearchByNationalCode();
    }

    protected bool IsValidNationalCode()
    {
        var isValid = true;
        RequiredErrorNationalCode = "";

        if (string.IsNullOrEmpty(enc.NationalCode) ||
            !_appMaskValid.NationalCodeCValidate(enc.NationalCode))
            isValid = false;


        if (!isValid)
            RequiredErrorNationalCode = errorLClassLabel;

        return isValid;
    }

    protected bool IsUniqueNationalCode()
    {
        var isValid = true;

        encError = _bllEnc.EncError(enc, 1000);

        if (encError.ErrorCode > 0)
        {
            _PopupBodyMassage = encError.ErrorMessage;
            _PopupHeaderText = "خطای کد ملی";
            _PopupButtonText1 = "تائید";
            _PopupIsWarningMessage = true;
            _PopupDialogVisible = true;

            isValid = false;
        }

        return isValid;
    }

    private void PopupClosed()
    {
        _PopupDialogVisible = false;
    }

    protected void PatientSearchByNationalCode()
    {
        if (!IsValidNationalCode())
            return;

        var nationalCode = enc.NationalCode;


        enc.CRUD = 1;
        enc.NationalCode = nationalCode;

        EncList = _bllEnc.PatientList(enc);

        var firstOrDefault = EncList.FirstOrDefault();
        if (firstOrDefault != null) SelectEnc(firstOrDefault.LastEncID);
    }

    protected void FatherName_OnKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter")
            PatientSearchByName();
    }

    protected void PatientSearchByName()
    {
        var nationalCode = enc.NationalCode;
        var firstName = enc.FirstName;
        var lastName = enc.LastName;
        var fatherName = enc.FatherName;


        enc.CRUD = 1;
        enc.FirstName = firstName;
        enc.LastName = lastName;
        enc.FatherName = fatherName;

        EncList = _bllEnc.PatientList(enc);

        if (EncList.Count > 0)
        {
            PopupPatientSearchVisible = true;
            _SelectedEncID = 0;

            return;
        }

        enc.NationalCode = nationalCode;
    }


    protected void SelectEnc(int EncID)
    {
        if (EncID == 0)
            return;

        enc = new BLL.Models.Enc();

        enc.CRUD = 1;
        enc.EncID = EncID;
        enc = _bllEnc.EncCRUD(enc);

        //if (_AppDataState.EncState.EncNew)
        //    enc = _AppDataState.EncCur = new BLL.Models.Enc();
    }

    protected void PatientSearchPopupClose()
    {
        PopupPatientSearchVisible = false;
        SelectEnc(_SelectedEncID);
    }


    private void PatientAndEncLoad()
    {
        enc = _AppDataState.EncCur.Clone();

        EncEdit = true;
        PatientEdit = true;

        if (_AppDataState.EncState.PatientEditMode)
        {
            uiProfileTitle = "ویرایش پروفایل:";
            PatientEdit = true;
            EncEdit = !PatientEdit;
        }

        if (_AppDataState.EncState.EncEditMode)
        {
            uiEncReferralTitleCaption = "ویرایش مراجعه:";
            EncEdit = true;
            PatientEdit = !EncEdit;
        }
    }

    private void SchLoad()
    {
        _bllReflection.CopyProperties(_AppDataState.EncState.Sch, enc);

        if (_AppDataState.EncState.Sch.NationalCode.Length > 0) PatientSearchByNationalCode();

        if (_AppDataState.EncState.Sch.NationalCode.Length == 0 && enc.PatientID == 0)
        {
            _bllReflection.CopyProperties(_AppDataState.EncState.Sch, enc);
            PatientSearchByName();
        }

        if (enc.PatientID == 0 && _AppDataState.EncState.Sch.Age > 0)
        {
            _bllReflection.CopyProperties(_AppDataState.EncState.Sch, enc);

            var appSDate = new SDate();
            var _curDateTime = appSDate.ShamsiDate();
            var year = Convert.ToInt32(_curDateTime.Substring(0, 4));
            enc.BirthDate = year - _AppDataState.EncState.Sch.Age + "/01/01";
        }
    }


    protected void DoSave()
    {
        if (!string.IsNullOrEmpty(enc.BirthDate))
            _BirthDateDiff =
                _appSDate.GetPersianDaysDiffDate(enc.BirthDate.Substring(0, 10), curDateTime.Substring(0, 10));

        if (!CheckValidation() || !IsUniqueNationalCode() || _IsSubmitting) return;

        _IsSubmitting = true;

        if (_AppDataState.EncState.PatientEditMode) PatientSave();

        if (_AppDataState.EncState.EncEditMode) EncSave();

        if (!_AppDataState.EncState.PatientEditMode && !_AppDataState.EncState.EncEditMode)
        {
            PatientSave();
            EncSave();
        }

        if (_AppDataState.EncState.Sch != null && _AppDataState.EncState.Sch.SchID > 0)
            _bllSch.SchEncNew(-1, enc.EncID, _AppDataState.EncState.Sch.SchID);

        _AppDataState.EncCur = enc;
        NavigationManager.NavigateTo("./EncCur");
    }

    private void PatientSave()
    {
        enc.BirthDate = _ConvertNumberEnglish.toEnglishNumber(enc.BirthDate);
        if (_AppDataState.EncState.PatientEditMode) enc.CRUD = 2;

        if (!_AppDataState.EncState.PatientEditMode && enc.PatientID > 0) enc.CRUD = 2;

        if (enc.PatientID == 0) enc.CRUD = 0;

        // enc.CRUD = enc.PatientID == 0 ? 0 : 2;
        var patient = _bllEnc.PatientCRUD(enc, _AppDataState.Oper.OperPersID);
        enc.PatientID = patient.PatientID;
    }

    private void EncSave()
    {
        #region ChangeInsurance

        //if (enc.Insurance != _AppDataState.EncCur.Insurance)
        //{
        //   //int EncTotalPayAmount = _bllEnc.EncTotalPayAmount(_EncID);
        //    //if (EncTotalPayAmount > 0)
        //    //{
        //    //    string strMessage = _dtEncCur.Rows[0]["FirstName"] + " " + _dtEncCur.Rows[0]["LastName"]
        //    //                     + "\n"
        //    //                     + "\n بیمار دارای پراختی می باشد آیا از تغییر بیمه اطمینان دارید ؟";
        //    //    SUI sui = new SUI();
        //    //    DialogResult result = sui.FormShowMessage("کد پذیرش : " + _EncID, strMessage);

        //    //    if (result != DialogResult.Yes)
        //    //    {
        //    //        lueInsurance.EditValue = _InsuranceID;
        //    //        return;
        //    //    }
        //    //}

        //    //_bllEnc.InsuranceChange(_EncID, Convert.ToInt32(lueInsurance.EditValue), GL.UserPersID);
        //}

        #endregion

        // OprReserveDate: اگر فیلد visible نیست، null بفرست
        if (!uiOprReserveDateVisible)
            enc.OprReserveDate = null;

        // SDrFixAmount: اگر فیلد visible نیست، صفر بفرست
        if (!uiSDrFixAmountVisible)
        {
            enc.SDrFixAmount = 0;
            enc.IsSDrAcceptAmount = false;
        }

        if (!_AppDataState.EncState.EncEditMode)
            enc.EncID = 0;

        enc.CRUD = enc.EncID == 0 ? 0 : 2;
        enc.ModID = _AppDataState.DS.ModID;

        enc = _bllEnc.EncCRUD(enc, _AppDataState.Oper.OperPersID);
    }


    protected void DoEncCur()
    {
        if (_AppDataState.EncState.PatientEditMode || _AppDataState.EncState.EncEditMode)
        {
            NavigationManager.NavigateTo("./EncCur");
            return;
        }

        _AppDataState.EncCur = new BLL.Models.Enc();
        NavigationManager.NavigateTo("./EncCur");
    }

    protected void PopupPatientSearchClosed()
    {
    }

    private void PopupAdrClosed()
    {
        ShowAdrPopup = false;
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
        RequiredErrorRecommender,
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
        RequiredErrorInsuranceNumber2,
        RequiredErrorRefPR;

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
        RequiredErrorRecommender = "";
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
        RequiredErrorRefPR = "";


        if (uiNationalCodeRequired && (enc.Country == 1 || enc.Country == 0) &&
            string.IsNullOrEmpty(enc.NationalCode) && !IsValidNationalCode())
        {
            RequiredErrorNationalCode = errorLClassLabel;
            isValid = false;
        }

        if (uiFirstNameRequired && string.IsNullOrEmpty(enc.FirstName))
        {
            RequiredErrorFirstName = errorLClassLabel;
            isValid = false;
        }

        if (uiLastNameRequired && string.IsNullOrEmpty(enc.LastName))
        {
            RequiredErrorLastName = errorLClassLabel;
            isValid = false;
        }

        if (uiFatherNameRequired && string.IsNullOrEmpty(enc.FatherName))
        {
            RequiredErrorFatherName = errorLClassLabel;
            isValid = false;
        }

        if (uiGenderRequired && enc.Gender == 0)
        {
            RequiredErrorGender = errorLClassLabel;
            isValid = false;
        }

        if (uiMaritalStatusRequired && enc.MaritalStatus == 0)
        {
            RequiredErrorMarital = errorLClassLabel;
            isValid = false;
        }

        if (uiCountryRequired && enc.Country == 0 && enc.Country == 1)
        {
            RequiredErrorCountry = errorLClassLabel;
            isValid = false;
        }

        if ((uiBirthDateRequired && string.IsNullOrEmpty(enc.BirthDate))
            || Convert.ToInt32(enc.BirthDate.Substring(0, 4)) < 1300 || _BirthDateDiff <= 0)
        {
            RequiredErrorBirthDate = errorLClassLabel;
            isValid = false;
        }

        if (uiBirthAreaRequired && enc.BirthArea == 0)
        {
            RequiredErrorBirthArea = errorLClassLabel;
            isValid = false;
        }

        if (uiIDCardNumberRequired && string.IsNullOrEmpty(enc.IDCardNumber))
        {
            RequiredErrorIDCardNumber = errorLClassLabel;
            isValid = false;
        }

        if (uiEducationLevelRequired && enc.EducationLevel == 0)
        {
            RequiredErrorEducationLevel = errorLClassLabel;
            isValid = false;
        }

        if (uiPassportIDRequired && string.IsNullOrEmpty(enc.PassportID))
        {
            RequiredErrorPassportID = errorLClassLabel;
            isValid = false;
        }

        if (uiReligionRequired && enc.Religion == 0)
        {
            RequiredErrorReligion = errorLClassLabel;
            isValid = false;
        }

        if (uiJobRequired && enc.Job == 0)
        {
            RequiredErrorJob = errorLClassLabel;
            isValid = false;
        }

        if ((uiMobileRequired && string.IsNullOrEmpty(enc.Mobile)) ||
            !_appMaskValid.MobileValidate(enc.Mobile))
        {
            RequiredErrorMobile = errorLClassLabel;
            isValid = false;
        }

        if (uiCityRequired && enc.City == 0)
        {
            RequiredErrorCity = errorLClassLabel;
            isValid = false;
        }

        if (uiStreetRequired && string.IsNullOrEmpty(enc.Street))
        {
            RequiredErrorStreet = errorLClassLabel;
            isValid = false;
        }

        if (uiTelRequired && string.IsNullOrEmpty(enc.Tel))
        {
            RequiredErrorTel = errorLClassLabel;
            isValid = false;
        }

        if (uiCompanionAddressRequired && string.IsNullOrEmpty(enc.CompanionAddress))
        {
            RequiredErrorCompanionAddress = errorLClassLabel;
            isValid = false;
        }

        if (uiCompanionTelRequired && string.IsNullOrEmpty(enc.CompanionTel))
        {
            RequiredErrorCompanionTel = errorLClassLabel;
            isValid = false;
        }

        if (uiRecommenderRequired && enc.Recommender == 0)
        {
            RequiredErrorRecommender = errorLClassLabel;
            isValid = false;
        }

        if (uiCompanionFullNameRequired && string.IsNullOrEmpty(enc.CompanionFullName))
        {
            RequiredErrorCompanionFullName = errorLClassLabel;
            isValid = false;
        }

        if (uiEmailRequired && string.IsNullOrEmpty(enc.Email))
        {
            RequiredErrorEmail = errorLClassLabel;
            isValid = false;
        }

        if (uiEncDepRequired && enc.DepID == 0)
        {
            RequiredErrorEncDep = errorLClassLabel;
            isValid = false;
        }

        if (uiEncServiceRequired && enc.EncService == 0)
        {
            RequiredErrorEncService = errorLClassLabel;
            isValid = false;
        }

        if (uiEncDrRequired && enc.DrID == 0)
        {
            RequiredErrorEncDr = errorLClassLabel;
            isValid = false;
        }

        if (uiEncChiefComplaintRequired && enc.ChiefComplaint == 0)
        {
            RequiredErrorEncChiefComplaint = errorLClassLabel;
            isValid = false;
        }

        if (uiEncUnderlyingDiseaseRequired && enc.UnderlyingDisease == 0)
        {
            RequiredErrorEncUnderlyingDisease = errorLClassLabel;
            isValid = false;
        }

        if (uiEncRefDrIDRequired && enc.RefDrID == 0)
        {
            RequiredErrorRefDrID = errorLClassLabel;
            isValid = false;
        }

        if (uiDescriptionRequired && string.IsNullOrEmpty(enc.Description))
        {
            RequiredErrorDescription = errorLClassLabel;
            isValid = false;
        }

        if (uiInsuranceRequired && enc.Insurance == 0)
        {
            RequiredErrorInsurance = errorLClassLabel;
            isValid = false;
        }

        if (uiInsuranceNumberRequired && string.IsNullOrEmpty(enc.InsuranceNumber))
        {
            RequiredErrorInsuranceNumber = errorLClassLabel;
            isValid = false;
        }

        if (uiInsurancePageNumberRequired && enc.InsurancePageNumber == 0)
        {
            RequiredErrorInsurancePageNumber = errorLClassLabel;
            isValid = false;
        }

        if (uiInsuranceExpireDateRequired && string.IsNullOrEmpty(enc.InsuranceExpireDate))
        {
            RequiredErrorInsuranceExpireDate = errorLClassLabel;
            isValid = false;
        }

        if (uiPresDateRequired && string.IsNullOrEmpty(enc.PresDate))
        {
            RequiredErrorPresDate = errorLClassLabel;
            isValid = false;
        }

        if (uiInsurance2Required && enc.Insurance2 == 0)
        {
            RequiredErrorInsurance2 = errorLClassLabel;
            isValid = false;
        }

        if (uiInsuranceNumber2Required && string.IsNullOrEmpty(enc.InsuranceNumber2))
        {
            RequiredErrorInsuranceNumber2 = errorLClassLabel;
            isValid = false;
        }

        if (uiRefPRRequired && enc.RefPrID == 0)
        {
            RequiredErrorRefPR = errorLClassLabel;
            isValid = false;
        }

        return isValid;
    }

    #endregion

    #region FormSetting

    private readonly int _FormID = 1;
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
        uiRecommenderCaption,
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
        uiEncReferDrTextCaption,
        uiDescriptionCaption,
        uiInsuranceTitleCaption,
        uiInsuranceCaption,
        uiInsuranceNumberCaption,
        uiInsurancePageNumberCaption,
        uiInsuranceExpireDateCaption,
        uiPresDateCaption,
        uiInsurance2Caption,
        uiInsuranceNumber2Caption,
        uiRefPRCaption;

    protected bool uiNationalCodeRequired,
        uiFirstNameRequired,
        uiLastNameRequired,
        uiFatherNameRequired,
        uiGenderRequired,
        uiMaritalStatusRequired,
        uiCountryRequired,
        uiBirthDateRequired,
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
        uiRecommenderRequired,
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
        uiEncReferDrTextRequired,
        uiDescriptionRequired,
        uiInsuranceTitleRequired,
        uiInsuranceRequired,
        uiInsuranceNumberRequired,
        uiInsurancePageNumberRequired,
        uiInsuranceExpireDateRequired,
        uiPresDateRequired,
        uiInsurance2Required,
        uiInsuranceNumber2Required,
        uiRefPRRequired;

    protected bool uiNationalCodeVisible,
        uiFirstNameVisible,
        uiLastNameVisible,
        uiFatherNameVisible,
        uiGenderVisible,
        uiMaritalStatusVisible,
        uiCountryVisible,
        uiBirthDateVisible,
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
        uiRecommenderVisible,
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
        uiEncReferDrTextVisible,
        uiDescriptionVisible,
        uiInsuranceTitleVisible,
        uiInsuranceVisible,
        uiInsuranceNumberVisible,
        uiInsurancePageNumberVisible,
        uiInsuranceExpireDateVisible,
        uiPresDateVisible,
        uiInsurance2Visible,
        uiInsuranceNumber2Visible,
        uiRefPRVisible;

    protected int uiEncDepDefaultValue,
        uiEncServiceDefaultValue,
        uiEncDrDefaultValue,
        uiEncChiefComplaintDefaultValue,
        uiEncCountryDefaultValue,
        uiEncCityDefaultValue,
        uiEncGenderDefaultValue;

    private void FormSetting()
    {
        _dtFormSetting = _bllFormSetting.FormSettingLoad(_FormID);
        FormSettingUI();
    }

    private void FormSettingUI()
    {
        string UiName, UiCaption, UiTypePrefix;
        int UiType = 0, FormSubID = 0, UiRecNo = 0, UiDefaultValue = 0;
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

            if (row["DefaultValue"] != DBNull.Value) UiDefaultValue = Convert.ToInt32(row["DefaultValue"]);


            if (UiName == "ProfileTitle") uiProfileTitle = UiCaption;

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
                uiEncGenderDefaultValue = UiDefaultValue;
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
                uiEncCountryDefaultValue = UiDefaultValue;
            }

            if (UiName == "BirthDate")
            {
                uiBirthDateCaption = UiCaption;
                uiBirthDateRequired = UiRequired;
                uiBirthDateVisible = UiVisible;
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
                uiEncCityDefaultValue = UiDefaultValue;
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

            if (UiName == "Recommender")
            {
                uiRecommenderCaption = UiCaption;
                uiRecommenderRequired = UiRequired;
                uiRecommenderVisible = UiVisible;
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
                uiEncDepDefaultValue = UiDefaultValue;
            }

            if (UiName == "EncService")
            {
                uiEncServiceCaption = UiCaption;
                uiEncServiceRequired = UiRequired;
                uiEncServiceVisible = UiVisible;
                uiEncServiceDefaultValue = UiDefaultValue;
            }

            if (UiName == "EncDr")
            {
                uiEncDrCaption = UiCaption;
                uiEncDrRequired = UiRequired;
                uiEncDrVisible = UiVisible;
                uiEncDrDefaultValue = UiDefaultValue;
            }

            if (UiName == "EncChiefComplaint")
            {
                uiEncChiefComplaintCaption = UiCaption;
                uiEncChiefComplaintRequired = UiRequired;
                uiEncChiefComplaintVisible = UiVisible;
                uiEncChiefComplaintDefaultValue = UiDefaultValue;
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

            if (UiName == "ReferDrText")
            {
                uiEncReferDrTextCaption = UiCaption;
                uiEncReferDrTextRequired = UiRequired;
                uiEncReferDrTextVisible = UiVisible;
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

            if (UiName == "RefPR")
            {
                uiRefPRCaption = UiCaption;
                uiRefPRRequired = UiRequired;
                uiRefPRVisible = UiVisible;
            }

            // ─── فیلدهای اضافه‌شده از WinForm ───
            if (UiName == "OprReserveDate")
            {
                uiOprReserveDateCaption  = UiCaption;
                uiOprReserveDateRequired = UiRequired;
                uiOprReserveDateVisible  = UiVisible;
            }

            if (UiName == "SDrFixAmount")
            {
                uiSDrFixAmountCaption  = UiCaption;
                uiSDrFixAmountRequired = UiRequired;
                uiSDrFixAmountVisible  = UiVisible;
            }

            if (UiName == "SDrIsAccept")
            {
                // چک‌باکس تأیید مبلغ جراح ساده - همراه SDrFixAmount نمایش داده می‌شود
                uiSDrFixAmountVisible = UiVisible; // با SDrFixAmount یکی است
            }
        }
    }

    #endregion

    #region FormMask

    protected string KeyBoardEventHandler(KeyboardEventArgs e, Regex regEx)
    {
        string retVal = null;

        if (!regEx.IsMatch(e.Key)) e.Key = string.Empty;

        retVal += e.Key;
        return retVal;
    }

    protected void National_keypress(KeyboardEventArgs e)
    {
        var regex = new Regex(MaskValid.MaskNum);
        enc.NationalCode += KeyBoardEventHandler(e, regex);
        var a = enc.NationalCode;
    }

    #endregion
}