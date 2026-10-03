using BLL.Models.SAC;

namespace UI.APK;

public class PermissionCatalogItem
{
    public int ActionID { get; set; }
    public string ActionName { get; set; } = "";
    public int ModID { get; set; }
    public string ActionNameEn { get; set; } = "";
    public int ParentID { get; set; }
    public int CenterID { get; set; } = 1;
    public string ResourceType { get; set; } = "";
    public string Route { get; set; } = "";
    public int DepID { get; set; }
    public int SortID { get; set; }
    public string IconCssClass { get; set; } = "";
    public string BannerImage { get; set; } = "";
}


public static class PermissionCatalog
{
    public const int RootID = 100000;
    public const int MPRootID = 110000;
    public const int PageRootID = 200000;
    public const int ToolbarRootID = 300000;
    public const int ActionRootID = 400000;

    public static List<PermissionCatalogItem> GetAll()
    {
        var list = new List<PermissionCatalogItem>
        {
            P(RootID, "سامان سلامت", "Root", 0, 0, "Root", sort: 0),
            P(MPRootID, "صفحه اصلی و منو", "MP.Root", RootID, 0, "Root", sort: 1),
            P(PageRootID, "صفحات", "Page.Root", RootID, 0, "Root", sort: 2),
            P(ToolbarRootID, "تولبارهای اصلی", "Toolbar.Root", RootID, 0, "Root", sort: 3),
            P(ActionRootID, "عملیات صفحات", "Action.Root", RootID, 0, "Root", sort: 4),

            // MP / NavMenu categories
            P(110100, "مدیریت کلینیک", "MP.Clinic", MPRootID, 9, "MenuGroup", icon: "menu-icon-clinic menu-icon menu-icon-large", banner: "images/banner/tab-clinic.jpg", sort: 10),
            P(110101, "پذیرش", "MP.Clinic.EncCur", 110100, 9, "MenuItem", "EncCur", 1, icon: "menu-icon-clinic", sort: 11),
            P(110102, "وقت دهی", "MP.Clinic.Sch", 110100, 9, "MenuItem", "Sch", 1, sort: 12),
            P(110103, "دسکتاپ پزشک", "MP.Clinic.DrDesk", 110100, 9, "MenuItem", "DrDesk1", 1, sort: 13),
            P(110104, "داشبورد پزشک", "MP.Clinic.DrDash", 110100, 1001, "MenuItem", "DrDash", 1, sort: 14),
            P(110105, "بایگانی الکترونیک", "MP.Clinic.AttachArchive", 110100, 9, "MenuItem", "Attach", 1, sort: 15),

            P(110200, "پذیرش و مدارک پزشکی", "MP.MedicalDocuments", MPRootID, 1, "MenuGroup", icon: "menu-icon-Medical-Documents menu-icon menu-icon-large", banner: "images/banner/tab-enc.jpg", sort: 20),
            P(110201, "پذیرش بستری", "MP.MedicalDocuments.Enc", 110200, 1, "MenuItem", "EncCur", 1, sort: 21),
            P(110203, "پذیرش DayCare", "MP.MedicalDocuments.DayCareAdmission", 110200, 7, "MenuItem", "EncDayCare", 7, sort: 22),
            P(110202, "بایگانی الکترونیک", "MP.MedicalDocuments.AttachArchive", 110200, 22, "MenuItem", "Attach", 1, sort: 23),

            P(110300, "پاراکلینیک", "MP.Paraclinic", MPRootID, 10, "MenuGroup", icon: "menu-icon-paraclinic menu-icon menu-icon-large", banner: "images/banner/tab-paraclinic.jpg", sort: 30),
            P(110301, "پذیرش", "MP.Paraclinic.Enc", 110300, 9, "MenuItem", "MP", 0, sort: 31),
            P(110302, "اتاق عمل", "MP.Paraclinic.OperationRoom", 110300, 3, "MenuItem", "MP", 0, sort: 32),
            P(110303, "آزمایشگاه", "MP.Paraclinic.Lab", 110300, 10, "MenuItem", "MP", 0, sort: 33),
            P(110304, "پاتولوژی", "MP.Paraclinic.Pathology", 110300, 11, "MenuItem", "MP", 0, sort: 34),
            P(110305, "PET Scan", "MP.Paraclinic.PetScan", 110300, 30, "MenuItem", "MP", 0, sort: 35),
            P(110306, "MRI", "MP.Paraclinic.MRI", 110300, 31, "MenuItem", "MP", 0, sort: 36),
            P(110307, "CT Scan", "MP.Paraclinic.CTScan", 110300, 32, "MenuItem", "MP", 0, sort: 37),
            P(110308, "تالیوم اسکن", "MP.Paraclinic.Thallium", 110300, 33, "MenuItem", "MP", 0, sort: 38),
            P(110309, "سونوگرافی", "MP.Paraclinic.Sonography", 110300, 34, "MenuItem", "MP", 0, sort: 39),
            P(110310, "رادیولوژی", "MP.Paraclinic.Radiology", 110300, 35, "MenuItem", "MP", 0, sort: 40),
            P(110311, "گاما اسکن", "MP.Paraclinic.GammaScan", 110300, 36, "MenuItem", "MP", 0, sort: 41),
            P(110312, "تراکم استخوان", "MP.Paraclinic.BoneDensity", 110300, 37, "MenuItem", "MP", 0, sort: 42),
            P(110313, "فیزیوتراپی", "MP.Paraclinic.Physiotherapy", 110300, 12, "MenuItem", "MP", 0, sort: 43),
            P(110314, "دندانپزشکی", "MP.Paraclinic.Dentistry", 110300, 14, "MenuItem", "MP", 0, sort: 44),
            P(110315, "دیالیز", "MP.Paraclinic.Dialysis", 110300, 15, "MenuItem", "MP", 0, sort: 45),
            P(110316, "مدیریت داروئی", "MP.Paraclinic.DrugManagement", 110300, 16, "MenuItem", "MP", 0, sort: 46),

            P(110400, "امورمالی", "MP.Financial", MPRootID, 2, "MenuGroup", icon: "menu-icon-financial menu-icon menu-icon-large", banner: "images/banner/tab-financial.jpg", sort: 50),
            P(110401, "صندوق", "MP.Financial.Cash", 110400, 2, "MenuItem", "CashHome", 3, sort: 51),
            P(110402, "ترخیص", "MP.Financial.Discharge", 110400, 6, "MenuItem", "Discharge", 6, sort: 52),
            P(110403, "تخفیفات و مددکاری", "MP.Financial.Discount", 110400, 17, "MenuItem", "MP", 0, sort: 53),
            P(110404, "درآمد و بیمه گری", "MP.Financial.IncomeInsurance", 110400, 18, "MenuItem", "MP", 0, sort: 54),
            P(110405, "انبار", "MP.Financial.Storage", 110400, 4, "MenuItem", "InvHome", 4, sort: 55),
            P(110406, "دیسکت بیمه", "MP.Financial.InsuranceDisk", 110400, 97, "MenuItem", "MP", 0, sort: 56),

            P(110500, "بستری", "MP.Inpatient", MPRootID, 8, "MenuGroup", icon: "menu-icon-inpatient menu-icon menu-icon-large", banner: "images/banner/tab-inpatient.jpg", sort: 60),
            P(110501, "اورژانس", "MP.Inpatient.Emergency", 110500, 20, "MenuItem", "MP", 0, sort: 61),
            P(110502, "بخش مراقبت روزانه", "MP.Inpatient.DayCare", 110500, 7, "MenuItem", "DayCare", 7, sort: 62),
            P(110503, "بخش بستری", "MP.Inpatient.Ward", 110500, 8, "MenuItem", "InpatientWard", 1, sort: 63),
            P(110504, "تغذیه", "MP.Inpatient.Nutrition", 110500, 21, "MenuItem", "MP", 0, sort: 64),
            P(110505, "مدارک پزشکی", "MP.Inpatient.MedicalRecords", 110500, 22, "MenuItem", "MP", 0, sort: 65),
            P(110506, "دفتر پرستاری", "MP.Inpatient.NursingOffice", 110500, 23, "MenuItem", "MP", 0, sort: 66),
            P(110507, "سوپروایزری تخت", "MP.Inpatient.BedSupervisor", 110500, 24, "MenuItem", "MP", 0, sort: 67),

            P(110600, "HERP", "MP.HERP", MPRootID, 25, "MenuGroup", icon: "menu-icon-herp menu-icon menu-icon-large", banner: "images/banner/tab-herp.jpg", sort: 70),
            P(110601, "سیستم پرسنلی", "MP.HERP.Personnel", 110600, 100, "MenuItem", "MP", 0, sort: 71),
            P(110602, "سیستم تایمکس", "MP.HERP.Timex", 110600, 105, "MenuItem", "MP", 0, sort: 72),
            P(110603, "سیستم حقوق و دستمزد", "MP.HERP.Payroll", 110600, 101, "MenuItem", "MP", 0, sort: 73),
            P(110604, "سیستم کارانه", "MP.HERP.Percase", 110600, 102, "MenuItem", "MP", 0, sort: 74),
            P(110605, "صندوق وام", "MP.HERP.Loan", 110600, 104, "MenuItem", "MP", 0, sort: 75),

            P(110700, "مدیریت HERP", "MP.Management", MPRootID, 25, "MenuGroup", icon: "menu-icon-mherp menu-icon menu-icon-large", banner: "images/banner/tab-management.jpg", sort: 80),
            P(110701, "مدیریت HIS", "MP.Management.HIS", 110700, 25, "MenuItem", "MP", 0, sort: 81),
            P(110702, "مدیریت ERP", "MP.Management.ERP", 110700, 25, "MenuItem", "MP", 0, sort: 82),
            P(110703, "مدیریت سیستم", "MP.Management.DefMain", 110700, 25, "MenuItem", "DefMain", 1, sort: 83),
            P(110704, "مدیریت دسترسی", "MP.Management.UserPermission", 110700, 26, "MenuItem", "UserPermission", 1, sort: 84),

            P(110800, "سامانه جامع مالی و حسابداری", "MP.Accounting", MPRootID, 30, "MenuGroup", icon: "menu-icon-finance menu-icon menu-icon-large", banner: "images/banner/tab-accounting.jpg", sort: 90),
            P(110801, "مدیریت ضمانت نامه", "MP.Accounting.Guarantee", 110800, 30, "MenuItem", "MP", 0, sort: 91),

            P(110900, "داشبورد هوشمند و ابزارها", "MP.DashboardTools", MPRootID, 99, "MenuGroup", icon: "menu-icon-dash-rep menu-icon menu-icon-large", banner: "images/banner/tab-dash.jpg", sort: 100),
            P(110901, "داشبورد پزشک", "MP.DashboardTools.DrDash", 110900, 1001, "MenuItem", "DrDash", 1, sort: 101),
            P(110902, "داشبورد مدیریت مراکز", "MP.DashboardTools.DashHome", 110900, 99, "MenuItem", "DashHome", 1, sort: 102),
            P(110903, "گزارشات تحلیلی", "MP.DashboardTools.ReportRun", 110900, 98, "MenuItem", "ReportRun", 1, sort: 103),
            P(110904, "سررسید", "MP.DashboardTools.Calendar", 110900, 107, "MenuItem", "Calendar", 1, sort: 104),

            // Pages
            P(200101, "مشاهده صفحه پروفایل پذیرش", "Page.EncCur.View", PageRootID, 9, "Page", "EncCur", 1, sort: 101),
            P(200102, "مشاهده صفحه پذیرش", "Page.Enc.View", PageRootID, 9, "Page", "Enc", 1, sort: 102),
            P(200103, "مشاهده صفحه وقت دهی", "Page.Sch.View", PageRootID, 9, "Page", "Sch", 1, sort: 103),
            P(200104, "مشاهده دسکتاپ پزشک", "Page.DrDesk.View", PageRootID, 9, "Page", "DrDesk1", 1, sort: 104),
            P(200105, "مشاهده مدارک/اتچ", "Page.Attach.View", PageRootID, 9, "Page", "Attach", 1, sort: 105),
            P(200106, "مشاهده جوابدهی آزمایشات", "Page.LabAnswer.View", PageRootID, 9, "Page", "LabAnswer", 1, sort: 106),
            P(200107, "مشاهده سوابق آزمایشات بیمار", "Page.LabHistory.View", PageRootID, 9, "Page", "LabHistory", 1, sort: 107),
            P(200108, "مشاهده صفحه بخش بستری", "Page.InpatientWard.View", PageRootID, 8, "Page", "InpatientWard", 1, sort: 108),
            P(200109, "مشاهده صفحه مراقبت روزانه", "Page.DayCare.View", PageRootID, 7, "Page", "DayCare", 7, sort: 109),
            P(200110, "مشاهده سوابق مراقبت روزانه", "Page.DayCareHistory.View", PageRootID, 7, "Page", "DayCareHistory", 7, sort: 110),
            P(200111, "مشاهده صف اتاق عمل", "Page.OperationRoom.View", PageRootID, 3, "Page", "OperationRoom", 2, sort: 111),
            P(200201, "مشاهده صندوق", "Page.CashHome.View", PageRootID, 2, "Page", "CashHome", 3, sort: 201),
            P(200203, "مشاهده صندوق بستری", "Page.CashEnc.View", PageRootID, 2, "Page", "CashEnc", 6, sort: 203),
            P(200202, "مشاهده صفحه ترخیص", "Page.Discharge.View", PageRootID, 6, "Page", "Discharge", 6, sort: 202),
            P(200301, "مشاهده انبار", "Page.InvHome.View", PageRootID, 4, "Page", "InvHome", 4, sort: 301),
            P(200401, "مشاهده تعاریف", "Page.DefMain.View", PageRootID, 25, "Page", "DefMain", 1, sort: 401),
            P(200402, "مشاهده تنظیمات فرم", "Page.FormSetting.View", PageRootID, 25, "Page", "FormSetting", 1, sort: 402),
            P(200403, "مشاهده مدیریت دسترسی", "Page.UserPermission.View", PageRootID, 26, "Page", "UserPermission", 1, sort: 403),
            P(200404, "مشاهده دسترسی گزارشات", "Page.ReportPermission.View", PageRootID, 26, "Page", "ReportPermission", 1, sort: 404),
            P(200501, "مشاهده گزارشات", "Page.ReportRun.View", PageRootID, 98, "Page", "ReportRun", 1, sort: 501),
            P(200601, "مشاهده سررسید", "Page.Calendar.View", PageRootID, 107, "Page", "Calendar", 1, sort: 601),

            // Enc top toolbar
            P(300100, "تولبار پذیرش", "Toolbar.Enc", ToolbarRootID, 9, "Toolbar", sort: 100),
            P(300101, "پروفایل پذیرش", "Toolbar.Enc.Profile", 300100, 9, "ToolbarItem", "EncCur", 1, sort: 101),
            P(300102, "پذیرش جدید", "Toolbar.Enc.New", 300100, 9, "ToolbarItem", "Enc/data", 1, sort: 102),
            P(300103, "ثبت سرویس", "Toolbar.Enc.Page", 300100, 9, "ToolbarItem", "Page", 1, sort: 103),
            P(300104, "نوبت دهی", "Toolbar.Enc.Sch", 300100, 9, "ToolbarItem", "Sch", 1, sort: 104),
            P(300105, "لیست مراجعین", "Toolbar.Enc.Search", 300100, 9, "ToolbarItem", "EncSearch", 1, sort: 105),
            P(300106, "اسکن مدارک", "Toolbar.Enc.Attach", 300100, 9, "ToolbarItem", "Attach", 1, sort: 106),
            P(300107, "دسکتاپ پزشک", "Toolbar.Enc.DrDesk", 300100, 9, "ToolbarItem", "DrDesk1", 1, sort: 107),
            P(300108, "Dr EMR", "Toolbar.Enc.WebPanel", 300100, 9, "ToolbarItem", "WebPanel", 1, sort: 108),
            P(300109, "جوابدهی آزمایشات", "Toolbar.Enc.LabAnswer", 300100, 9, "ToolbarItem", "LabAnswer", 1, sort: 109),
            P(300110, "سوابق آزمایشات بیمار", "Toolbar.Enc.LabHistory", 300100, 9, "ToolbarItem", "LabHistory", 1, sort: 110),

            P(300200, "تولبار صندوق", "Toolbar.Cash", ToolbarRootID, 2, "Toolbar", sort: 200),
            P(300201, "انتخاب صندوق", "Toolbar.Cash.Home", 300200, 2, "ToolbarItem", "CashHome", 3, sort: 201),
            P(300202, "صندوق سرپایی", "Toolbar.Cash.Page", 300200, 2, "ToolbarItem", "CashPage", 3, sort: 202),
            P(300203, "صندوق بستری", "Toolbar.Cash.Enc", 300200, 2, "ToolbarItem", "CashEnc", 3, sort: 203),
            P(300204, "صندوق متفرقه", "Toolbar.Cash.Other", 300200, 2, "ToolbarItem", "CashOther", 3, sort: 204),
            P(300205, "گزارش دریافت و پرداخت", "Toolbar.Cash.ReceiptSearch", 300200, 2, "ToolbarItem", "CashReceiptSearch", 3, sort: 205),
            P(300206, "کارکرد صندوق", "Toolbar.Cash.Report", 300200, 2, "ToolbarItem", "CashReport", 3, sort: 206),
            P(300207, "جستجوی قبض", "Toolbar.Cash.Search", 300200, 2, "ToolbarItem", "CashSearch", 3, sort: 207),
            P(300208, "تخفیفات و مددکاری بستری/DayCare", "Toolbar.Cash.Discount", 300200, 2, "ToolbarItem", "Discount/Inpatient", 3, sort: 208),
            P(300209, "ترخیص", "Toolbar.Cash.Discharge", 300200, 2, "ToolbarItem", "Discharge", 3, sort: 209),

            P(300300, "تولبار ترخیص", "Toolbar.Discharge", ToolbarRootID, 6, "Toolbar", sort: 300),
            P(300301, "ترخیص - بارگذاری", "Toolbar.Discharge.Refresh", 300300, 6, "ToolbarItem", "Discharge", 6, sort: 301),
            P(300302, "ترخیص - محاسبه مجدد", "Toolbar.Discharge.Calculate", 300300, 6, "ToolbarItem", "Discharge", 6, sort: 302),
            P(300303, "ترخیص - ترخیص نهایی", "Toolbar.Discharge.Finalize", 300300, 6, "ToolbarItem", "Discharge", 6, sort: 303),
            P(300304, "ترخیص - بازگشت از ترخیص", "Toolbar.Discharge.Return", 300300, 6, "ToolbarItem", "Discharge", 6, sort: 304),
            P(300305, "ترخیص - تغییر تاریخ ترخیص", "Toolbar.Discharge.ChangeEndDate", 300300, 6, "ToolbarItem", "Discharge", 6, sort: 305),
            P(300306, "ترخیص - چاپ صورتحساب", "Toolbar.Discharge.PrintBill", 300300, 6, "ToolbarItem", "Discharge", 6, sort: 306),
            P(300307, "ترخیص - پرونده بیمار", "Toolbar.Discharge.Profile", 300300, 6, "ToolbarItem", "EncCur", 6, sort: 307),
            P(300308, "ترخیص - چاپ دارو و لوازم", "Toolbar.Discharge.PrintDrug", 300300, 6, "ToolbarItem", "Discharge", 6, sort: 308),
            P(300309, "ترخیص - ذخیره تخفیف‌های صورتحساب", "Toolbar.Discharge.BillDiscount", 300300, 6, "ToolbarItem", "Discharge", 6, sort: 309),
            P(300310, "ترخیص - کنسلی بیمار", "Toolbar.Discharge.Cancel", 300300, 6, "ToolbarItem", "Discharge", 6, sort: 310),

            P(300600, "تولبار مراقبت روزانه", "Toolbar.DayCare", ToolbarRootID, 7, "Toolbar", sort: 600),
            P(300601, "مراقبت روزانه - بارگذاری", "Toolbar.DayCare.Refresh", 300600, 7, "ToolbarItem", "DayCare", 7, sort: 601),
            P(300602, "مراقبت روزانه - پیش‌پذیرش", "Toolbar.DayCare.NewAdmission", 300600, 7, "ToolbarItem", "EncDayCare", 7, sort: 602),
            P(300603, "مراقبت روزانه - پذیرش در بخش", "Toolbar.DayCare.AdmitToBed", 300600, 7, "ToolbarItem", "DayCare", 7, sort: 603),
            P(300604, "مراقبت روزانه - ثبت خدمت", "Toolbar.DayCare.Service", 300600, 7, "ToolbarItem", "Page", 7, sort: 604),
            P(300605, "مراقبت روزانه - پرونده بیمار", "Toolbar.DayCare.Profile", 300600, 7, "ToolbarItem", "EncCur", 7, sort: 605),
            P(300606, "مراقبت روزانه - سوابق بیماران", "Toolbar.DayCare.History", 300600, 7, "ToolbarItem", "DayCareHistory", 7, sort: 606),
            P(300607, "مراقبت روزانه - ثبت پرستاران شیفت", "Toolbar.DayCare.NurseTeam", 300600, 7, "ToolbarItem", "DayCare", 7, sort: 607),
            P(300608, "مراقبت روزانه - ارسال به صف ترخیص", "Toolbar.DayCare.Discharge", 300600, 7, "ToolbarItem", "DayCare", 7, sort: 608),

            P(300500, "تولبار بخش بستری", "Toolbar.InpatientWard", ToolbarRootID, 8, "Toolbar", sort: 500),
            P(300501, "بخش بستری - بارگذاری", "Toolbar.InpatientWard.Refresh", 300500, 8, "ToolbarItem", "InpatientWard", 1, sort: 501),
            P(300502, "بخش بستری - تایید نهایی پذیرش", "Toolbar.InpatientWard.FinalAdmission", 300500, 8, "ToolbarItem", "InpatientWard", 1, sort: 502),
            P(300509, "بخش بستری - ثبت خدمت", "Toolbar.InpatientWard.Service", 300500, 8, "ToolbarItem", "Page", 1, sort: 509),
            P(300503, "بخش بستری - دارو و لوازم", "Toolbar.InpatientWard.Drug", 300500, 8, "ToolbarItem", "Drug", 1, sort: 503),
            P(300504, "بخش بستری - اوردر پزشک", "Toolbar.InpatientWard.Order", 300500, 8, "ToolbarItem", "InpatientWard", 1, sort: 504),
            P(300505, "بخش بستری - علائم حیاتی", "Toolbar.InpatientWard.Vital", 300500, 8, "ToolbarItem", "InpatientWard", 1, sort: 505),
            P(300506, "بخش بستری - یادداشت پرستاری", "Toolbar.InpatientWard.NursingNote", 300500, 8, "ToolbarItem", "InpatientWard", 1, sort: 506),
            P(300507, "بخش بستری - جابجایی تخت", "Toolbar.InpatientWard.TransferBed", 300500, 8, "ToolbarItem", "InpatientWard", 1, sort: 507),
            P(300508, "بخش بستری - پرونده بیمار", "Toolbar.InpatientWard.Profile", 300500, 8, "ToolbarItem", "EncCur", 1, sort: 508),

            // Important page actions
            P(400100, "عملیات پذیرش", "Action.Enc", ActionRootID, 9, "ActionGroup", sort: 100),
            P(400101, "ذخیره پذیرش", "Enc.Save", 400100, 9, "Action", sort: 101),
            P(400102, "چاپ پذیرش", "Enc.Print", 400100, 9, "Action", sort: 102),
            P(400103, "بستن پذیرش", "Enc.Close", 400100, 9, "Action", sort: 103),
            P(400104, "جدید در لیست پذیرش", "EncCur.New", 400100, 9, "Action", sort: 104),
            P(400105, "چاپ لیست پذیرش", "EncCur.Print", 400100, 9, "Action", sort: 105),
            P(400106, "کنسلی بیمار", "EncCur.Cancel", 400100, 9, "Action", sort: 106),
            P(400107, "جستجوی پذیرش", "EncSearch.Search", 400100, 9, "Action", sort: 107),
            P(400108, "مشاهده وضعیت تخت‌ها در پذیرش بستری", "Enc.Inpatient.BedAvailability", 400100, 1, "Action", sort: 108),
            P(400109, "باز کردن قفل برگه خدمات", "Page.UnlockReadOnly", 400100, 9, "Action", sort: 109),

            P(400200, "عملیات تنظیمات", "Action.Def", ActionRootID, 25, "ActionGroup", sort: 200),
            P(400201, "ذخیره تنظیمات فرم", "FormSetting.Save", 400200, 25, "Action", sort: 201),
            P(400202, "حذف تنظیمات فرم", "FormSetting.Delete", 400200, 25, "Action", sort: 202),
            P(400203, "رکورد جدید تنظیمات فرم", "FormSetting.New", 400200, 25, "Action", sort: 203),
            P(400204, "ذخیره دسترسی کاربر", "UserPermission.Save", 400200, 26, "Action", sort: 204),
            P(400205, "ذخیره دسترسی گزارشات", "ReportPermission.Save", 400200, 26, "Action", sort: 205),
            P(400301, "ویرایش قبض‌های صندوق سرپایی", "Cash.PageReceipt.Edit", ActionRootID, 2, "Action", sort: 301),
            P(400312, "ثبت پرداخت صندوق بستری", "Cash.Enc.Save", ActionRootID, 2, "Action", sort: 312),
            P(400313, "ارسال درخواست ودیعه DayCare به صندوق", "DayCare.Deposit.Request", ActionRootID, 7, "Action", sort: 313),
            P(400314, "ثبت دریافت ودیعه بستری/DayCare در صندوق", "Cash.Enc.Deposit.Save", ActionRootID, 2, "Action", sort: 314),
            P(400318, "ثبت استرداد/عودت وجه بستری و DayCare", "Cash.Enc.Refund.Save", ActionRootID, 2, "Action", sort: 318),
            P(400319, "ویرایش قبض‌های صندوق بستری/DayCare", "Cash.Enc.Receipt.Edit", ActionRootID, 2, "Action", sort: 319),
            P(400320, "ایجاد برگه عمل", "OperationRoom.Page.New", ActionRootID, 3, "Action", sort: 320),
            P(400321, "ذخیره اطلاعات پایه عمل", "OperationRoom.PageOpr.Save", ActionRootID, 3, "Action", sort: 321),
            P(400315, "لغو درخواست ودیعه و آزادسازی تخت DayCare", "DayCare.Deposit.Cancel", ActionRootID, 7, "Action", sort: 315),
            P(400302, "ویرایش تخفیف‌های سرپایی", "Discount.PageDiscount.Edit", ActionRootID, 17, "Action", sort: 302),
            P(400316, "ثبت تخفیف بستری و DayCare", "Discount.Inpatient.Edit", ActionRootID, 17, "Action", sort: 316),
            P(400317, "کنسلی پذیرش DayCare از لیست انتظار", "DayCare.Waiting.Cancel", ActionRootID, 7, "Action", sort: 317),
            P(400303, "مشاهده سوابق بیماران DayCare", "DayCare.History.View", ActionRootID, 7, "Action", sort: 303),
            P(400304, "ذخیره پرستاران شیفت DayCare", "DayCare.NurseTeam.Save", ActionRootID, 7, "Action", sort: 304),
            P(400305, "ارسال بیمار DayCare به صف ترخیص", "DayCare.Discharge.Save", ActionRootID, 7, "Action", sort: 305),
            P(400306, "ترخیص نهایی بیمار", "Discharge.Finalize.Save", ActionRootID, 6, "Action", sort: 306),
            P(400307, "بازگشت بیمار از صف ترخیص", "Discharge.Return.Save", ActionRootID, 6, "Action", sort: 307),
            P(400308, "تغییر تاریخ ترخیص", "Discharge.ChangeEndDate.Save", ActionRootID, 6, "Action", sort: 308),
            P(400309, "ویرایش تخفیف‌های صورتحساب ترخیص", "Discharge.BillDiscount.Edit", ActionRootID, 6, "Action", sort: 309),
            P(400310, "ترخیص نهایی با بدهی", "Discharge.FinalizeWithDebt", ActionRootID, 6, "Action", sort: 310),
            P(400311, "کنسلی بیمار در ترخیص", "Discharge.Cancel.Save", ActionRootID, 6, "Action", sort: 311),
        };

        return list.OrderBy(p => p.SortID).ThenBy(p => p.ActionID).ToList();
    }

    public static List<PermissionCatalogItem> GetAllowedMenu(AppDataState appDataState)
    {
        var all = GetAll();
        var allowed = all
            .Where(p => p.ResourceType is "MenuGroup" or "MenuItem")
            .Where(p => p.ResourceType == "MenuGroup" || Can(appDataState, p))
            .ToList();

        var groupIds = allowed.Where(p => p.ResourceType == "MenuItem").Select(p => p.ParentID).Distinct().ToHashSet();
        return allowed
            .Where(p => p.ResourceType == "MenuItem" || groupIds.Contains(p.ActionID))
            .OrderBy(p => p.SortID).ThenBy(p => p.ActionID)
            .ToList();
    }

    public static List<PermissionCatalogItem> GetMpGroups(AppDataState appDataState)
    {
        return GetAllowedMenu(appDataState)
            .Where(p => p.ResourceType == "MenuGroup")
            .OrderBy(p => p.SortID)
            .ToList();
    }

    public static List<PermissionCatalogItem> GetMpItems(AppDataState appDataState, int parentID)
    {
        return GetAllowedMenu(appDataState)
            .Where(p => p.ParentID == parentID && p.ResourceType == "MenuItem")
            .OrderBy(p => p.SortID)
            .ToList();
    }

    public static bool Can(AppDataState appDataState, PermissionCatalogItem item)
        => appDataState.HasPermission(item.ActionNameEn) || appDataState.HasPermission(item.ActionID);

    public static List<SACPermissionSeedItem> GetSeedItems()
    {
        return GetAll()
            .Select(p => new SACPermissionSeedItem
            {
                ActionID = p.ActionID,
                ActionName = p.ActionName,
                ModID = p.ModID,
                ActionNameEn = p.ActionNameEn,
                ParentID = p.ParentID,
                CenterID = p.CenterID == 0 ? 1 : p.CenterID
            })
            .ToList();
    }

    private static PermissionCatalogItem P(
        int id,
        string fa,
        string key,
        int parent,
        int mod,
        string type,
        string route = "",
        int dep = 0,
        int center = 1,
        string icon = "",
        string banner = "",
        int sort = 0)
    {
        return new PermissionCatalogItem
        {
            ActionID = id,
            ActionName = fa,
            ActionNameEn = key,
            ParentID = parent,
            ModID = mod,
            CenterID = center,
            ResourceType = type,
            Route = route,
            DepID = dep,
            IconCssClass = icon,
            BannerImage = banner,
            SortID = sort
        };
    }
}
