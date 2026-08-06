using System.Data;
using BLL.Models;

namespace UI.APK;

/// <summary>
/// State مشترک کل اپلیکیشن — بهینه‌شده
/// تغییرات:
/// 1. افزودن OnChange event برای notify کنترل‌شده
/// 2. استفاده از property به جای field عمومی برای مدل‌های مهم
/// 3. حذف DataTable عمومی (جایگزین با کش)
/// </summary>
public class AppDataState
{
    // ───── event برای اطلاع‌رسانی تغییر state ─────
    public event Action? OnChange;

    // ───── State های اصلی ─────
    public bool IsDevMode     { get; set; } = false;
    public bool IsLoggedIn    { get; set; } = false;
    public bool IsMobileLayout{ get; set; } = false;
    public bool IsPageUnlockedForEdit { get; set; } = false;
    public HashSet<int> UnlockedPageIDs { get; set; } = new();

    // ───── موجودیت‌های اصلی ─────
    public Oper   Oper       { get; set; } = new();
    public Center Center     { get; set; } = new();
    public DS     DS         { get; set; } = new();
    public Page   PageCur    { get; set; } = new();

    private Enc _encCur = new();
    public Enc EncCur
    {
        get => _encCur;
        set
        {
            _encCur = value;
            NotifyStateChanged(); // Header را notify کن
        }
    }

    public EncState     EncState   { get; set; } = new();
    public DrState      DrState    { get; set; } = new();
    public PageState    PageState  { get; set; } = new();
    public InvStorage   InvStorage { get; set; } = new();

    // DataTable دسترسی کاربر — فقط یک‌بار لود می‌شود
    public DataTable dtSACUserPermission { get; set; } = new();

    // ───── متدهای کمکی ─────

    public void SetEnc(Enc enc)
    {
        _encCur = enc;
        NotifyStateChanged();
    }

    public void SetModID(int modID)
    {
        DS.ModID = modID;
        NotifyStateChanged();
    }

    public void NotifyStateChanged() => OnChange?.Invoke();

    // ───── بررسی دسترسی کاربر ─────
    public bool HasPermission(int actionID)
    {
        if (Oper.OperPersID == 1) return true;
        if (dtSACUserPermission.Rows.Count == 0) return false;
        if (!dtSACUserPermission.Columns.Contains("ActionID")) return false;

        var rows = dtSACUserPermission.Select($"ActionID = {actionID}");
        return rows.Length > 0;
    }

    public bool HasPermission(int modID, int actionID)
    {
        if (Oper.OperPersID == 1) return true;
        if (dtSACUserPermission.Rows.Count == 0) return false;
        if (!dtSACUserPermission.Columns.Contains("ModID") || !dtSACUserPermission.Columns.Contains("ActionID")) return false;

        var rows = dtSACUserPermission.Select($"ModID = {modID} AND ActionID = {actionID}");
        return rows.Length > 0;
    }

    public bool HasPermission(string actionNameEn)
    {
        if (Oper.OperPersID == 1) return true;
        if (string.IsNullOrWhiteSpace(actionNameEn)) return false;
        if (dtSACUserPermission.Rows.Count == 0) return false;
        if (!dtSACUserPermission.Columns.Contains("ActionNameEn")) return false;

        var safeKey = actionNameEn.Replace("'", "''");
        var rows = dtSACUserPermission.Select($"ActionNameEn = '{safeKey}'");
        return rows.Length > 0;
    }

    public bool HasPageDepAccess(int depID) => HasDepAccess("DepAccess.Page.", depID);

    public bool HasEncDepAccess(int depID) => HasDepAccess("DepAccess.Enc.", depID);

    private bool HasDepAccess(string prefix, int depID)
    {
        if (depID <= 0) return true;
        if (string.IsNullOrWhiteSpace(prefix)) return false;

        // برای admin اگر هیچ دسترسی بخشی به صورت صریح ثبت نشده باشد، همه بخش‌ها آزاد است.
        // اما اگر برای admin هم DepAccess تعریف شد، همان تنظیمات دقیق اعمال می‌شود.
        if (dtSACUserPermission.Rows.Count == 0 || !dtSACUserPermission.Columns.Contains("ActionNameEn"))
            return Oper.OperPersID == 1;

        var safePrefix = prefix.Replace("'", "''");
        var exactKey = (prefix + depID).Replace("'", "''");
        var depAccessRows = dtSACUserPermission.Select($"ActionNameEn LIKE '{safePrefix}%' ");

        if (Oper.OperPersID == 1 && depAccessRows.Length == 0)
            return true;

        var rows = dtSACUserPermission.Select($"ActionNameEn = '{exactKey}'");
        return rows.Length > 0;
    }
}

