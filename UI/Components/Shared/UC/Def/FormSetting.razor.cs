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
    protected ElementReference _gridHost;
    protected int _GridPageSize { get; set; } = 10;
    private bool _GridPageSizeUpdatePending = true;
    protected bool Can(string permissionKey) => _AppDataState.HasPermission(permissionKey);
    private IReadOnlyList<object> SelectedGridRows { get; set; } = new List<object>();

    protected override void OnInitialized()
    {
        LoadFormList();

        _IsEnableSave = false;
        _IsEnableFields = false;
        _IsEnableChkDisable = false;
    }


    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender || _GridPageSizeUpdatePending)
        {
            _GridPageSizeUpdatePending = false;
            await Task.Delay(120);
            await UpdateGridPageSizeAsync();
        }
    }

    private async Task UpdateGridPageSizeAsync()
    {
        try
        {
            var newPageSize = await JSRuntime.InvokeAsync<int>("eval", @"
                (() => {
                    const el = document.querySelector('.form-setting-grid-scroll');
                    if (!el) return 10;
                    const h = el.clientHeight || 0;
                    // فضای تقریبی Header + FilterRow + Pager گرید
                    const available = Math.max(0, h - 116);
                    const rowHeight = 28;
                    const rows = Math.floor(available / rowHeight);
                    return Math.max(5, Math.min(100, rows));
                })()");

            if (newPageSize > 0 && newPageSize != _GridPageSize)
            {
                _GridPageSize = newPageSize;
                StateHasChanged();
            }
        }
        catch
        {
            // اگر اندازه‌گیری JS انجام نشد، مقدار پیش‌فرض حفظ شود.
        }
    }

    private void RequestGridPageSizeUpdate()
    {
        _GridPageSizeUpdatePending = true;
    }

    protected void SelectFormChanged(Form f)
    {
        _formSettingList = new List<BLL.Models.FormSetting>();
        _formSetting = new BLL.Models.FormSetting();
        RequestGridPageSizeUpdate();

        if (f == null)
        {
            ResetButtons();
            RefreshGrid();
            return;
        }

        _form = f;
        LoadFormSetting(f.ID);
    }

    protected void OnSelectedDataItemChanged(object Select)
    {
        if (Select == null)
            return;

        _formSetting = Clone((BLL.Models.FormSetting)Select);

        _IsEnableFields = _AppDataState.Oper.OperPersID == 1;
        _IsEnableSave = true;
        _IsEnableChkDisable = true;
    }

    protected void DoNew()
    {
        if (_form.ID == 0)
        {
            ShowMessage("فرم مورد نظر را انتخاب نمائید");
            return;
        }

        _formSetting = new BLL.Models.FormSetting
        {
            CRUD = 0,
            FuncType = 0,
            ID = 0,
            FormID = _form.ID,
            ModID = _AppDataState.DS.ModID,
            DepID = _AppDataState.DS.DepID,
            UserPersID = _AppDataState.Oper.OperPersID,
            IsUI = true,
            FormSubID = 0,
            IsRequired = false,
            RecNo = _formSettingList.Any() ? _formSettingList.Max(x => x.RecNo) + 1 : 1,
            Visible = true,
            Enabled = true,
            ReadOnly = false,
            TabStop = true,
            IsDisable = false,
            Val1 = 0,
            CenterID = _AppDataState.Center.CenterID > 0 ? _AppDataState.Center.CenterID : 1
        };

        _IsEnableSave = true;
        _IsEnableFields = true;
        _IsEnableChkDisable = true;
    }

    protected void DoSave()
    {
        if (!CheckValidation()) return;

        try
        {
            _formSetting.CRUD = _formSetting.ID == 0 ? 0 : 2;
            _formSetting.ModID = _formSetting.ModID == 0 ? _AppDataState.DS.ModID : _formSetting.ModID;
            _formSetting.DepID = _formSetting.DepID == 0 ? _AppDataState.DS.DepID : _formSetting.DepID;
            _formSetting.UserPersID = _AppDataState.Oper.OperPersID;
            _formSetting.CenterID = _formSetting.CenterID == 0 ? (_AppDataState.Center.CenterID > 0 ? _AppDataState.Center.CenterID : 1) : _formSetting.CenterID;

            _formSettingList = _bllFormSetting.FormSettingCRUD(_formSetting);
            RequestGridPageSizeUpdate();

            ResetButtons();
            RefreshGrid();
            ShowMessage("اطلاعات با موفقیت ذخیره شد", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در ذخیره اطلاعات: " + ex.Message);
        }
    }

    protected void DoDel()
    {
        if (_AppDataState.Oper.OperPersID != 1)
        {
            ShowMessage("دسترسی ندارید");
            return;
        }

        if (_formSetting.ID == 0)
        {
            ShowMessage("رکورد مورد نظر را انتخاب نمائید");
            return;
        }

        try
        {
            _formSetting.CRUD = 4;
            _formSettingList = _bllFormSetting.FormSettingCRUD(_formSetting);
            RequestGridPageSizeUpdate();

            _formSetting = new BLL.Models.FormSetting { FormID = _form.ID };
            ResetButtons();
            RefreshGrid();
            ShowMessage("رکورد با موفقیت حذف شد", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در حذف اطلاعات: " + ex.Message);
        }
    }

    private void LoadFormList()
    {
        try
        {
            _formList = _bllFormSetting.GetFormList();
        }
        catch (Exception ex)
        {
            _formList = new List<Form>();
            ShowMessage("خطا در خواندن لیست فرم‌ها: " + ex.Message);
        }
    }

    private void LoadFormSetting(int formId)
    {
        if (formId == 0) return;

        _formSetting = new BLL.Models.FormSetting
        {
            CRUD = 1,
            FuncType = 0,
            FormID = formId
        };

        try
        {
            _formSettingList = _bllFormSetting.FormSettingCRUD(_formSetting);
            RequestGridPageSizeUpdate();
            _formSetting = new BLL.Models.FormSetting { FormID = formId };
            ResetButtons();
            RefreshGrid();
        }
        catch (Exception ex)
        {
            _formSettingList = new List<BLL.Models.FormSetting>();
            ShowMessage("خطا در خواندن تنظیمات فرم: " + ex.Message);
        }
    }

    private bool CheckValidation()
    {
        if (_formSetting.FormID == 0)
        {
            ShowMessage("فرم مورد نظر را انتخاب نمائید");
            return false;
        }

        if (_formSetting.FormUiID == 0)
        {
            ShowMessage("FormUiID را وارد نمائید");
            return false;
        }

        if (_formSetting.RecNo < 0)
        {
            ShowMessage("ترتیب نمایش معتبر نیست");
            return false;
        }

        var duplicateUi = _formSettingList.Any(x =>
            x.ID != _formSetting.ID &&
            x.FormID == _formSetting.FormID &&
            x.FormUiID == _formSetting.FormUiID);

        if (duplicateUi)
        {
            ShowMessage("برای این فرم، FormUiID تکراری است");
            return false;
        }

        return true;
    }

    private void ResetButtons()
    {
        _IsEnableSave = false;
        _IsEnableFields = false;
        _IsEnableChkDisable = false;
    }

    private void RefreshGrid()
    {
        RequestGridPageSizeUpdate();
        if (MyGrid == null) return;

        MyGrid.ClearSelection();
        MyGrid.Reload();
    }

    private static BLL.Models.FormSetting Clone(BLL.Models.FormSetting source)
    {
        return new BLL.Models.FormSetting
        {
            CRUD = source.CRUD,
            FuncType = source.FuncType,
            ID = source.ID,
            FormID = source.FormID,
            ModID = source.ModID,
            DepID = source.DepID,
            UserPersID = source.UserPersID,
            IsUI = source.IsUI,
            FormSubID = source.FormSubID,
            FormUiID = source.FormUiID,
            UiType = source.UiType,
            UiTypePrefix = source.UiTypePrefix,
            UiName = source.UiName,
            IsRequired = source.IsRequired,
            UiCaption = source.UiCaption,
            RecNo = source.RecNo,
            Visible = source.Visible,
            Enabled = source.Enabled,
            ReadOnly = source.ReadOnly,
            TabStop = source.TabStop,
            IsDisable = source.IsDisable,
            Val1 = source.Val1,
            ValStr1 = source.ValStr1,
            DefaultValue = source.DefaultValue,
            Explain = source.Explain,
            CenterID = source.CenterID
        };
    }

    private void ShowMessage(string message, bool isWarning = true)
    {
        _PopMsgBodyMessage = message;
        _PopMsgHeaderText = "پیام";
        _ButtonText1 = "تائید";
        _IsWarningMessage = isWarning;
        _PopMsgVisible = true;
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
