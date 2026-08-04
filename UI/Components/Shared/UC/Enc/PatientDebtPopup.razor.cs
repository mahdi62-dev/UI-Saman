using BLL.Models;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;

namespace UI.Components.Shared.UC.Enc;

public partial class PatientDebtPopup : ComponentBase
{
    [Parameter] public bool Visible { get; set; }
    [Parameter] public EventCallback<bool> VisibleChanged { get; set; }
    [Parameter] public List<PatientDebt> Debts { get; set; } = new();
    [Parameter] public string Message { get; set; } = string.Empty;
    [Parameter] public bool ShowAdmissionDecision { get; set; }
    [Parameter] public EventCallback OnContinue { get; set; }
    [Parameter] public EventCallback OnCancel { get; set; }
    [Parameter] public EventCallback<int> OnSelectEnc { get; set; }

    private async Task Close()
    {
        Visible = false;
        await VisibleChanged.InvokeAsync(false);
    }

    private async Task PopupClosed()
    {
        Visible = false;
        await VisibleChanged.InvokeAsync(false);
    }

    private async Task ContinueAdmission()
    {
        // در حالت پذیرش، تصمیم باید اول به Parent برسد؛ Parent خودش Popup را می‌بندد و ادامه ذخیره را انجام می‌دهد.
        await OnContinue.InvokeAsync();
    }

    private async Task CancelAdmission()
    {
        await OnCancel.InvokeAsync();
    }

    private async Task DebtRowClick(GridRowClickEventArgs e)
    {
        // انتخاب اصلی با دکمه ردیف انجام می‌شود تا برای کاربر واضح باشد.
        // RowClick را نگه داشتیم تا کلیک روی خود ردیف هم همچنان کار کند.
        var encID = Convert.ToInt32(e.Grid.GetRowValue(e.VisibleIndex, "EncID"));
        await SelectEnc(encID);
    }

    private async Task SelectEnc(int encID)
    {
        await Close();
        await OnSelectEnc.InvokeAsync(encID);
    }
}
