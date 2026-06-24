using BLL.Models;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Shared.UC.Def;

public partial class FormSetting : ComponentBase
{
    protected Form _form = new();
    protected List<Form> _formList = new();

    protected BLL.Models.FormSetting _formSetting = new();
    protected List<BLL.Models.FormSetting> _formSettingList = new();

    protected BLL.FormSetting _bllFormSetting = new();

    protected bool _ReadOnly, _IsEnableSave, _IsEnableChkDisable, _IsEnableFields;
    private IGrid MyGrid { get; set; }
    private IReadOnlyList<object> SelectedGridRows { get; set; }

    protected override void OnInitialized()
    {
        //_formList = _bllFormSetting.GetFormList();

        _IsEnableSave = false;
        _IsEnableFields = false;
        _IsEnableChkDisable = false;
    }

    protected void SelectFormChanged(Form f)
    {
        _formSettingList = new List<BLL.Models.FormSetting>();
        _formSetting = new BLL.Models.FormSetting();

        if (f == null)
            return;

        _formSetting.CRUD = 1;
        _formSetting.FuncType = 0;
        _formSetting.FormID = f.ID;
        //_formSettingList = _bllFormSetting.FormSettingCRUD(_formSetting);

        _IsEnableSave = false;
        _IsEnableFields = false;
        _IsEnableChkDisable = false;

        if (MyGrid != null)
        {
            MyGrid.ClearSelection();
            MyGrid.Reload();
        }
    }

    protected void OnSelectedDataItemChanged(object Select)
    {
        if (Select == null)
            return;

        _formSetting = (BLL.Models.FormSetting)Select;

        if (_AppDataState.Oper.OperPersID == 1) _IsEnableFields = true;

        _IsEnableSave = true;
        _IsEnableChkDisable = true;

        if (MyGrid != null)
        {
            MyGrid.ClearSelection();
            MyGrid.Reload();
        }
    }

    protected void DoNew()
    {
        if (_formSetting.FormID == 0)
        {
            _PopMsgBodyMessage = "فرم مورد نظر را انتخاب نمائید";
            _PopMsgHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopMsgVisible = true;

            return;
        }

        var formId = _formSetting.FormID;
        _formSetting = new BLL.Models.FormSetting();
        _formSetting.FormID = formId;
        _formSetting.ModID = 0;
        _formSetting.DepID = 0;
        _formSetting.UserPersID = 0;
        _formSetting.IsUI = true;
        _formSetting.FormSubID = 0;
        _formSetting.IsRequired = false;
        _formSetting.RecNo = _formSettingList.Any() ? _formSettingList.Max(x => x.RecNo) + 1 : 1;
        _formSetting.Visible = true;
        _formSetting.Enabled = true;
        _formSetting.ReadOnly = false;
        _formSetting.TabStop = true;
        _formSetting.IsDisable = false;
        _formSetting.Val1 = 0;
        _formSetting.CenterID = _AppDataState.Center.CenterID;

        _IsEnableSave = true;
        _IsEnableFields = true;
    }

    protected void DoSave()
    {
        _formSetting.CRUD = 0;
        //_formSettingList = _bllFormSetting.FormSettingCRUD(_formSetting);

        _IsEnableSave = false;

        if (MyGrid != null)
        {
            MyGrid.ClearSelection();
            MyGrid.Reload();
        }
    }

    protected void DoDel()
    {
        if (_AppDataState.Oper.OperPersID != 1)
        {
            _PopMsgBodyMessage = "دسترسی ندارید";
            _PopMsgHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopMsgVisible = true;

            return;
        }

        _formSetting.CRUD = 4;
        //_formSettingList = _bllFormSetting.FormSettingCRUD(_formSetting);

        if (MyGrid != null)
        {
            MyGrid.ClearSelection();
            MyGrid.Reload();
        }
    }


    #region PopMsg

    protected string _PopMsgBodyMessage { get; set; } = "";
    protected string _PopMsgHeaderText { get; set; } = "";
    protected string _ButtonText1 { get; set; } = "";
    protected bool _PopMsgVisible { get; set; }
    protected bool _IsWarningMessage { get; set; }

    protected void PopMsgClosed()
    {
        _PopMsgVisible = false;
    }

    #endregion

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}