using API.APP;
using API.APP.HTML;
using APP;
using BLL.Models;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using UI.APK;
using UI.Components.Shared.UC.Enc;
using ADR = BLL.ADR;

namespace UI.Components.Pages.Attach;

public partial class Attach : ComponentBase
{
    private readonly BLL.Attach _bllAttFile = new();
    private readonly ImageLib _ImageLib = new();
    private readonly ImageLib _imgLib = new();
    protected HTML _appHtml = new();

    protected Att _att = new();

    //protected List<Att> _AttFileList = new();
    protected List<Att> _AttFileThumbnaiList = new();
    protected List<Att> _AttTagList = new();

    protected ADR _bllADR = new();
    protected EncSidebar _encSidebar;

    protected long _imageLimit, _pdfLimit;

    protected int _SelectedTagID;
    protected int _SelectedValueTag;
    protected List<BLL.Models.ADR> AdrAttFileSizeLimit = new();

    protected List<BLL.Models.ADR> AdrTagList = new();


    protected string fileupload = "";
    protected string imgSrc, _imageLimitMb = "", _pdfLimitMb = "";


    private MemoryStream ms = new();

    private DateTimeOffset? MyVal;

    protected string PageTitle = "/ Attach هوشمند";
    private IReadOnlyList<IBrowserFile> selectedFiles;
    [Parameter] public string Value { get; set; } = "0";

    protected string _PopupBodyMassage { get; set; }
    protected string _PopupHeaderText { get; set; }
    protected string _ButtonText1 { get; set; }
    protected string _ButtonText2 { get; set; } = null;
    protected bool _PopupDialogVisible { get; set; }
    protected bool _IsWarningMessage { get; set; }
    protected bool _PopupResult { get; set; }
    protected bool ShDate { get; set; } = true;


    private int SelectedFilesCount { get; set; }
    private bool UploadVisible { get; set; }

    private DxUpload MyUpload { get; set; }

    private void OnEncChanged()
    {
        OnInitialized();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender) _encSidebar.EncSearch(0);
    }

    protected override void OnInitialized()
    {
        AdrTagList = _bllADR.GetAdrList("AttFileTag", "ID <> -1 AND ID <> 100  AND isDisable = 0", "SortID");
        AdrAttFileSizeLimit = _bllADR.GetAdrList("AttFileSizeLimit", "ID <> 0");

        _imageLimit = Convert.ToInt64(AdrAttFileSizeLimit.FirstOrDefault(r => r.Name == "image/jpeg").Name2);
        _pdfLimit = Convert.ToInt64(AdrAttFileSizeLimit.FirstOrDefault(r => r.Name == "application/pdf").Name2);

        _imageLimitMb = AdrAttFileSizeLimit.FirstOrDefault(r => r.Name == "image/jpeg").Name3;
        _pdfLimitMb = AdrAttFileSizeLimit.FirstOrDefault(r => r.Name == "application/pdf").Name3;

        _AttFileThumbnaiList = new List<Att>();
        _att = new Att();

        _att.CRUD = 1;
        _att.FuncType = 2;
        if (Convert.ToInt32(Value) > 0) _AppDataState.EncCur.EncID = Convert.ToInt32(Value);
        Value = "0";
        _att.EncID = _AppDataState.EncCur.EncID;
        _AttFileThumbnaiList = _bllAttFile.AttListCRUD(_att);

        AttFileTagLoad();
    }


    private void AttFileTagLoad()
    {
        _att.CRUD = 1;
        _att.FuncType = 1;
        _att.EncID = _AppDataState.EncCur.EncID;
        _AttTagList = _bllAttFile.AttListCRUD(_att);
    }

    private void AttFileThumbnailLoad(int tagID)
    {
        _SelectedTagID = tagID;
        _att.CRUD = 1;
        _att.FuncType = 2;
        _att.EAID = 0;
        _att.AttTag = tagID;
        _att.EncID = _AppDataState.EncCur.EncID;

        _AttFileThumbnaiList = _bllAttFile.AttListCRUD(_att);

        OnValueChanged(tagID);
    }

    private void AttFileLoad(int EAID)
    {
        if (EAID > 0)
        {
            _att = new Att();
            _att.CRUD = 1;
            _att.EAID = EAID;
            _att.FuncType = 3;
            _att.EncID = _AppDataState.EncCur.EncID;

            _att = _bllAttFile.AttFileCRUD(_att);
        }
    }

    protected void DoNew()
    {
        if (!CheckValidation()) return;
    }

    protected void OnValueChanged(int tagid)
    {
        _SelectedValueTag = tagid;
        _att.AttTag = _SelectedValueTag;

        if (_SelectedValueTag == 0)
            fileupload = "";
        else
            fileupload = "fileupload";
    }

    protected void DoAttFileDel(int EAID)
    {
        if (EAID > 0)
        {
            var tag = _att.AttTag;
            _att = new Att();
            _att.CRUD = 4;
            _att.ActionType = 4;
            _att.EAID = EAID;
            _att.AttTag = tag;
            _att.EncID = _AppDataState.EncCur.EncID;
            _att.UserPersID = _AppDataState.Oper.OperPersID;
            _att.UserIP = _AppDataState.Oper.UserIP;
            _att.UserDeviceName = _AppDataState.Oper.UserDeviceName;

            _att = _bllAttFile.AttFileCRUD(_att);
        }

        AttFileTagLoad();
        AttFileThumbnailLoad(_att.AttTag);
        StateHasChanged();
    }

    public void SelectedFilesChanged(IEnumerable<UploadFileInfo> files)
    {
        if (!CheckValidation()) return;

        foreach (var file in files)
        {
            if (file.Type == "image/jpeg" && file.Size > _imageLimit)
            {
                _PopupBodyMassage = "سایز فایل" + " " + file.Name + " " + "\n" + "\nبزرگتر از " + " " + _imageLimitMb +
                                    " " + " مگابایت می باشد.";
                _PopupHeaderText = "مشکل در آپلود";
                _ButtonText1 = "تائید";
                _IsWarningMessage = true;
                _PopupDialogVisible = true;
                return;
            }

            if (file.Type == "application/pdf" && file.Size > _pdfLimit)
            {
                _PopupBodyMassage = "سایز فایل" + " " + file.Name + " " + "\n" + "\nبزرگتر از " + " " + _pdfLimitMb +
                                    " " + " مگابایت می باشد.";
                _PopupHeaderText = "مشکل در آپلود";
                _ButtonText1 = "تائید";
                _IsWarningMessage = true;
                _PopupDialogVisible = true;
                return;
            }
        }

        UploadVisible = files.ToList().Count > 0;

        SelectedFilesCount = files.ToList().Count;
    }

    protected string GetUploadUrl()
    {
        string date, note;
        var _sDate = new SDate();

        if (MyVal != null && !ShDate)
        {
            _att.Date = _sDate.MOffsetDate2S(MyVal); // + " " + "00:00";
            MyVal = null;
        }

        if (string.IsNullOrEmpty(_att.Date))
            date = " ";
        else
            date = _att.Date.Replace("/", "-");

        if (string.IsNullOrEmpty(_att.Note))
            note = " ";
        else
            note = _att.Note;

        var url = "api/Upload/Upload/1/" +
                  _AppDataState.EncCur.EncID + "/" +
                  _att.AttTag + "/" +
                  date + "/" +
                  note + "/" +
                  _att.OutOfCenter + "/" +
                  _imageLimit + "/" +
                  _pdfLimit + "/" +
                  _AppDataState.DS.DepID + "/" +
                  _AppDataState.Oper.OperPersID;


        return NavigationManager.ToAbsoluteUri(url).AbsoluteUri;
    }

    protected void OnFileUploaded()
    {
        SelectedFilesCount = 0;
        MyUpload.RemoveAllFiles();

        AttFileTagLoad();
        AttFileThumbnailLoad(_att.AttTag);
        _att.Date = null;
        _att.Note = null;
        _att.OutOfCenter = false;
        //Task.Delay(10000);
        UploadVisible = false;

        StateHasChanged();
    }


    private void PopupClosed()
    {
        _PopupDialogVisible = false;
        OnInitialized();
    }

    protected void SelectAdChanged(BLL.Models.ADR a)
    {
        if (a.ID == _att.AttTag)
            return;

        _att.CRUD = 2;
        _att.AttTag = a.ID;

        _bllAttFile.AttListCRUD(_att);

        OnInitialized();
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }
    [Inject] protected NavigationManager NavigationManager { get; set; }
    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion

    #region Validation

    protected string CaptionAttTagCss;

    protected bool CheckValidation()
    {
        var isValid = true;

        CaptionAttTagCss = "";
        var _ClassCaptionError = "badge bg-danger";


        if (_att.AttTag == 0)
        {
            CaptionAttTagCss = _appHtml.ClassChange(CaptionAttTagCss, _ClassCaptionError, true);

            isValid = false;
        }


        return isValid;
    }

    #endregion
}