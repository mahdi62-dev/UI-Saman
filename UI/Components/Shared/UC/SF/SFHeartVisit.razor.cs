using BLL.Models;
using Microsoft.AspNetCore.Components;

namespace UI.Components.Shared.UC.SF;

public partial class SFHeartVisit : ComponentBase
{
    [Parameter] public VisitItem _VisitItem { get; set; } = new();

    protected override void OnInitialized()
    {
    }
}