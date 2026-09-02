using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Shared.UC.Toolbar;

public partial class EncToolbar : ComponentBase
{
    private readonly BLL.EncToolbarAccessBLL _toolbarAccessBll = new();

    protected bool IsInpatientAdmissionToolbar => _AppDataState.DS.ModID == 1;
    protected bool IsDayCareAdmissionToolbar => _AppDataState.DS.ModID == 7;

    protected bool Can(string permissionKey)
    {
        if (!_AppDataState.HasPermission(permissionKey)) return false;
        return HasToolbarAccess(permissionKey);
    }

    private bool HasToolbarAccess(string permissionKey)
    {
        var modID = _AppDataState.DS.ModID;
        var depID = _AppDataState.DS.DepID;

        // اگر Context واحد هنوز از MP مشخص نشده باشد، روال قبلی حفظ شود.
        if (modID <= 0) return true;

        try
        {
            // بدون Cache تا بعد از ذخیره تنظیمات و ورود مجدد به EncCur، آخرین وضعیت اعمال شود.
            return _toolbarAccessBll.IsAllowed(modID, depID, permissionKey);
        }
        catch
        {
            // تنظیمات تولبار نباید باعث از کار افتادن تولبار شود.
            return true;
        }
    }

    protected void DoEncCur()
    {
        NavigationManager.NavigateTo("./EncCur");
    }

    protected void DoEncNew()
    {
        _AppDataState.EncState.Sch = null;
        if (IsDayCareAdmissionToolbar)
        {
            _AppDataState.DS.ModID = 7;
            _AppDataState.DS.DepID = 7;
            _AppDataState.NotifyStateChanged();
            NavigationManager.NavigateTo("./EncDayCare/data");
            return;
        }

        NavigationManager.NavigateTo("./Enc/data");
    }

    protected void DoDayCare()
    {
        _AppDataState.DS.ModID = 7;
        _AppDataState.DS.DepID = 7;
        _AppDataState.NotifyStateChanged();
        NavigationManager.NavigateTo("./DayCare");
    }

    protected void DoEncSearch()
    {
        NavigationManager.NavigateTo("./EncSearch");
    }

    protected void DoSch()
    {
        _AppDataState.EncState.Sch = null;
        NavigationManager.NavigateTo("./Sch");
    }

    protected void DoPage()
    {
        if (_AppDataState.EncCur.EncID == 0) return;
        NavigationManager.NavigateTo("./Page");
    }

    protected void DoDrug()
    {
        if (_AppDataState.EncCur.EncID == 0) return;
        NavigationManager.NavigateTo("./Drug");
    }

    protected void DoDrDesk()
    {
        NavigationManager.NavigateTo("./DrDesk1");
    }

    protected void DoWebPanel()
    {
        NavigationManager.NavigateTo("./WebPanel");
    }

    protected void DoAttach()
    {
        NavigationManager.NavigateTo("./Attach");
    }

    protected void DoLabAnswer()
    {
        NavigationManager.NavigateTo("./LabAnswer");
    }

    protected void DoLabHistory()
    {
        if (_AppDataState.EncCur.EncID == 0) return;
        NavigationManager.NavigateTo("./LabHistory");
    }

    #region inject

    [Inject] private IJSRuntime JSRuntime { get; set; }
    [Inject] protected NavigationManager NavigationManager { get; set; }
    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}
