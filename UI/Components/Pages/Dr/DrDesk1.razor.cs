using BLL.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;
using UI.Components.Shared.UC.Enc;
using DrDesk = BLL.DrDesk;

//using UI.Pages.Doc;


namespace UI.Components.Pages.Dr;

public partial class DrDesk1 : ComponentBase
{
    private readonly BLL.Attach _bllAttFile = new();

    private readonly string fileName = "Attach.pdf";
    protected Att _att = new();

    protected DrDesk _bllDrDesk = new();
    protected List<DrDeskEncDocuments> _DrDeskEncDocuments = new();

    protected List<DrDeskEncHistory> _DrDeskEncHistory = new();
    protected List<DrDeskEncServiceHistory> _DrDeskEncServiceHistory = new();

    protected int _drDeskID = 1;

    protected EncSidebar _encSidebar;
    protected SFHeartMD _md = new();
    protected bool _showAttFile;
    private bool _ShowSFForms;
    protected BLL.Models.DrDesk drDesk = new();
    protected BLL.Models.Enc enc = new();
    private byte[] filebyte;

    protected string PageTitle = "/ میز کار پزشک";

    //protected List<BLL.Models.Att> _AttFileList = new();
    protected string _PopupBodyMassage { get; set; }
    protected string _PopupHeaderText { get; set; }
    protected string _ButtonText1 { get; set; }
    protected bool _PopupDialogVisible { get; set; }
    protected bool _IsWarningMessage { get; set; }
    private int _SFRecID { get; set; }

    protected override void OnInitialized()
    {
        Load();
    }

    private void OnEncChanged()
    {
        Load();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender) Load();
    }

    private void Load()
    {
        //load sf from drdesk with out page
        _AppDataState.PageState = new PageState();

        drDesk.DrDeskID = _drDeskID;
        drDesk.EncID = _AppDataState.EncCur.EncID;
        drDesk.PatientID = _AppDataState.EncCur.PatientID;

        #region Encounter History

        drDesk.FuncType = 1;
        _DrDeskEncHistory = _bllDrDesk.DrDeskEncHistoryCRUD(drDesk);

        #endregion

        #region Documents

        drDesk.FuncType = 2;
        _DrDeskEncDocuments = _bllDrDesk.DrDeskEncDocumentsCRUD(drDesk);

        #endregion

        #region EncServiceHistoryFirst

        drDesk.FuncType = 4;
        _DrDeskEncServiceHistory = _bllDrDesk.DrDeskEncServiceHistoryCRUD(drDesk);

        #endregion
    }

    private void EncHistory(int encid)
    {
        drDesk.SFIDType = 0;
        drDesk.EncID = encid;
        drDesk.FuncType = 4;
        _DrDeskEncServiceHistory = _bllDrDesk.DrDeskEncServiceHistoryCRUD(drDesk);

        _AppDataState.EncCur.EncID = encid;
        _encSidebar.EncSearch(0);
    }

    private void DocumentHistoryClick(int id, bool isStandaloneAttachment)
    {
        if (isStandaloneAttachment)
            StandaloneAttachmentHistory(id);
        else
            EncSpecialFormHistory(id);
    }

    private void StandaloneAttachmentHistoryIfStandalone(bool isStandaloneAttachment, int attTagID)
    {
        if (isStandaloneAttachment)
            StandaloneAttachmentHistory(attTagID);
    }

    private void StandaloneAttachmentHistory(int attTagID)
    {
        drDesk.SFIDType = attTagID;
        drDesk.FuncType = 6;
        _DrDeskEncServiceHistory = _bllDrDesk.DrDeskStandaloneAttachmentHistoryCRUD(drDesk);
        _ShowSFForms = false;
        _showAttFile = false;
    }

    private void EncSpecialFormHistory(int sfId)
    {
        drDesk.SFIDType = sfId;
        drDesk.FuncType = 3;
        _DrDeskEncServiceHistory = _bllDrDesk.DrDeskEncServiceHistoryCRUD(drDesk);
        _ShowSFForms = false;
    }

    private void SpecialFormNew(int sfId, int isservice)
    {
        if (isservice == 1)
        {
            _PopupBodyMassage = "برای ثبت فرم از طریق ثبت خدمت اقدام فرمائید";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "تائید";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;

            return;
        }

        drDesk.SFIDType = sfId;
        _SFRecID = 0;
        _ShowSFForms = true;
    }

    private void SFShow(int ID, int sfTypeId)
    {
        drDesk.SFIDType = sfTypeId;
        _SFRecID = ID;
        _ShowSFForms = true;
    }

    private void AttShow(int tagID, int attID)
    {
        _showAttFile = false;
        _att = new Att();
        //_AttFileList = new();


        _att.CRUD = 1;
        _att.FuncType = 3;
        _att.EAID = attID;

        _att.EncID = 0;

        _att = _bllAttFile.AttFileCRUD(_att);
        _showAttFile = true;

        filebyte = _att.AttFile;
    }

    private async Task DownloadFileFromStream()
    {
        if (_att.AttFileContentType == "application/pdf")
        {
            var fileStream = GetFileStream();

            using var streamRef = new DotNetStreamReference(fileStream);

            await JS.InvokeVoidAsync("downloadFileFromStream", fileName, streamRef);
        }
    }

    private Stream GetFileStream()
    {
        var fileStream = new MemoryStream(filebyte);
        return fileStream;
    }

    protected void SFClose()
    {
        _ShowSFForms = false;
        Load();
    }

    private void PopupClosed()
    {
        _PopupDialogVisible = false;
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}