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
    protected bool Can(string permissionKey) => _AppDataState.HasPermission(permissionKey);

    private readonly MaskValid _appMaskValid = new();
    private readonly ADR _bllADR = new();
    private readonly Dep _bllDep = new();
    private readonly BLL.Dr _bllDr = new();

    private readonly BLL.Enc _bllEnc = new();
    private readonly BLL.EncInpatient _bllEncInpatient = new();
    private readonly BLL.InpatientBedSetting _bllInpatientBedSetting = new();
    private readonly BLL.PatientDebtBLL _bllPatientDebt = new();
    private readonly Insurance _bllInsurance = new();
    private readonly Reflection _bllReflection = new();
    private readonly BLL.Sch _bllSch = new();

    private readonly ConvertNumberEnglish _ConvertNumberEnglish = new();
    protected SDate _appSDate = new();
    protected int _BirthDateDiff;
    private List _bllList = new();
    protected bool _IsSubmitting;
    protected bool _patientDebtPopupVisible;
    protected bool _patientDebtConfirmed;
    protected List<BLL.Models.PatientDebt> _patientDebtList = new();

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
    private List<BLL.Models.ADR> AdrInpatientAdmissionTypeList = new();
    private List<BLL.Models.ADR> AdrInpatientAdmissionSourceList = new();
    protected List<InpWard> InpatientWardList = new();
    protected List<InpRoom> InpatientRoomList = new();
    protected List<InpBed> InpatientBedList = new();
    protected bool BedAvailabilityPopupVisible;
    protected List<BedAvailabilityRow> BedAvailabilityRows = new();
    protected IEnumerable<InpWard> ActiveInpatientWardList => InpatientWardList.Where(x => x.IsActive);
    protected IEnumerable<InpRoom> FilteredInpatientRoomList => InpatientRoomList.Where(x => x.IsActive && (encInpatient.WardID <= 0 || x.WardID == encInpatient.WardID));
    // در پذیرش بستری فقط تخت آزاد نمایش داده می‌شود؛ اگر در حالت ویرایش تخت قبلی انتخاب شده باشد همان تخت هم حفظ می‌شود.
    protected IEnumerable<InpBed> FilteredInpatientBedList => InpatientBedList.Where(x => x.IsActive && (encInpatient.RoomID <= 0 || x.RoomID == encInpatient.RoomID) && (x.BedStatus == 0 || x.BedID == encInpatient.BedID));
    private List<BLL.Models.ADR> AdrGenderList = new();
    private List<BLL.Models.ADR> AdrJobList = new();
    private List<BLL.Models.ADR> AdrMaritalList = new();
    private List<BLL.Models.ADR> AdrRecommenderList = new();
    private List<BLL.Models.ADR> AdrRefPRList = new();
    private List<BLL.Models.ADR> AdrReligionList = new();
    protected string curDateTime;

    private const int DayCareAdmissionTypeID = 4;
    private const int DayCareOperationAdmissionTypeID = 9;
    private readonly int _InpatientFormID = 101;
    private readonly int _DayCareInpatientFormID = 201;
    private DataTable _dtInpatientFormSetting = new();
    protected Dictionary<string, string> InpatientRequiredErrors { get; set; } = new();


    private BLL.Models.Enc enc = new();
    protected BLL.Models.EncInpatient encInpatient = new();
    private int _loadedInpatientBedID;

    // خیلی مهم: نمایش کارت بستری فقط باید بر اساس Context جاری برنامه باشد، نه ModID رکوردی که ممکن است از قبل در State/جستجو لود شده باشد.
    // اگر enc.ModID را هم شرط کنیم، در پذیرش سرپایی با لود شدن یک بیمار/پذیرش قدیمی بستری، کارت بستری اشتباهی نمایش داده می‌شود.
    protected bool IsInpatientAdmission => _AppDataState.DS.ModID == 1;
    protected bool IsDayCareAdmission => _AppDataState.DS.ModID == 7;
    protected bool IsInpatientLikeAdmission => IsInpatientAdmission || IsDayCareAdmission;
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
    protected bool EffectiveOprReserveDateVisible => uiOprReserveDateVisible || IsDayCareAdmission;
    protected string EffectiveOprReserveDateCaption => IsDayCareAdmission ? "تاریخ رزرو اتاق عمل (اختیاری)" : uiOprReserveDateCaption;
    protected string OprReserveDateForUi
    {
        get => enc.OprReserveDate;
        set
        {
            enc.OprReserveDate = value;
            ApplyDayCareAdmissionTypeByOprDate();
        }
    }

    protected bool   uiSDrFixAmountVisible    = false;
    protected string uiSDrFixAmountCaption    = "مبلغ جراح ساده (ریال)";
    protected bool   uiSDrFixAmountRequired   = false;

    [Parameter]
    public string? param
    {
        set
        {
            if (NavigationManager?.Uri.Contains("/EncDayCare", StringComparison.OrdinalIgnoreCase) == true)
            {
                _AppDataState.DS.ModID = 7;
                _AppDataState.DS.DepID = 7;
            }
            OnLoad();
        }
    }

    protected override void OnInitialized()
    {
        if (NavigationManager.Uri.Contains("/EncDayCare", StringComparison.OrdinalIgnoreCase))
        {
            _AppDataState.DS.ModID = 7;
            _AppDataState.DS.DepID = 7;
            _AppDataState.NotifyStateChanged();
        }

        curDateTime = _appSDate.ShamsiDate();

        FormSetting();
        InpatientFormSetting();

        AdrGenderList = _bllADR.GetAdrListSP("Gender");
        AdrMaritalList = _bllADR.GetAdrListSP("MaritalStatus");
        AdrCountryList = _bllADR.GetAdrListSP("Country");
        AdrBirthAreaList = _bllADR.GetAdrListSP("City");
        AdrEducationLevelList = _bllADR.GetAdrListSP("EducationLevel");
        AdrReligionList = _bllADR.GetAdrListSP("Religion");
        AdrJobList = _bllADR.GetAdrListSP("Job");
        AdrCityList = _bllADR.GetAdrListSpTSQL("SELECT * FROM SamanHIS.dbo.vADRCity");
        AdrRecommenderList = _bllADR.GetAdrListSP("Recommender");
        EncDepList = _bllDep.GetDepList()
            .Where(d => _AppDataState.HasEncDepAccess(d.DepID))
            .ToList();

        //EncDepList = _bllDep.GetDepList("ModID = " + _AppDataState.DS.ModID)
        //    .Where(d => _AppDataState.HasEncDepAccess(d.DepID))
        //    .ToList();
        AdrEncServiceList = _bllADR.GetAdrListSP("EncService");
        EncDrList = _bllDr.GetDrList(null);
        AdrEncChiefComplaintList = _bllADR.GetAdrListSP("ChiefComplaint");
        AdrEncUnderlyingDiseaseList = _bllADR.GetAdrListSP("UnderlyingDisease");
        AdrInpatientAdmissionTypeList = _bllADR.GetAdrListHIS("InpatientAdmissionType");
        EnsureDayCareOperationAdmissionTypeInLookup();
        AdrInpatientAdmissionSourceList = _bllADR.GetAdrListHIS("InpatientAdmissionSource");
        LoadInpatientBedDefinitions();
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

        if (IsDayCareAdmission)
            enc.DepID = 7;
    }

    public void OnLoad()
    {
        // جدید کردن پذیرش با دکمه تولبار بالا؛ برای DayCare مسیر مستقل نگه داشته می‌شود تا بعد از F5 هم Context قابل تشخیص باشد.
        if (!IsDayCareAdmission)
            NavigationManager.NavigateTo("./Enc");

        if (_AppDataState.EncState.EncEditMode || _AppDataState.EncState.PatientEditMode)
        {
            PatientAndEncLoad();
            LoadInpatientInfo();
            return;
        }


        if (!_AppDataState.EncState.EncEditMode && !_AppDataState.EncState.PatientEditMode)
        {
            enc = _AppDataState.EncCur = new BLL.Models.Enc();
            encInpatient = new BLL.Models.EncInpatient();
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
        LoadInpatientInfo();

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


    private bool HasActiveInpatientAdmission()
    {
        if (!IsInpatientLikeAdmission) return false;
        if (string.IsNullOrWhiteSpace(enc.NationalCode)) return false;

        try
        {
            var nationalCode = _ConvertNumberEnglish.toEnglishNumber(enc.NationalCode ?? "").Trim();

            // نکته مهم:
            // در پذیرش جدید، ممکن است با وارد کردن کد ملی، آخرین پذیرش فعال بیمار داخل enc لود شده باشد.
            // اگر همان EncID را به عنوان Exclude بفرستیم، کنترل تکراری آن پذیرش فعال را نادیده می‌گیرد
            // و اجازه می‌دهد یک پذیرش بستری جدید برای همان کد ملی ساخته شود.
            // فقط در حالت ویرایش واقعی پذیرش، EncID جاری را exclude می‌کنیم.
            var excludeEncID = _AppDataState.EncState.EncEditMode ? enc.EncID : 0;
            var dt = _bllEnc.ActiveInpatientByPatientOrNational(enc.PatientID, nationalCode, excludeEncID);
            if (dt.Rows.Count == 0) return false;

            var row = dt.Rows[0];
            var fullName = $"{row["FirstName"]} {row["LastName"]}".Trim();
            var wardName = row.Table.Columns.Contains("WardName") ? row["WardName"]?.ToString() : "";
            var roomName = row.Table.Columns.Contains("RoomName") ? row["RoomName"]?.ToString() : "";
            var bedNo = row.Table.Columns.Contains("BedNo") ? row["BedNo"]?.ToString() : "";
            var bedName = row.Table.Columns.Contains("BedName") ? row["BedName"]?.ToString() : "";
            var encStatusName = row.Table.Columns.Contains("EncStatusName") ? row["EncStatusName"]?.ToString() : "";
            var encID = row["EncID"]?.ToString();

            _PopupHeaderText = IsDayCareAdmission ? "پذیرش DayCare تکراری" : "پذیرش بستری تکراری";
            _PopupButtonText1 = "تائید";
            _PopupButtonText2 = null;
            _PopupIsWarningMessage = true;
            _PopupDialogVisible = true;
            var admissionTitle = IsDayCareAdmission ? "DayCare/بستری موقت" : "بستری";
            _PopupBodyMassage =
                $"بیمار {fullName} با کد ملی {nationalCode} در حال حاضر پذیرش فعال {admissionTitle} دارد.\n" +
                $"کد پذیرش: {encID}\n" +
                $"وضعیت: {encStatusName}\n" +
                $"بخش: {wardName}\n" +
                $"اتاق/تخت: {roomName} {bedNo} {bedName}\n\n" +
                "تا زمانی که ترخیص نهایی/تسویه کامل انجام نشده، امکان پذیرش مجدد وجود ندارد.";

            return true;
        }
        catch
        {
            // اگر کنترل تکراری به هر دلیل خطا داد، فعلاً جلوی پذیرش را نمی‌گیریم تا روند پذیرش متوقف نشود.
            return false;
        }
    }

    private bool HasUnavailableInpatientBed()
    {
        if (!IsInpatientAdmission) return false;
        if (encInpatient.BedID <= 0) return false;

        try
        {
            var excludeEncID = _AppDataState.EncState.EncEditMode ? enc.EncID : 0;
            var dt = _bllEncInpatient.ActiveAdmissionByBed(encInpatient.BedID, excludeEncID);
            if (dt.Rows.Count == 0) return false;

            var row = dt.Rows[0];
            var bedStatusName = row.Table.Columns.Contains("BedStatusName") ? row["BedStatusName"]?.ToString() : "";
            var wardName = row.Table.Columns.Contains("WardName") ? row["WardName"]?.ToString() : "";
            var roomName = row.Table.Columns.Contains("RoomName") ? row["RoomName"]?.ToString() : "";
            var bedNo = row.Table.Columns.Contains("BedNo") ? row["BedNo"]?.ToString() : "";
            var bedName = row.Table.Columns.Contains("BedName") ? row["BedName"]?.ToString() : "";
            var encID = row.Table.Columns.Contains("EncID") ? row["EncID"]?.ToString() : "";
            var firstName = row.Table.Columns.Contains("FirstName") ? row["FirstName"]?.ToString() : "";
            var lastName = row.Table.Columns.Contains("LastName") ? row["LastName"]?.ToString() : "";
            var nationalCode = row.Table.Columns.Contains("NationalCode") ? row["NationalCode"]?.ToString() : "";
            var encStatusName = row.Table.Columns.Contains("EncStatusName") ? row["EncStatusName"]?.ToString() : "";

            _PopupHeaderText = "تخت قابل انتخاب نیست";
            _PopupButtonText1 = "تائید";
            _PopupButtonText2 = null;
            _PopupIsWarningMessage = true;
            _PopupDialogVisible = true;
            _PopupBodyMassage =
                $"تخت انتخاب‌شده در حال حاضر قابل اختصاص به بیمار جدید نیست.\n" +
                $"وضعیت تخت: {bedStatusName}\n" +
                $"بخش: {wardName}\n" +
                $"اتاق/تخت: {roomName} {bedNo} {bedName}\n" +
                (string.IsNullOrWhiteSpace(encID)
                    ? ""
                    : $"\nدر حال حاضر برای بیمار {firstName} {lastName} با کد ملی {nationalCode} و پذیرش {encID} ثبت شده است.\nوضعیت پذیرش: {encStatusName}\n") +
                "لطفاً یک تخت آزاد انتخاب کنید.";

            return true;
        }
        catch
        {
            return false;
        }
    }


    protected void DoSave()
    {
        NormalizePatientLookupValues();
        if (!ValidateBirthDateBeforeSave())
        {
            return;
        }

        if (!string.IsNullOrEmpty(enc.BirthDate) && enc.BirthDate.Length >= 10)
            _BirthDateDiff =
                _appSDate.GetPersianDaysDiffDate(enc.BirthDate.Substring(0, 10), curDateTime.Substring(0, 10));

        if (!CheckValidation() || !IsUniqueNationalCode() || HasActiveInpatientAdmission() || HasUnavailableInpatientBed() || _IsSubmitting)
        {
            return;
        }

        _IsSubmitting = true;

        if (_AppDataState.EncState.PatientEditMode)
        {
            PatientSave();
            if (HasActiveInpatientAdmission()) { _IsSubmitting = false; return; }
            if (ShouldStopForPatientDebt()) { _IsSubmitting = false; return; }
        }

        if (_AppDataState.EncState.EncEditMode) EncSave();

        if (!_AppDataState.EncState.PatientEditMode && !_AppDataState.EncState.EncEditMode)
        {
            PatientSave();
            // بعد از ذخیره/شناسایی PatientID دوباره کنترل می‌کنیم؛
            // چون ممکن است قبل از PatientSave فقط کد ملی در State کامل نبوده باشد.
            if (HasActiveInpatientAdmission() || HasUnavailableInpatientBed()) { _IsSubmitting = false; return; }
            if (ShouldStopForPatientDebt()) { _IsSubmitting = false; return; }
            EncSave();
        }

        FinishAdmissionSave();
    }

    private void FinishAdmissionSave()
    {
        SaveInpatientInfo();

        if (_AppDataState.EncState.Sch != null && _AppDataState.EncState.Sch.SchID > 0)
            _bllSch.SchEncNew(-1, enc.EncID, _AppDataState.EncState.Sch.SchID);

        _patientDebtConfirmed = false;
        _IsSubmitting = false;
        _AppDataState.EncCur = enc;
        NavigationManager.NavigateTo(IsDayCareAdmission ? "./DayCare" : "./EncCur");
    }

    private void NormalizePatientLookupValues()
    {
        // بعضی ComboBoxها در حالت خالی ممکن است مقدار منفی مثل -2 بدهند؛
        // این مقادیر نباید به SP بیمار برسند.
        if (enc.Gender < 0) enc.Gender = 0;
        if (enc.MaritalStatus < 0) enc.MaritalStatus = 0;
        if (enc.Country < 0) enc.Country = 0;
        if (enc.BirthArea < 0) enc.BirthArea = 0;
        if (enc.Religion < 0) enc.Religion = 0;
        if (enc.Job < 0) enc.Job = 0;
        if (enc.EducationLevel < 0) enc.EducationLevel = 0;
        if (enc.City < 0) enc.City = 0;
    }

    private bool ValidateBirthDateBeforeSave()
    {
        if (string.IsNullOrWhiteSpace(enc.BirthDate)) return true;

        try
        {
            var birthDate = enc.BirthDate.Trim();
            if (birthDate.Length < 10)
            {
                ShowBirthDateError("تاریخ تولد معتبر نیست. لطفاً تاریخ تولد را کامل وارد کنید.");
                return false;
            }

            var birthYear = Convert.ToInt32(birthDate.Substring(0, 4));
            if (birthYear < 1300)
            {
                ShowBirthDateError("سال تاریخ تولد معتبر نیست.");
                return false;
            }

            var today = curDateTime.Substring(0, 10);
            var diffDays = _appSDate.GetPersianDaysDiffDate(birthDate.Substring(0, 10), today);

            // اگر تاریخ تولد بعد از امروز باشد، SP محاسبه سن منفی می‌کند و روی ستون/تابع tinyint خطای overflow می‌دهد.
            if (diffDays < 0)
            {
                ShowBirthDateError("تاریخ تولد نمی‌تواند از تاریخ روز بزرگتر باشد.");
                return false;
            }

            return true;
        }
        catch
        {
            ShowBirthDateError("تاریخ تولد معتبر نیست. لطفاً تاریخ تولد را بررسی کنید.");
            return false;
        }
    }

    private void ShowBirthDateError(string message)
    {
        RequiredErrorBirthDate = errorLClassLabel;
        _PopupHeaderText = "خطای تاریخ تولد";
        _PopupBodyMassage = message;
        _PopupButtonText1 = "تائید";
        _PopupButtonText2 = null;
        _PopupIsWarningMessage = true;
        _PopupDialogVisible = true;
    }

    private bool ShouldStopForPatientDebt()
    {
        // فعلاً فقط پذیرش سرپایی جدید؛ برای بستری در فاز بعد همین متد قابل استفاده است.
        if (IsInpatientAdmission) return false;
        if (_AppDataState.EncState.EncEditMode) return false;
        if (_patientDebtConfirmed) return false;
        if (enc.PatientID <= 0) return false;

        try
        {
            _patientDebtList = _bllPatientDebt.LoadByPatient(enc.PatientID);
            if (_patientDebtList.Count == 0) return false;

            _patientDebtPopupVisible = true;
            return true;
        }
        catch
        {
            return false;
        }
    }

    protected async Task ContinueAdmissionWithDebt()
    {
        _patientDebtConfirmed = true;
        _patientDebtPopupVisible = false;
        _IsSubmitting = true;
        await InvokeAsync(StateHasChanged);
        await Task.Yield();

        // بیمار قبلاً در مرحله اول PatientSave شده است؛ ادامه روال باید از ذخیره پذیرش ادامه پیدا کند
        // تا دوباره وارد کنترل بدهی و اعتبارسنجی تکراری نشود.
        if (_AppDataState.EncState.EncEditMode || (!_AppDataState.EncState.PatientEditMode && !_AppDataState.EncState.EncEditMode))
            EncSave();

        FinishAdmissionSave();
    }

    protected async Task CancelAdmissionByDebt()
    {
        // عدم پذیرش: فقط Popup بسته شود و کاربر روی همان فرم پذیرش بماند؛ هیچ تغییری در فرم انجام نمی‌شود.
        _patientDebtConfirmed = false;
        _patientDebtPopupVisible = false;
        _IsSubmitting = false;
        await InvokeAsync(StateHasChanged);
    }

    protected void DebtEncSelected(int encID)
    {
        if (encID <= 0) return;
        var selected = _bllEnc.EncLoadByID(encID);
        if (selected.EncID <= 0) return;

        _patientDebtPopupVisible = false;
        _patientDebtConfirmed = false;
        _IsSubmitting = false;
        _AppDataState.EncCur = selected;
        _AppDataState.DS.ModID = selected.ModID > 0 ? selected.ModID : _AppDataState.DS.ModID;
        _AppDataState.DS.DepID = selected.DepID > 0 ? selected.DepID : _AppDataState.DS.DepID;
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

        // OprReserveDate: در DayCare اختیاری نمایش داده می‌شود تا پذیرش بتواند بیمار را همزمان وارد صف اتاق عمل کند.
        // اگر فیلد در این Route/فرم قابل مشاهده نباشد، مثل روال قبلی null ارسال می‌شود.
        if (!EffectiveOprReserveDateVisible)
            enc.OprReserveDate = null;

        // SDrFixAmount: این گزینه مربوط به روال خاص جراح/عمل در فرم‌های مجاز است.
        // در پذیرش DayCare نباید به صورت تصادفی فعال بماند؛ محاسبات عمل در ماژول اتاق عمل انجام می‌شود.
        if (IsDayCareAdmission || !uiSDrFixAmountVisible)
        {
            enc.SDrFixAmount = 0;
            enc.IsSDrAcceptAmount = false;
        }

        if (!_AppDataState.EncState.EncEditMode)
            enc.EncID = 0;

        enc.CRUD = enc.EncID == 0 ? 0 : 2;
        enc.ModID = _AppDataState.DS.ModID;

        // EncType طبق AD/ADR:
        // 0 = سرپایی، 1 = بستری موقت/مراقبت روزانه، 2 = بستری
        // پذیرش بستری فعلی با ModID=1 و DayCare با ModID=7 ذخیره می‌شود.
        enc.EncType = IsInpatientAdmission ? 2 : (IsDayCareAdmission ? 1 : 0);

        enc = _bllEnc.EncCRUD(enc, _AppDataState.Oper.OperPersID);
    }


    private void InpatientFormSetting()
    {
        try
        {
            var formID = IsDayCareAdmission ? _DayCareInpatientFormID : _InpatientFormID;
            _dtInpatientFormSetting = _bllFormSetting.FormSettingLoad(formID);
            if (_dtInpatientFormSetting.Rows.Count == 0 && formID != _InpatientFormID)
                _dtInpatientFormSetting = _bllFormSetting.FormSettingLoad(_InpatientFormID);
        }
        catch
        {
            _dtInpatientFormSetting = new DataTable();
        }
    }

    private DataRow? InpSettingRow(string uiName)
    {
        if (_dtInpatientFormSetting.Rows.Count == 0 || !_dtInpatientFormSetting.Columns.Contains("UiName")) return null;
        var safeName = uiName.Replace("'", "''");
        return _dtInpatientFormSetting.Select($"IsUI=1 AND UiName='{safeName}'").FirstOrDefault();
    }

    private void EnsureDayCareOperationAdmissionTypeInLookup()
    {
        if (AdrInpatientAdmissionTypeList.Any(x => x.ID == DayCareOperationAdmissionTypeID)) return;
        AdrInpatientAdmissionTypeList.Add(new BLL.Models.ADR
        {
            ID = DayCareOperationAdmissionTypeID,
            Name = "پذیرش روزانه جهت اتاق عمل",
            SortID = DayCareOperationAdmissionTypeID,
            isDisable = false
        });
    }

    private void ApplyDayCareAdmissionTypeByOprDate()
    {
        if (!IsDayCareAdmission) return;
        if (!string.IsNullOrWhiteSpace(enc.OprReserveDate))
            encInpatient.AdmissionType = DayCareOperationAdmissionTypeID;
        else if (encInpatient.AdmissionType == DayCareOperationAdmissionTypeID || encInpatient.AdmissionType <= 0)
            encInpatient.AdmissionType = DayCareAdmissionTypeID;
    }

    protected bool InpVisible(string uiName)
    {
        var row = InpSettingRow(uiName);
        if (row == null) return true;
        return row.Table.Columns.Contains("Visible") && Convert.ToBoolean(row["Visible"]);
    }

    protected bool InpEnabled(string uiName)
    {
        var row = InpSettingRow(uiName);
        if (row == null) return true;
        var enabled = !row.Table.Columns.Contains("Enabled") || Convert.ToBoolean(row["Enabled"]);
        var readOnly = row.Table.Columns.Contains("ReadOnly") && Convert.ToBoolean(row["ReadOnly"]);
        var disabled = row.Table.Columns.Contains("IsDisable") && Convert.ToBoolean(row["IsDisable"]);
        return enabled && !readOnly && !disabled;
    }

    protected bool InpRequired(string uiName)
    {
        var row = InpSettingRow(uiName);
        return row != null && row.Table.Columns.Contains("IsRequired") && Convert.ToBoolean(row["IsRequired"]);
    }

    protected string InpCaption(string uiName, string fallback)
    {
        var row = InpSettingRow(uiName);
        if (row == null || !row.Table.Columns.Contains("UiCaption")) return fallback;
        var caption = row["UiCaption"]?.ToString();
        return string.IsNullOrWhiteSpace(caption) ? fallback : caption;
    }

    protected string InpRequiredClass(string uiName) => InpatientRequiredErrors.ContainsKey(uiName) ? errorLClassLabel : "";
    protected string InpLabelClass(string uiName) => (InpRequiredClass(uiName) + " control-label").Trim();

    private void ValidateInpatientRequired(ref bool isValid)
    {
        InpatientRequiredErrors.Clear();
        if (!IsInpatientLikeAdmission) return;

        var inpatientValid = true;

        void Check(string uiName, bool valid)
        {
            if (!InpVisible(uiName) || !InpRequired(uiName)) return;
            if (valid) return;
            InpatientRequiredErrors[uiName] = errorLClassLabel;
            inpatientValid = false;
        }

        Check("AdmissionType", encInpatient.AdmissionType > 0);
        Check("AdmissionSource", encInpatient.AdmissionSource > 0);
        if (!IsDayCareAdmission)
        {
            Check("WardID", encInpatient.WardID > 0);
            Check("RoomID", encInpatient.RoomID > 0);
            Check("BedID", encInpatient.BedID > 0);
        }
        Check("AdmissionDiagnosis", !string.IsNullOrWhiteSpace(encInpatient.AdmissionDiagnosis));
        Check("InitialDiagnosis", !string.IsNullOrWhiteSpace(encInpatient.InitialDiagnosis));
        Check("ICD10Code", !string.IsNullOrWhiteSpace(encInpatient.ICD10Code));
        Check("IntroduceLetterNo", !string.IsNullOrWhiteSpace(encInpatient.IntroduceLetterNo));
        Check("IntroduceLetterDate", !string.IsNullOrWhiteSpace(encInpatient.IntroduceLetterDate));
        Check("IntroduceLetterExpireDate", !string.IsNullOrWhiteSpace(encInpatient.IntroduceLetterExpireDate));
        if (!IsDayCareAdmission)
            Check("DepositAmount", encInpatient.DepositAmount > 0);
        Check("CompanionFullName", !string.IsNullOrWhiteSpace(encInpatient.CompanionFullName));
        Check("CompanionRelation", !string.IsNullOrWhiteSpace(encInpatient.CompanionRelation));
        Check("CompanionNationalCode", !string.IsNullOrWhiteSpace(encInpatient.CompanionNationalCode));
        Check("CompanionMobile", !string.IsNullOrWhiteSpace(encInpatient.CompanionMobile));
        Check("EmergencyContactName", !string.IsNullOrWhiteSpace(encInpatient.EmergencyContactName));
        Check("EmergencyContactRelation", !string.IsNullOrWhiteSpace(encInpatient.EmergencyContactRelation));
        Check("EmergencyContactMobile", !string.IsNullOrWhiteSpace(encInpatient.EmergencyContactMobile));
        Check("IsolationRequired", encInpatient.IsolationRequired);
        Check("IsolationType", encInpatient.IsolationType > 0);
        Check("PatientIdentificationBand", encInpatient.PatientIdentificationBand);
        Check("AllergyBand", encInpatient.AllergyBand);
        Check("HasBelongings", encInpatient.HasBelongings);
        Check("BelongingsDescription", !string.IsNullOrWhiteSpace(encInpatient.BelongingsDescription));

        if (!inpatientValid)
            isValid = false;
    }

    private void LoadInpatientBedDefinitions()
    {
        try
        {
            InpatientWardList = _bllInpatientBedSetting.WardCRUD(new InpWard { CRUD = 1 });
            InpatientRoomList = _bllInpatientBedSetting.RoomCRUD(new InpRoom { CRUD = 1 });
            InpatientBedList = _bllInpatientBedSetting.BedCRUD(new InpBed { CRUD = 1 });
        }
        catch
        {
            InpatientWardList = new();
            InpatientRoomList = new();
            InpatientBedList = new();
        }
    }

    protected void ShowBedAvailabilityPopup()
    {
        BuildBedAvailabilityRows();
        BedAvailabilityPopupVisible = true;
    }

    protected void BedAvailabilityPopupClosed()
    {
        BedAvailabilityPopupVisible = false;
    }

    private void BuildBedAvailabilityRows()
    {
        LoadInpatientBedDefinitions();
        var rows = new List<BedAvailabilityRow>();

        foreach (var ward in InpatientWardList.Where(w => w.IsActive).OrderBy(w => w.SortID).ThenBy(w => w.WardName))
        {
            var rooms = InpatientRoomList.Where(r => r.WardID == ward.WardID).OrderBy(r => r.SortID).ThenBy(r => r.RoomNo).ToList();
            if (rooms.Count == 0)
            {
                rows.Add(new BedAvailabilityRow
                {
                    WardID = ward.WardID,
                    WardName = ward.WardName,
                    RoomName = "بدون اتاق تعریف‌شده",
                    StatusText = "تعریف نشده",
                    StatusCss = "secondary"
                });
                continue;
            }

            foreach (var room in rooms)
            {
                var beds = InpatientBedList.Where(b => b.RoomID == room.RoomID).ToList();
                var free = beds.Count(b => b.IsActive && b.BedStatus == 0);
                var occupied = beds.Count(b => b.IsActive && b.BedStatus == 1);
                var reserved = beds.Count(b => b.IsActive && b.BedStatus == 2);
                var blocked = beds.Count(b => !b.IsActive || b.BedStatus is 3 or 4 or 5);
                var total = beds.Count;

                var status = "خالی";
                var css = "success";

                if (!room.IsActive || total == 0 || blocked == total)
                {
                    status = "بلوکه/غیرفعال";
                    css = "secondary";
                }
                else if (free == 0)
                {
                    status = "پر";
                    css = "danger";
                }
                else if (occupied > 0 || reserved > 0 || blocked > 0)
                {
                    status = "نیمه‌پر";
                    css = "warning";
                }

                if (beds.Count == 0)
                {
                    rows.Add(new BedAvailabilityRow
                    {
                        WardID = ward.WardID,
                        WardName = ward.WardName,
                        RoomID = room.RoomID,
                        RoomName = string.IsNullOrWhiteSpace(room.RoomName) ? room.RoomNo : $"{room.RoomNo} - {room.RoomName}",
                        TotalBeds = total,
                        FreeBeds = free,
                        OccupiedBeds = occupied,
                        ReservedBeds = reserved,
                        BlockedBeds = blocked,
                        StatusText = status,
                        StatusCss = css
                    });

                    continue;
                }

                foreach (var bed in beds.OrderBy(b => b.SortID).ThenBy(b => b.BedNo))
                {
                    var bedStatusText = bed.BedStatus switch
                    {
                        0 when bed.IsActive => "خالی",
                        1 => "پر",
                        2 => "رزرو",
                        3 => "غیرفعال",
                        4 => "تعمیرات",
                        5 => "پاکسازی/بلوکه",
                        _ when !bed.IsActive => "غیرفعال",
                        _ => status
                    };

                    var bedStatusCss = bed.BedStatus switch
                    {
                        0 when bed.IsActive => "success",
                        1 => "danger",
                        2 => "warning",
                        3 or 4 or 5 => "secondary",
                        _ when !bed.IsActive => "secondary",
                        _ => css
                    };

                    rows.Add(new BedAvailabilityRow
                    {
                        WardID = ward.WardID,
                        WardName = ward.WardName,
                        RoomID = room.RoomID,
                        RoomName = string.IsNullOrWhiteSpace(room.RoomName) ? room.RoomNo : $"{room.RoomNo} - {room.RoomName}",
                        BedID = bed.BedID,
                        BedClassID = bed.BedClassID,
                        BedName = string.IsNullOrWhiteSpace(bed.BedName) ? bed.BedNo : $"{bed.BedNo} - {bed.BedName}",
                        TotalBeds = total,
                        FreeBeds = free,
                        OccupiedBeds = occupied,
                        ReservedBeds = reserved,
                        BlockedBeds = blocked,
                        StatusText = bedStatusText,
                        StatusCss = bedStatusCss,
                        CanSelect = bed.IsActive && bed.BedStatus == 0
                    });
                }
            }
        }

        BedAvailabilityRows = rows;
    }

    protected void SelectBedFromAvailability(BedAvailabilityRow row)
    {
        if (row == null || !row.CanSelect || row.BedID <= 0) return;

        encInpatient.WardID = row.WardID;
        encInpatient.RoomID = row.RoomID;
        encInpatient.BedID = row.BedID;
        encInpatient.BedClass = row.BedClassID;

        BedAvailabilityPopupVisible = false;
        StateHasChanged();
    }

    protected class BedAvailabilityRow
    {
        public int WardID { get; set; }
        public string WardName { get; set; } = "";
        public int RoomID { get; set; }
        public string RoomName { get; set; } = "";
        public int BedID { get; set; }
        public int BedClassID { get; set; }
        public string BedName { get; set; } = "";
        public int TotalBeds { get; set; }
        public int FreeBeds { get; set; }
        public int OccupiedBeds { get; set; }
        public int ReservedBeds { get; set; }
        public int BlockedBeds { get; set; }
        public string StatusText { get; set; } = "";
        public string StatusCss { get; set; } = "secondary";
        public bool CanSelect { get; set; }
    }

    protected void OnInpatientWardChanged(int wardID)
    {
        encInpatient.WardID = wardID;

        if (encInpatient.RoomID > 0 && !InpatientRoomList.Any(x => x.RoomID == encInpatient.RoomID && x.WardID == wardID))
        {
            encInpatient.RoomID = 0;
            encInpatient.BedID = 0;
            encInpatient.BedClass = 0;
        }

        StateHasChanged();
    }

    protected void OnInpatientRoomChanged(int roomID)
    {
        encInpatient.RoomID = roomID;

        var room = InpatientRoomList.FirstOrDefault(x => x.RoomID == roomID);
        if (room != null && encInpatient.WardID != room.WardID)
            encInpatient.WardID = room.WardID;

        if (encInpatient.BedID > 0 && !InpatientBedList.Any(x => x.BedID == encInpatient.BedID && x.RoomID == roomID))
        {
            encInpatient.BedID = 0;
            encInpatient.BedClass = 0;
        }

        StateHasChanged();
    }

    protected void OnInpatientBedChanged(int bedID)
    {
        encInpatient.BedID = bedID;

        var bed = InpatientBedList.FirstOrDefault(x => x.BedID == bedID);
        if (bed != null)
        {
            encInpatient.WardID = bed.WardID;
            encInpatient.RoomID = bed.RoomID;
            encInpatient.BedClass = bed.BedClassID;

            try
            {
                var policy = _bllEncInpatient.GetDepositPolicy(bed.BedID, bed.BedClassID);
                encInpatient.DepositRequired = policy.RequireDeposit;
                encInpatient.DepositAmount = policy.DepositAmount;
            }
            catch
            {
                // محاسبه ودیعه نباید انتخاب تخت را مختل کند.
            }
        }

        StateHasChanged();
    }

    private void LoadInpatientInfo()
    {
        if (!IsInpatientLikeAdmission || enc.EncID <= 0)
        {
            encInpatient = new BLL.Models.EncInpatient { EncID = enc.EncID };
            _loadedInpatientBedID = 0;
            return;
        }

        try
        {
            encInpatient = _bllEncInpatient.Load(enc.EncID);
            _loadedInpatientBedID = encInpatient.BedID;
        }
        catch
        {
            encInpatient = new BLL.Models.EncInpatient { EncID = enc.EncID };
            _loadedInpatientBedID = 0;
        }
    }

    private void SaveInpatientInfo()
    {
        if (!IsInpatientLikeAdmission || enc.EncID <= 0) return;

        var oldBedID = _loadedInpatientBedID;
        var newBedID = encInpatient.BedID;
        var policy = IsDayCareAdmission
            ? new BLL.Models.InpatientDepositPolicy { RequireDeposit = false, DepositAmount = 0, InitialEncStatus = 1, InitialBedStatus = 0, FinalEncStatus = 2 }
            : _bllEncInpatient.GetDepositPolicy(newBedID, encInpatient.BedClass);

        encInpatient.EncID = enc.EncID;
        ApplyDayCareAdmissionTypeByOprDate();
        encInpatient.CRUD = encInpatient.EncID > 0 ? 2 : 0;
        encInpatient.CenterID = _AppDataState.Center.CenterID > 0 ? _AppDataState.Center.CenterID : 1;
        encInpatient.UserPersID = _AppDataState.Oper.OperPersID;

        // در DayCare مرحله اول فقط پیش‌پذیرش و لیست انتظار است؛ تخت/صندلی در صفحه DayCare توسط منشی بخش انتخاب می‌شود.
        if (IsDayCareAdmission)
        {
            encInpatient.WardID = 0;
            encInpatient.RoomID = 0;
            encInpatient.BedID = 0;
            encInpatient.BedClass = 0;
            encInpatient.DepositRequired = false;
            encInpatient.DepositAmount = 0;
            encInpatient.PreAdmissionStatus = 1;
        }
        else
        {
            // ودیعه و وضعیت پیش‌پذیرش/پذیرش نهایی بر اساس تنظیمات
            encInpatient.DepositRequired = policy.RequireDeposit;
            if (encInpatient.DepositAmount <= 0)
                encInpatient.DepositAmount = policy.DepositAmount;
            encInpatient.PreAdmissionStatus = policy.InitialEncStatus;
            if (string.IsNullOrWhiteSpace(encInpatient.BedReservationDate))
                encInpatient.BedReservationDate = curDateTime;
            if (string.IsNullOrWhiteSpace(encInpatient.BedReservationExpireDate) && policy.ReservationExpireMinutes > 0)
                encInpatient.BedReservationExpireDate = curDateTime;
        }

        encInpatient = _bllEncInpatient.Save(encInpatient);

        try
        {
            // وضعیت Enc:
            // 21 = در انتظار پرداخت ودیعه / رزرو تخت
            // 23 = پذیرش نهایی بستری / فعال در بخش
            _bllEncInpatient.SetEncStatus(enc.EncID, policy.InitialEncStatus, _AppDataState.Oper.OperPersID);
            enc.EncStatus = policy.InitialEncStatus;
            _AppDataState.EncCur.EncStatus = policy.InitialEncStatus;

            if (!IsDayCareAdmission)
            {
                if (oldBedID > 0 && oldBedID != newBedID)
                    _bllEncInpatient.UpdateBedStatus(oldBedID, 0, _AppDataState.Oper.OperPersID); // آزاد

                if (newBedID > 0)
                    _bllEncInpatient.UpdateBedStatus(newBedID, policy.InitialBedStatus, _AppDataState.Oper.OperPersID); // 2 رزرو یا 1 اشغال

                _loadedInpatientBedID = newBedID;
                LoadInpatientBedDefinitions();
            }
        }
        catch
        {
            // ثبت پذیرش نباید به خاطر خطای بروزرسانی وضعیت تخت/EncStatus fail شود.
        }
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

        if (uiBirthDateRequired && string.IsNullOrWhiteSpace(enc.BirthDate))
        {
            RequiredErrorBirthDate = errorLClassLabel;
            isValid = false;
        }
        else if (!string.IsNullOrWhiteSpace(enc.BirthDate))
        {
            try
            {
                if (enc.BirthDate.Length < 10 || Convert.ToInt32(enc.BirthDate.Substring(0, 4)) < 1300 || _BirthDateDiff < 0)
                {
                    RequiredErrorBirthDate = errorLClassLabel;
                    isValid = false;
                }
            }
            catch
            {
                RequiredErrorBirthDate = errorLClassLabel;
                isValid = false;
            }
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

        ValidateInpatientRequired(ref isValid);

        return isValid;
    }

    #endregion

    #region FormSetting

    private readonly int _FormID = 1;
    private readonly int _DayCareFormID = 102;
    private readonly int _InpatientMainFormID = 103;
    private readonly int _OperationAdmissionFormID = 104;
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
        // پروفایل چیدمان/نمایش فرم پذیرش بر اساس نوع پذیرش.
        // اگر پروفایل اختصاصی در دیتابیس تعریف نشده باشد، برای حفظ روال قبلی به FormID=1 برمی‌گردیم.
        var formID = ResolveAdmissionMainFormID();
        _dtFormSetting = _bllFormSetting.FormSettingLoad(formID);
        if (_dtFormSetting.Rows.Count == 0 && formID != _FormID)
            _dtFormSetting = _bllFormSetting.FormSettingLoad(_FormID);
        FormSettingUI();
    }

    private int ResolveAdmissionMainFormID()
    {
        if (IsDayCareAdmission) return _DayCareFormID;
        if (IsInpatientAdmission) return _InpatientMainFormID;
        if (_AppDataState.DS.ModID == 3) return _OperationAdmissionFormID;
        return _FormID;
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

            UiDefaultValue = 0;
            if (row["DefaultValue"] != DBNull.Value && int.TryParse(row["DefaultValue"]?.ToString(), out var defaultValue))
                UiDefaultValue = defaultValue;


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