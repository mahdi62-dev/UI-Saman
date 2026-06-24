using Microsoft.AspNetCore.Components;
using UI.APK;
using UI.Components.Shared.UC.Enc;

namespace UI.Components.Pages.DrReport;

public partial class DrReport : ComponentBase
{
    protected int _DrReportID = 1;
    protected EncSidebar? _encSidebar;

    protected BLL.Models.Page _page = new();
    protected string PageTitle = "/ فرم جوابدهی";

    #region Inject

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion

    protected override void OnInitialized()
    {
    }
}