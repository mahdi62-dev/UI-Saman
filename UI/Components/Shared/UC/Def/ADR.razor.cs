using BLL.Models;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Shared.UC.Def;

public partial class ADR : ComponentBase
{
    protected AD _ad = new();
    protected List<AD> _adList = new();


    protected BLL.Models.ADR _adr = new();

    protected List<BLL.Models.ADR> _adrList = new();

    protected BLL.ADR _bllADR = new();


    protected bool _ReadOnly, _IsEnableSave, _IsEnableChkDisable, _IsEnableName;
    private IGrid MyGrid { get; set; }
    protected ElementReference _gridHost;
    protected int _GridPageSize { get; set; } = 10;
    private bool _GridPageSizeUpdatePending = true;
    private IReadOnlyList<object> SelectedGridRows { get; set; }
    [Parameter] public int ADID { get; set; }
    [Parameter] public int Val1 { get; set; }

    protected override void OnInitialized()
    {
        _adList = _bllADR.GetAdList(ADID);

        if (ADID > 0)
        {
            _ad.ID = _adList.Find(ad => ad.ID == ADID).ID;
            _ad.DName = _adList.Find(ad => ad.ID == ADID).DName;

            SelectAdChanged(_ad);
        }

        _IsEnableSave = false;
    }


    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender || _GridPageSizeUpdatePending)
        {
            _GridPageSizeUpdatePending = false;
            await UpdateGridPageSizeAsync();
            await FixGridHeightAsync();
        }
    }

    private async Task FixGridHeightAsync()
    {
        try
        {
            await JSRuntime.InvokeVoidAsync("eval", @"
                (() => {
                    const host = document.querySelector('.adr-grid-scroll');
                    if (!host) return;
                    const grid = host.querySelector('.dxbl-grid') || host.querySelector('[class*=""grid""]');
                    if (!grid) return;

                    const fix = () => {
                        grid.style.height = '100%';
                        grid.style.minHeight = '0';
                    };
                    fix();

                    if (!host._adrRo) {
                        host._adrRo = new ResizeObserver(fix);
                        host._adrRo.observe(host);
                    }
                })()");
        }
        catch
        {
            // اگر JS به هر دلیل انجام نشد، نادیده گرفته شود.
        }
    }

    private async Task UpdateGridPageSizeAsync()
    {
        try
        {
            var newPageSize = await JSRuntime.InvokeAsync<int>("eval", @"
                (() => {
                    const el = document.querySelector('.adr-grid-scroll');
                    if (!el) return 10;
                    const h = el.clientHeight || 0;
                    // فضای تقریبی Header + FilterRow + Pager گرید
                    const available = Math.max(0, h - 112);
                    const rowHeight = 32;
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
            // اگر اندازه‌گیری JS به هر دلیل انجام نشد، همان مقدار پیش‌فرض حفظ شود.
        }
    }

    private void RequestGridPageSizeUpdate()
    {
        _GridPageSizeUpdatePending = true;
    }

    protected void SelectAdChanged(AD a)
    {
        _adrList = new List<BLL.Models.ADR>();
        _adr = new BLL.Models.ADR();

        if (a == null)
            return;

        _adr.CRUD = 1;
        _adr.FuncType = 0;
        _adr.ADID = a.ID;
        _adr.Val1 = Val1;
        _adrList = _bllADR.ADRCRUD(_adr);
        // _adrList = _adrList.Where(r => r.isDisable == false).ToList(); 

        _IsEnableSave = false;
        _IsEnableName = false;
        _IsEnableChkDisable = false;
        RequestGridPageSizeUpdate();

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

        _adr = (BLL.Models.ADR)Select;

        if (_AppDataState.Oper.OperPersID == 1) _IsEnableName = true;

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
        if (_adr.ADID == 0)
        {
            _PopMsgBodyMessage = "لیست مورد نظر را انتخاب نمائید";
            _PopMsgHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopMsgVisible = true;

            return;
        }

        var adid = _adr.ADID;
        _adr = new BLL.Models.ADR();
        _adr.ADID = adid;
        _adr.Val1 = Val1;
        if (_adr.ADID != 53)
        {
            _adr.ID = _adrList.LastOrDefault().ID + 1;
            _IsEnableSave = true;
            _IsEnableName = true;
        }
    }

    protected void DoSave()
    {
        _adr.CRUD = 0;
        _adr.Val1 = Val1;
        _adrList = _bllADR.ADRCRUD(_adr);
        if (Val1 > 0)
        {
            _adrList = _adrList.Where(adr => adr.Val1 == Val1).ToList();
            _IsEnableSave = false;
        }
        RequestGridPageSizeUpdate();

        if (MyGrid != null)
        {
            MyGrid.ClearSelection();
            MyGrid.Reload();
        }
    }

    protected void DoDel()
    {
        if (ADID > 0 && _AppDataState.Oper.OperPersID != 1)
        {
            _PopMsgBodyMessage = "دسترسی ندارید";
            _PopMsgHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopMsgVisible = true;

            return;
        }

        _adr.CRUD = 4;
        _adrList = _bllADR.ADRCRUD(_adr);
        if (Val1 > 0) _adrList = _adrList.Where(adr => adr.Val1 == Val1).ToList();
        RequestGridPageSizeUpdate();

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