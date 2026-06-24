using System.Data;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;

namespace UI.Components.Shared.UC.CompareLabResults;

public partial class CompareLabResults : ComponentBase
{
    protected BLL.CompareLabResults _bllCompareLabResults = new();
    private DataTable CompareLR;
    private IGrid MyGrid { get; set; }
    private IReadOnlyList<object> SelectedGridRows { get; set; }
    protected string _PopupHeaderText { get; set; }

    [Parameter] public bool _PopupVisible { get; set; } = true;
    [Parameter] public int _PatientID { get; set; }

    protected override async Task OnInitializedAsync()
    {
        _PopupHeaderText = "Records of the patient's test results";
        if (_PatientID != 0) CompareLR = _bllCompareLabResults.CompareLabResultsCRUD(1, _PatientID);
    }


    protected void PopupClosed()
    {
        _PopupVisible = false;
    }
}