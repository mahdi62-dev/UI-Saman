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
    public bool HasPermission(int permID)
    {
        if (dtSACUserPermission.Rows.Count == 0) return false;
        var rows = dtSACUserPermission.Select($"PermID = {permID}");
        return rows.Length > 0;
    }
}
