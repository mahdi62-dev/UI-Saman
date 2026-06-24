using System.Drawing;
using System.Drawing.Imaging;
using APP;
using BLL;
using BLL.Models;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using QRCoder;
using UI.APK;

namespace UI.Components.Shared.UC.Enc;

public partial class EncSidebar : ComponentBase
{
    #region Enc

    protected BLL.Enc _bllEnc = new();
    protected AppDataState _bllUser = new();

    private readonly BLL.Enc _bllEncList = new();
    private BLL.Models.Enc enc = new();
    private DxUpload MyUpload1 { get; set; }
    private bool UploadVisible1 { get; set; }

    [Parameter] public bool Enabled { get; set; } = true;

    [Parameter] public bool IsPage { get; set; }

    [Parameter] public bool IsDrDesk1 { get; set; }

    [Parameter] public bool IsEncCur { get; set; }

    [Parameter] public BLL.Models.Enc Enc { get; set; }

    [Parameter] public EventCallback<BLL.Models.Enc> EncChanged { get; set; }

    protected string QRCodeAttach { get; set; }
    private string QRByte = "";
    private int SelectedFilesCount { get; set; }

    protected Att _att = new();
    private readonly Attach _bllAttFile = new();

    public Task OnEncChanged()
    {
        EncPhotoLoad();
        return EncChanged.InvokeAsync(Enc);
    }

    protected override void OnInitialized()
    {
        if (_AppDataState.EncCur.EncID == 0)
        {
            EncNavigate(100); //EncLast
        }
        else
        {
            OnEncChanged();

            if (IsPage) PageList(_AppDataState.PageCur.PageCode);
        }

        QRCode();
    }

    protected void EncID_keyup(KeyboardEventArgs e)
    {
        if (e.Key == "Enter")
            EncSearch(0);
    }

    public void EncSearch(int encID)
    {
        if (!Enabled) return;

        var pageCode = 0;

        if (encID > 0) pageCode = _AppDataState.PageCur.PageCode;

        if (encID == 0) encID = _AppDataState.EncCur.EncID;

        _AppDataState.EncCur = new BLL.Models.Enc();

        _AppDataState.EncCur.CRUD = 1;
        _AppDataState.EncCur.EncID = encID;
        _AppDataState.EncCur = _bllEncList.EncCRUD(_AppDataState.EncCur);

        if (_AppDataState.EncCur.EncID == 0) EncNavigate(100); //EncLast

        if (IsPage) PageList(pageCode);

        QRCode();
        OnEncChanged();
        EncPhotoLoad();
    }

    public void EncNavigate(int FuncType)
    {
        if (!Enabled) return;

        var encIdOld = _AppDataState.EncCur.EncID;

        _AppDataState.EncCur = new BLL.Models.Enc();

        _AppDataState.EncCur.EncID = encIdOld;

        _AppDataState.EncCur.CRUD = 1;
        //_AppDataState.EncCur.ModID = _AppDataState.DS.ModID;
        _AppDataState.EncCur.FuncType = FuncType;

        _AppDataState.EncCur = _bllEnc.EncCRUD(_AppDataState.EncCur);
        QRCode();
        OnEncChanged();
        EncPhotoLoad();

        if (IsPage)
        {
            _AppDataState.PageCur = new BLL.Models.Page();
            PageList(_AppDataState.PageCur.PageCode);
        }
    }

    protected async void QRCode()
    {
        QRCodeAttach = _AppDataState.Center.IPServer + _AppDataState.EncCur.EncID;

        if (!string.IsNullOrEmpty(QRCodeAttach))
        {
            using MemoryStream ms = new();
            QRCodeGenerator qrCodeGenerate = new();
            var qrCodeData = qrCodeGenerate.CreateQrCode(QRCodeAttach, QRCodeGenerator.ECCLevel.Q);
            QRCode qrCode = new(qrCodeData);
            using var qrBitMap = qrCode.GetGraphic(20);
            qrBitMap.Save(ms, ImageFormat.Png);
            var base64 = Convert.ToBase64String(ms.ToArray());
            QRByte = string.Format("data:image/png;base64,{0}", base64);
        }
    }

    private void EncPhotoLoad()
    {
        _att = new Att();

        _att.CRUD = 1;
        _att.FuncType = 2;
        _att.EAID = 0;
        _att.AttTag = 100;
        _att.PatientID = _AppDataState.EncCur.PatientID;
        _att = _bllAttFile.AttListCRUD(_att).FirstOrDefault();

        if (_att != null) _AppDataState.EncCur.EncPhoto = _att.AttFileThumbnail1;
    }

    private MemoryStream ms = new();
    private readonly ImageLib _imgLib = new();

    private async Task OnFilesUploading(FilesUploadingEventArgs args)
    {
        _att = new Att();
        ms = new MemoryStream();

        foreach (var file in args.Files)
        {
            await file.OpenReadStream(file.Size).CopyToAsync(ms);

            long fileSize;
            long maxAllowedSize = 15728640; //mega byte (1024 * 1024 * 15)
            byte[] fileByteArray = { };

            _att.AttFileSize = (double)file.Size / 1048576;
            _att.FileName = file.Name;
            _att.AttFileContentType = file.Type;

            var stream = file.OpenReadStream();
            await stream.CopyToAsync(ms);
            stream.Close();

            _att.AttFileType = 1;

            fileByteArray = ResizeImageByteArray(ms.ToArray());

            _att.CRUD = 0;
            _att.FuncType = 0;
            _att.PatientID = _AppDataState.EncCur.PatientID;
            _att.DepID = _AppDataState.DS.DepID;
            _att.AttFile = fileByteArray;
            _att.AttFileThumbnail = fileByteArray;

            _att.UserPersID = _AppDataState.Oper.OperPersID;
            //-----------
            _att.AttTag = 100;
            _att.Date = "";
            _att.Note = "";
            _att.OutOfCenter = false;

            _bllAttFile.AttListCRUD(_att);
            await InvokeAsync(StateHasChanged);
        }

        EncPhotoLoad();
    }

    private byte[] ResizeImageByteArray(byte[] data)
    {
        var image = Image.FromStream(ms);
        image = EditEXIF(image);
        var myBitmap = (Bitmap)image;

        int standardW = 165, standardH = 117;
        int w = 0, h = 0;

        //Landscape
        if (image.Width > image.Height && image.Width > standardW)
        {
            var percent = image.Width / (float)standardW;
            h = (int)(image.Height / percent);

            w = standardW;
            myBitmap = _imgLib.ResizeBitmap(myBitmap, w, h);
            // myBitmap.RotateFlip(RotateFlipType.Rotate90FlipY);
        }
        else
        {
            var percent = image.Height / (float)standardH;
            w = (int)(image.Width / percent);

            h = standardH;
            myBitmap = _imgLib.ResizeBitmap(myBitmap, w, h);
        }

        return _imgLib.ComperessTifArrayFromBitmap(myBitmap);
    }

    protected Image EditEXIF(Image img)
    {
        if (Array.IndexOf(img.PropertyIdList, 274) > -1)
        {
            var orientation = (int)img.GetPropertyItem(274).Value[0];
            switch (orientation)
            {
                case 1:
                    // No rotation required.
                    break;
                case 2:
                    img.RotateFlip(RotateFlipType.RotateNoneFlipX);
                    break;
                case 3:
                    img.RotateFlip(RotateFlipType.Rotate180FlipNone);
                    break;
                case 4:
                    img.RotateFlip(RotateFlipType.Rotate180FlipX);
                    break;
                case 5:
                    img.RotateFlip(RotateFlipType.Rotate90FlipX);
                    break;
                case 6:
                    img.RotateFlip(RotateFlipType.Rotate90FlipNone);
                    break;
                case 7:
                    img.RotateFlip(RotateFlipType.Rotate270FlipX);
                    break;
                case 8:
                    img.RotateFlip(RotateFlipType.Rotate270FlipNone);
                    break;
            }

            // This EXIF data is now invalid and should be removed.
            img.RemovePropertyItem(274);
        }

        return img;
    }

    #endregion

    #region Page

    private readonly BLL.Page _bllPage = new();

    private List<BLL.Models.Page> _pageList = new();
    private int _pageRecNo;
    protected string _PopupBodyMassage, _PopupHeaderText, _ButtonText1;
    protected bool _PopupDialogVisible { get; set; }
    protected bool _IsWarningMessage { get; set; }


    [Parameter] public BLL.Models.Page Page { get; set; }

    [Parameter] public EventCallback<BLL.Models.Page> PageChanged { get; set; }

    public Task OnPageChanged()
    {
        Page = _AppDataState.PageCur;
        OnPageDataChanged();
        return PageChanged.InvokeAsync(Page);
    }

    [Parameter] public EventCallback PageDataChanged { get; set; }

    private Task OnPageDataChanged()
    {
        return PageDataChanged.InvokeAsync(Page);
    }

    public void PageList(int PageCode)
    {
        _AppDataState.PageCur = new BLL.Models.Page();

        _AppDataState.PageCur.EncID = _AppDataState.EncCur.EncID;

        _AppDataState.PageCur.ModID = _AppDataState.DS.ModID;
        _AppDataState.PageCur.DepID = _AppDataState.DS.DepID;

        _pageList = _bllPage.PageList(_AppDataState.PageCur);

        if (_pageList.Count > 0)
        {
            if (PageCode == 0)
            {
                _pageRecNo = _pageList.Count - 1;
                PageNavigate(100); // PageLast
            }

            else
            {
                if (_pageList.Where(Page => Page.PageCode == PageCode).FirstOrDefault() != null)
                {
                    _AppDataState.PageCur = _pageList.Where(Page => Page.PageCode == PageCode).FirstOrDefault();
                    _pageRecNo = _pageList.FindIndex(p => p.PageID == _AppDataState.PageCur.PageID);
                }
                else
                {
                    _pageRecNo = _pageList.Count - 1;
                    PageNavigate(100); // PageLast
                }
            }
        }
        else
        {
            _AppDataState.PageCur = new BLL.Models.Page();
        }

        OnPageChanged();
    }

    protected void PageCode_keyup(KeyboardEventArgs e)
    {
        if (e.Key == "Enter")
            PageSearch();
    }

    protected void PageSearch()
    {
        if (!Enabled) return;

        var pageCodeOld = _AppDataState.PageCur.PageCode; //For Search by PageCode
        if (pageCodeOld == 0) return;

        _AppDataState.PageCur = new BLL.Models.Page();

        _AppDataState.PageCur.PageCode = pageCodeOld;

        _AppDataState.PageCur.ModID = _AppDataState.DS.ModID;
        _AppDataState.PageCur.DepID = _AppDataState.DS.DepID;

        _pageList = _bllPage.PageList(_AppDataState.PageCur);

        if (_pageList.Count == 0 && pageCodeOld > 0)
        {
            _PopupBodyMassage = "برگه ای پیدا نشد";
            _PopupHeaderText = "پیام";
            _ButtonText1 = "OK";
            _IsWarningMessage = true;
            _PopupDialogVisible = true;

            return;
        }

        if (_pageList.Count > 0)
        {
            _pageRecNo = _pageList.Count - 1;
            PageNavigate(100); // PageLast

            EncSearch(_AppDataState.PageCur.EncID);
        }
    }

    private void PageNavigate(int FuncType)
    {
        if (!Enabled) return;


        if (FuncType == 100) //PageLast
        {
            _pageRecNo = _pageList.Count - 1;
            _AppDataState.PageCur = _pageList[_pageRecNo];
            OnPageChanged();
            return;
        }

        if (FuncType == 103) //PageFirst
        {
            _pageRecNo = 0;
            _AppDataState.PageCur = _pageList[_pageRecNo];
            OnPageChanged();
            return;
        }

        if (FuncType == 101 && _pageRecNo + 1 <= _pageList.Count - 1) //PageNext
        {
            _pageRecNo = _pageRecNo + 1;
            _AppDataState.PageCur = _pageList[_pageRecNo];
            OnPageChanged();
            return;
        }

        if (FuncType == 102 && _pageRecNo - 1 >= 0) //PagePre
        {
            _pageRecNo = _pageRecNo - 1;
            _AppDataState.PageCur = _pageList[_pageRecNo];
            OnPageChanged();
        }
    }

    protected void PopupClosed()
    {
        _PopupDialogVisible = false;
        EncNavigate(100); //EncLast
    }

    public void PageNew(BLL.Models.Page page)
    {
        Page = page;
        _AppDataState.PageCur = page;
    }

    #endregion

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}