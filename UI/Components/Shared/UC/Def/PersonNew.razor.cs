using System.Data;
using System.Text.RegularExpressions;
using APP;
using BLL;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Shared.UC.Def;

public partial class PersonNew : ComponentBase, IDisposable
{
    private const string ExportFileName = "ExportResult";
    private readonly MaskValid _appMaskValid = new();
    private readonly BLL.ADR _bllADR = new();
    private readonly Dep _bllDep = new();

    protected Personnel _bllPersonnel = new();

    protected bool _IsEnabled;

    private BLL.Models.Personnel _Pers = new();

    protected List<BLL.Models.Personnel> _PersList = new();
    private List<BLL.Models.ADR> AdrAcademicLevelList = new();
    private List<BLL.Models.ADR> AdrBankList = new();
    private List<BLL.Models.ADR> AdrCityList = new();
    private List<BLL.Models.ADR> AdrContractTypeList = new();
    private List<BLL.Models.ADR> AdrDrExpertiseList = new();
    private List<BLL.Models.ADR> AdrDrExpertList = new();
    private List<BLL.Models.ADR> AdrDrLevelList = new();
    private List<BLL.Models.ADR> AdrDrRoleTypeList = new();
    private List<BLL.Models.ADR> AdrDrUiTypeList = new();

    private List<BLL.Models.ADR> AdrGenderList = new();
    private List<BLL.Models.ADR> AdrMaritalList = new();
    private List<BLL.Models.ADR> AdrPersTypeList = new();
    private List<BLL.Models.Dep> DepList = new();
    protected string errorLClassLabel = "badge bg-danger";
    protected string PageTitle = "/ پذیرش بیمار";
    protected string _PersonMessage = "";
    protected bool _PersonMessageIsError;
    protected bool _DuplicatePopupVisible;
    protected string _DuplicatePopupHeader = "کد ملی تکراری";
    protected string _DuplicatePopupMessage = "";
    private bool _HasDuplicateNationalCode;
    private string _DuplicateNationalCode = "";
    private int _messageVersion;
    private int _duplicatePopupVersion;
    private IGrid MyGrid { get; set; }
    private IReadOnlyList<object> SelectedGridRows { get; set; }

    protected override void OnInitialized()
    {
        FormSetting();

        _PersList = _bllPersonnel.GetPersListAll("PersID>0", "PersID");

        AdrGenderList = _bllADR.GetAdrListSP("Gender");
        AdrMaritalList = _bllADR.GetAdrListSP("MaritalStatus");
        AdrCityList = _bllADR.GetAdrListSP("City");
        AdrPersTypeList = _bllADR.GetAdrListSP("PersType");
        AdrContractTypeList = _bllADR.GetAdrListSP("ContractType");
        AdrBankList = _bllADR.GetAdrListSP("Bank");
        AdrDrRoleTypeList = _bllADR.GetAdrListSP("DrRoleType");
        AdrAcademicLevelList = _bllADR.GetAdrListSP("AcademicLevel");
        AdrDrExpertList = _bllADR.GetAdrListSP("Expert");
        AdrDrExpertiseList = _bllADR.GetAdrListSP("Expertise");
        AdrDrLevelList = _bllADR.GetAdrListSP("DrLevel");
        AdrDrUiTypeList = _bllADR.GetAdrListSP("DrUiType");
        DepList = _bllDep.GetDepList("ModID = " + _AppDataState.DS.ModID);
    }

    private void OnRowClick(GridRowClickEventArgs e)
    {
        ClearPersonMessage();
        ClearDuplicateNationalCodeState();
        _Pers.PersID = (int)e.Grid.GetRowValue(e.VisibleIndex, "PersID");

        if (_Pers is null || _Pers.PersID == 0) return;

        _Pers.CRUD = 1;
        _Pers = _bllPersonnel.PersCRUD(_Pers);

        _IsEnabled = true;
    }

    protected void DoNew()
    {
        ClearPersonMessage();
        ClearDuplicateNationalCodeState();
        _Pers = new BLL.Models.Personnel();
        _PersList = _bllPersonnel.GetPersListAll("PersID>0", "PersID");
        _IsEnabled = true;
    }


    protected void NationalCodeChanged(string value)
    {
        _Pers.NationalCode = value;

        if (!_IsEnabled) return;

        var nationalCode = (value ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(nationalCode) || nationalCode.Length < 10)
        {
            ClearDuplicateNationalCodeState();
            return;
        }

        CheckDuplicateNationalCode(nationalCode);
    }

    private bool CheckDuplicateNationalCode(string nationalCode)
    {
        nationalCode = (nationalCode ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(nationalCode)) return false;

        var duplicate = _bllPersonnel.GetPersByNationalCode(nationalCode, _Pers.PersID);
        if (duplicate == null || duplicate.PersID == 0)
        {
            ClearDuplicateNationalCodeState();
            return false;
        }

        _HasDuplicateNationalCode = true;
        _DuplicateNationalCode = nationalCode;
        RequiredErrorNationalCode = errorLClassLabel;

        var fullName = !string.IsNullOrWhiteSpace(duplicate.Name)
            ? duplicate.Name
            : string.Join(" ", new[] { duplicate.FirstName, duplicate.LastName }.Where(x => !string.IsNullOrWhiteSpace(x)));

        if (string.IsNullOrWhiteSpace(fullName))
            fullName = "بدون نام ثبت‌شده";

        _DuplicatePopupHeader = "کد ملی تکراری";
        _DuplicatePopupMessage = $"فرد مورد نظر با نام «{fullName}» و کد پرسنلی {duplicate.PersID} قبلاً تعریف شده است. امکان ذخیره پرسنل جدید با این کد ملی وجود ندارد.";
        _DuplicatePopupVisible = true;
        _ = AutoHideDuplicatePopupAsync(++_duplicatePopupVersion);

        _ = ShowPersonMessageAsync($"کد ملی {nationalCode} تکراری است و ذخیره انجام نمی‌شود.", true);
        StateHasChanged();
        return true;
    }

    private void ClearDuplicateNationalCodeState()
    {
        _HasDuplicateNationalCode = false;
        _DuplicateNationalCode = "";
    }

    private void ClearPersonMessage()
    {
        _messageVersion++;
        _PersonMessage = "";
        _PersonMessageIsError = false;
    }

    private async Task ShowPersonMessageAsync(string message, bool isError)
    {
        var version = ++_messageVersion;
        _PersonMessage = message;
        _PersonMessageIsError = isError;
        await InvokeAsync(StateHasChanged);

        await Task.Delay(5000);
        if (version != _messageVersion) return;

        _PersonMessage = "";
        _PersonMessageIsError = false;
        await InvokeAsync(StateHasChanged);
    }

    private async Task AutoHideDuplicatePopupAsync(int version)
    {
        await Task.Delay(5000);
        if (version != _duplicatePopupVersion) return;

        _DuplicatePopupVisible = false;
        await InvokeAsync(StateHasChanged);
    }

    protected void DuplicatePopupClosed()
    {
        _duplicatePopupVersion++;
        _DuplicatePopupVisible = false;
    }

    protected void DoSave()
    {
        var nationalCode = (_Pers.NationalCode ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(nationalCode) && CheckDuplicateNationalCode(nationalCode))
            return;

        if (_HasDuplicateNationalCode)
        {
            _ = ShowPersonMessageAsync("کد ملی تکراری است. لطفاً کد ملی را اصلاح کنید.", true);
            return;
        }

        if (!CheckValidation()) return;

        if (_Pers.PersID > 0 || _Pers.PersID == -1000)
            _Pers.CRUD = 2;
        else
            _Pers.CRUD = 0;

        _Pers.UserPersID = _AppDataState.Oper.OperPersID;
        _Pers = _bllPersonnel.PersCRUD(_Pers);
        _PersList = _bllPersonnel.GetPersListAll("PersID>0", "PersID");
        ClearDuplicateNationalCodeState();
        _ = ShowPersonMessageAsync("اطلاعات پرسنل با موفقیت ذخیره شد.", false);
        MyGrid?.Reload();

        //MyGrid.SetFocusedRowIndex();
    }

    private void ColumnChooserButton_Click()
    {
        MyGrid.ShowColumnChooser();
    }

    private async Task ExportXlsxItem_Click()
    {
        await MyGrid.ExportToXlsxAsync(ExportFileName);
    }

    public void Dispose()
    {
        _messageVersion++;
        _duplicatePopupVersion++;
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion

    #region Validation

    protected string
        RequiredErrorNationalCode,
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
        RequiredErrorFullNameEn,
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
        RequiredErrorRefPR,
        RequiredErrorPersType,
        RequiredErrorContractType,
        RequiredErrorBank,
        RequiredErrorBankAccountNumber,
        RequiredErrorDep,
        RequiredErrorAddressDetail,
        RequiredErrorResuName,
        RequiredErrorDrowssap,
        RequiredErrorRegNumber,
        RequiredErrorDrRole,
        RequiredErrorAcademicLevel,
        RequiredErrorDrExpert,
        RequiredErrorDrExpertise,
        RequiredErrorDrLevel,
        RequiredErrorDrUiType,
        RequiredErrorShareCount;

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
        RequiredErrorFullNameEn = "";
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

        RequiredErrorPersType = "";
        RequiredErrorContractType = "";
        RequiredErrorBank = "";
        RequiredErrorBankAccountNumber = "";
        RequiredErrorDep = "";
        RequiredErrorAddressDetail = "";
        RequiredErrorResuName = "";
        RequiredErrorDrowssap = "";
        RequiredErrorRegNumber = "";
        RequiredErrorDrRole = "";
        RequiredErrorAcademicLevel = "";
        RequiredErrorDrExpert = "";
        RequiredErrorDrExpertise = "";
        RequiredErrorDrLevel = "";
        RequiredErrorDrUiType = "";
        RequiredErrorShareCount = "";


        if (uiFirstNameRequired && string.IsNullOrEmpty(_Pers.FirstName))
        {
            RequiredErrorFirstName = errorLClassLabel;
            isValid = false;
        }

        if (uiLastNameRequired && string.IsNullOrEmpty(_Pers.LastName))
        {
            RequiredErrorLastName = errorLClassLabel;
            isValid = false;
        }

        if (uiFatherNameRequired && string.IsNullOrEmpty(_Pers.FatherName))
        {
            RequiredErrorFatherName = errorLClassLabel;
            isValid = false;
        }

        if (string.IsNullOrEmpty(_Pers.NationalCode) ||
            !_appMaskValid.NationalCodeCValidate(_Pers.NationalCode))
        {
            RequiredErrorNationalCode = errorLClassLabel;
            isValid = false;
        }

        return isValid;
    }

    #endregion

    #region FormSetting

    private readonly int _FormID = 500;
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
        uiFullNameEnCaption,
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
        uiDescriptionCaption,
        uiInsuranceTitleCaption,
        uiInsuranceCaption,
        uiInsuranceNumberCaption,
        uiInsurancePageNumberCaption,
        uiInsuranceExpireDateCaption,
        uiPresDateCaption,
        uiInsurance2Caption,
        uiInsuranceNumber2Caption,
        uiRefPRCaption,
        uiPersTypeCaption,
        uiContractTypeCaption,
        uiBankCaption,
        uiBankAccountNumberCaption,
        uiDepCaption,
        uiAddressDetailCaption,
        uiResuNameCaption,
        uiDrowssapCaption,
        uiIsDisableCaption,
        uiIsSalaryCaption,
        uiIsInsuranceCaption,
        uiIsPercaseCaption,
        uiRegNumberCaption,
        uiDrRoleCaption,
        uiAcademicLevelCaption,
        uiDrExpertCaption,
        uiDrExpertiseCaption,
        uiDrLevelCaption,
        uiDrUiTypeCaption,
        uiIsFullTimeCaption,
        uiShareCaption,
        uiShareCountCaption,
        uiSignTextEnCaption,
        uiSignTextFaCaption,
        uiDrIsPortalCaption,
        uiExplainCaption;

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
        uiDescriptionRequired,
        uiInsuranceTitleRequired,
        uiInsuranceRequired,
        uiInsuranceNumberRequired,
        uiInsurancePageNumberRequired,
        uiInsuranceExpireDateRequired,
        uiPresDateRequired,
        uiInsurance2Required,
        uiInsuranceNumber2Required,
        uiRefPRRequired,
        uiPersTypeRequired,
        uiContractTypeRequired,
        uiBankRequired,
        uiBankAccountNumberRequired,
        uiDepRequired,
        uiAddressDetailRequired,
        uiResuNameRequired,
        uiDrowssapRequired,
        uiIsDisableRequired,
        uiIsSalaryRequired,
        uiIsInsuranceRequired,
        uiIsPercaseRequired,
        uiFullNameEnRequired,
        uiDrRoleRequired,
        uiAcademicLevelRequired,
        uiDrExpertRequired,
        uiDrExpertiseRequired,
        uiDrLevelRequired,
        uiDrUiTypeRequired,
        uiIsFullTimeRequired,
        uiShareRequired,
        uiShareCountRequired,
        uiRegNumberRequired,
        uiSignTextEnRequired,
        uiSignTextFaRequired,
        uiDrIsPortalRequired,
        uiExplainRequired;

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
        uiFullNameEnVisible,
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
        uiDescriptionVisible,
        uiInsuranceTitleVisible,
        uiInsuranceVisible,
        uiInsuranceNumberVisible,
        uiInsurancePageNumberVisible,
        uiInsuranceExpireDateVisible,
        uiPresDateVisible,
        uiInsurance2Visible,
        uiInsuranceNumber2Visible,
        uiRefPRVisible,
        uiPersTypeVisible,
        uiContractTypeVisible,
        uiBankVisible,
        uiBankAccountNumberVisible,
        uiDepVisible,
        uiAddressDetailVisible,
        uiResuNameVisible,
        uiDrowssapVisible,
        uiIsDisableVisible,
        uiIsSalaryVisible,
        uiIsInsuranceVisible,
        uiIsPercaseVisible,
        uiDrRoleVisible,
        uiAcademicLevelVisible,
        uiDrExpertVisible,
        uiDrExpertiseVisible,
        uiDrLevelVisible,
        uiDrUiTypeVisible,
        uiIsFullTimeVisible,
        uiShareVisible,
        uiShareCountVisible,
        uiRegNumberVisible,
        uiSignTextEnVisible,
        uiSignTextFaVisible,
        uiDrIsPortalVisible,
        uiExplainVisible;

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


            if (UiName == "PersType")
            {
                uiPersTypeCaption = UiCaption;
                uiPersTypeRequired = UiRequired;
                uiPersTypeVisible = UiVisible;
            }

            if (UiName == "ContractType")
            {
                uiContractTypeCaption = UiCaption;
                uiContractTypeRequired = UiRequired;
                uiContractTypeVisible = UiVisible;
            }

            if (UiName == "Bank")
            {
                uiBankCaption = UiCaption;
                uiBankRequired = UiRequired;
                uiBankVisible = UiVisible;
            }

            if (UiName == "BankAccountNumber")
            {
                uiBankAccountNumberCaption = UiCaption;
                uiBankAccountNumberRequired = UiRequired;
                uiBankAccountNumberVisible = UiVisible;
            }

            if (UiName == "Dep")
            {
                uiDepCaption = UiCaption;
                uiDepRequired = UiRequired;
                uiDepVisible = UiVisible;
            }

            if (UiName == "AddressDetail")
            {
                uiAddressDetailCaption = UiCaption;
                uiAddressDetailRequired = UiRequired;
                uiAddressDetailVisible = UiVisible;
            }

            if (UiName == "ResuName")
            {
                uiResuNameCaption = UiCaption;
                uiResuNameRequired = UiRequired;
                uiResuNameVisible = UiVisible;
            }

            if (UiName == "Drowssap")
            {
                uiDrowssapCaption = UiCaption;
                uiDrowssapRequired = UiRequired;
                uiDrowssapVisible = UiVisible;
            }

            if (UiName == "IsDisable")
            {
                uiIsDisableCaption = UiCaption;
                uiIsDisableRequired = UiRequired;
                uiIsDisableVisible = UiVisible;
            }

            if (UiName == "IsSalary")
            {
                uiIsSalaryCaption = UiCaption;
                uiIsSalaryRequired = UiRequired;
                uiIsSalaryVisible = UiVisible;
            }

            if (UiName == "IsInsurance")
            {
                uiIsInsuranceCaption = UiCaption;
                uiIsInsuranceRequired = UiRequired;
                uiIsInsuranceVisible = UiVisible;
            }

            if (UiName == "DrRole")
            {
                uiDrRoleCaption = UiCaption;
                uiDrRoleRequired = UiRequired;
                uiDrRoleVisible = UiVisible;
            }

            if (UiName == "AcademicLevel")
            {
                uiAcademicLevelCaption = UiCaption;
                uiAcademicLevelRequired = UiRequired;
                uiAcademicLevelVisible = UiVisible;
            }

            if (UiName == "DrExpert")
            {
                uiDrExpertCaption = UiCaption;
                uiDrExpertRequired = UiRequired;
                uiDrExpertVisible = UiVisible;
            }

            if (UiName == "DrExpertise")
            {
                uiDrExpertiseCaption = UiCaption;
                uiDrExpertiseRequired = UiRequired;
                uiDrExpertiseVisible = UiVisible;
            }

            if (UiName == "DrLevel")
            {
                uiDrLevelCaption = UiCaption;
                uiDrLevelRequired = UiRequired;
                uiDrLevelVisible = UiVisible;
            }

            if (UiName == "DrUiType")
            {
                uiDrUiTypeCaption = UiCaption;
                uiDrUiTypeRequired = UiRequired;
                uiDrUiTypeVisible = UiVisible;
            }

            if (UiName == "IsFullTime")
            {
                uiIsFullTimeCaption = UiCaption;
                uiIsFullTimeRequired = UiRequired;
                uiIsFullTimeVisible = UiVisible;
            }

            if (UiName == "Share")
            {
                uiShareCaption = UiCaption;
                uiShareRequired = UiRequired;
                uiShareVisible = UiVisible;
            }

            if (UiName == "ShareCount")
            {
                uiShareCountCaption = UiCaption;
                uiShareCountRequired = UiRequired;
                uiShareCountVisible = UiVisible;
            }

            if (UiName == "RegNumber")
            {
                uiRegNumberCaption = UiCaption;
                uiRegNumberRequired = UiRequired;
                uiRegNumberVisible = UiVisible;
            }

            if (UiName == "IsPercase")
            {
                uiIsPercaseCaption = UiCaption;
                uiIsPercaseRequired = UiRequired;
                uiIsPercaseVisible = UiVisible;
            }

            if (UiName == "FullNameEn")
            {
                uiFullNameEnCaption = UiCaption;
                uiFullNameEnRequired = UiRequired;
                uiFullNameEnVisible = UiVisible;
            }

            if (UiName == "SignTextEn")
            {
                uiSignTextEnCaption = UiCaption;
                uiSignTextEnRequired = UiRequired;
                uiSignTextEnVisible = UiVisible;
            }

            if (UiName == "SignTextFa")
            {
                uiSignTextFaCaption = UiCaption;
                uiSignTextFaRequired = UiRequired;
                uiSignTextFaVisible = UiVisible;
            }

            if (UiName == "DrIsPortal")
            {
                uiDrIsPortalCaption = UiCaption;
                uiDrIsPortalRequired = UiRequired;
                uiDrIsPortalVisible = UiVisible;
            }

            if (UiName == "Explain")
            {
                uiExplainCaption = UiCaption;
                uiExplainRequired = UiRequired;
                uiExplainVisible = UiVisible;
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
        _Pers.NationalCode += KeyBoardEventHandler(e, regex);
        var a = _Pers.NationalCode;
    }

    #endregion
}