using System.Data;
using Microsoft.AspNetCore.Components;
using UI.APK;
using UI.Components.Shared.UC.Enc;

namespace UI.Components.Pages.Enc;

public partial class EncCur
{
    #region EncCur

    protected string PageTitle = "/ پروفایل";

    protected EncSidebar? _encSidebar;

    protected BLL.Enc _bllEnc = new();

    protected BLL.Models.Enc enc = new();

    //[Parameter] public string ReportName { get; set; }

    //bool _PopupShowReport = false;

    protected override void OnInitialized()
    {
        _AppDataState.EncState.PatientEditMode = false;
        _AppDataState.EncState.EncEditMode = false;

        if (_AppDataState.EncCur.EncID == 0)
            EncLast();
    }

    protected void EncLast()
    {
        EncNavigate(100);
    }

    private void EncNavigate(int FuncType)
    {
        var encIdOld = _AppDataState.EncCur.EncID;

        _AppDataState.EncCur = new BLL.Models.Enc();
        _AppDataState.EncCur.EncID = encIdOld;
        _AppDataState.EncCur.CRUD = 1;
        _AppDataState.EncCur.FuncType = FuncType;

        _AppDataState.EncCur = _bllEnc.EncCRUD(_AppDataState.EncCur);
    }

    protected void DoPaitentEdit()
    {
        if (_AppDataState.EncCur.EncID == 0) return;
        _AppDataState.EncState.PatientEditMode = true;
        _AppDataState.EncState.EncEditMode = false;

        NavigationManager.NavigateTo("Enc");
    }

    protected void DoEncEdit()
    {
        if (_AppDataState.EncCur.EncID == 0) return;
        _AppDataState.EncState.EncEditMode = true;
        _AppDataState.EncState.PatientEditMode = false;

        NavigationManager.NavigateTo("Enc");
    }

    protected void DoEncPrint()
    {
    }

    protected string _PopupBodyMassage { get; set; }
    protected string _PopupHeaderText { get; set; }
    protected string _ButtonText1 { get; set; }
    protected string _ButtonText2 { get; set; }
    protected bool _PopupDialogVisible { get; set; }
    protected bool _IsWarningMessage { get; set; }
    protected bool _PopupResult { get; set; }

    private DataTable _dtEncFinancial;

    protected void DoEncCancel()
    {
        if (_AppDataState.EncCur.EncStatus == 3 || _AppDataState.EncCur.EncStatus == 4)
        {
            _PopupBodyMassage = _AppDataState.EncCur.FirstName + " " + _AppDataState.EncCur.LastName +
                                "\n  ترخیص گردیده است";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;
            return;
        }

        if (_AppDataState.EncCur.EncStatus == 5)
        {
            _PopupBodyMassage = _AppDataState.EncCur.FirstName + " " + _AppDataState.EncCur.LastName +
                                "\n  کنسل گردیده است";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;
            return;
        }

        _dtEncFinancial = _bllEnc.GetEncFinancialData(_AppDataState.EncCur.EncID);
        var TotalPayAmount = Convert.ToInt64(_dtEncFinancial.Rows[0]["TotalPayAmount"]);
        var TotalDiscountAmount = Convert.ToInt64(_dtEncFinancial.Rows[0]["TotalDiscountAmount"]);
        var PageDrugCount = Convert.ToInt64(_dtEncFinancial.Rows[0]["PageDrugCount"]);


        if (TotalPayAmount > 0)
        {
            _PopupBodyMassage = _AppDataState.EncCur.FirstName + " " + _AppDataState.EncCur.LastName +
                                "\n  دارای پرداختی است لطفا تسویه فرمائید";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;
            return;
        }

        if (TotalDiscountAmount > 0)
        {
            _PopupBodyMassage = _AppDataState.EncCur.FirstName + " " + _AppDataState.EncCur.LastName +
                                "\n  دارای تخفیف است لطفا تسویه فرمائید";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;
            return;
        }

        if (PageDrugCount > 0)
        {
            _PopupBodyMassage = _AppDataState.EncCur.FirstName + " " + _AppDataState.EncCur.LastName +
                                "\n  دارای دارو و لوازم است لطفا حذف نمائید";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;
            return;
        }

        if (TotalDiscountAmount + TotalPayAmount + PageDrugCount > 0) return;

        if (_AppDataState.EncCur.EncStatus < 3)
        {
            _PopupBodyMassage = _AppDataState.EncCur.FirstName + " " + _AppDataState.EncCur.LastName +
                                "\n  کنسل گردد؟";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _ButtonText2 = "انصراف";
            _IsWarningMessage = false;
            _PopupDialogVisible = true;
        }
    }

    private void PopupClosed()
    {
        _PopupDialogVisible = false;

        if (!_PopupResult) return;

        _bllEnc.EncCancelSave(true, _AppDataState.EncCur.EncID, _AppDataState.Oper.OperPersID);
        _encSidebar.EncSearch(0);
    }

    #endregion


    #region Inject

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}