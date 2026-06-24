using API.APP;
using BLL;
using BLL.Models;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Processing;
using UI.APK;
using Dep = BLL.Dep;
using EncChat = BLL.Models.Web.EncChat;
using EncInfo = BLL.EncInfo;

namespace UI.Components.Shared.UC.Web;

public partial class WebEnc : ComponentBase
{
    private readonly Attach _bllAttFile = new();
    private readonly byte[][] _byteFileArray = new byte[20][]; // تعریف آرایه‌ای با ۳ خانه

    private readonly SDate _sDate = new();

    private readonly Dictionary<int, (byte[] FileByte, string FileName, int FileSize, int FileType)> dicFile = new();

    private Att _att = new();

    protected Dep _bllDep = new();
    protected BLL.Web.EncChat _bllEncChat = new();
    protected EncInfo _bllEncInfo = new();
    protected BLL.Web.WebEnc _bllWebEnc = new();
    protected long _ChatID;
    protected string _cssbadge;
    protected EncChat _encChat = new();

    protected List<EncChat> _EncChatList = new();
    protected BLL.Models.EncInfo _encInfo = new();
    protected string _sdatetime, _sdatetimeStr;
    protected EncChat _sendChat = new();

    protected string _Text;
    protected BLL.Models.Web.WebEnc _webEnc = new();
    protected List<BLL.Models.Web.WebEnc> _WebEncList = new();
    protected BLL.Models.Web.WebEnc _webEncSelect = new();
    private DateTimeOffset? MyVal = new DateTimeOffset(DateTime.Today);

    private string SelectedImage;
    private bool ShowModal;
    protected BLL.Models.Web.WebEnc webenc = new();
    protected string _PopupHeaderText { get; set; } = null;
    protected string _ButtonText2 { get; set; } = null;
    protected bool _PopupDialogVisible { get; set; } = false;
    public EventCallback<string> SDateTimeChanged { get; set; }

    protected override void OnInitialized()
    {
        _AppDataState.Center.CenterID = _AppDataState.Center.CenterID;

        _AppDataState.DS.DepCur.DepID = _AppDataState.DS.DepID;
        _AppDataState.DS.DepCur = _bllDep.DepCRUD(_AppDataState.DS.DepCur);

        _sdatetime = _sDate.MOffsetDate2S(DateTimeOffset.Now);
        _sdatetimeStr = _sDate.ShamsiDateFullTextFromSDate(_sdatetime);

        Load();
    }

    public async Task SetSDateTime(DateTimeOffset? MDateTimeOffset)
    {
        _sdatetime = _sDate.MOffsetDate2S(MDateTimeOffset);
        _sdatetimeStr = _sDate.ShamsiDateFullTextFromSDate(_sdatetime);
        await SDateTimeChanged.InvokeAsync(_sdatetime);

        Load();
    }

    public void Load()
    {
        _EncChatList = new List<EncChat>();
        _encChat = new EncChat();
        _webEnc = new BLL.Models.Web.WebEnc();
        _webEncSelect = new BLL.Models.Web.WebEnc();

        _webEnc.CenterID = _AppDataState.Center.CenterID;
        _webEnc.CRUD = 1;

        _webEnc.StartDateRange1 = _sdatetime + " 00:00";
        _webEnc.StartDateRange2 = _sdatetime + " 23:59";
        //_webEnc.StartDateRange1 = _sDate.AddDateDay(_webEnc.StartDateRange1, -1) + " 00:00";

        _WebEncList = _bllWebEnc.WebEncCRUD(_webEnc);
    }

    public void DateNavigate(int day)
    {
        if (day == 0)
        {
            _sdatetime = _sDate.MOffsetDate2S(DateTimeOffset.Now);
            _sdatetimeStr = _sDate.ShamsiDateFullTextFromSDate(_sdatetime);
            MyVal = _sDate.S2MOffsetDate(_sdatetime);
        }

        if (day == -1)
        {
            _sdatetime = _sDate.AddDateDay(_sdatetime, -1);
            _sdatetimeStr = _sDate.ShamsiDateFullTextFromSDate(_sdatetime);
            MyVal = _sDate.S2MOffsetDate(_sdatetime);
        }

        if (day == 1)
        {
            _sdatetime = _sDate.AddDateDay(_sdatetime, 1);
            _sdatetimeStr = _sDate.ShamsiDateFullTextFromSDate(_sdatetime);
            MyVal = _sDate.S2MOffsetDate(_sdatetime);
        }

        Load();
    }

    private void ChatShow(BLL.Models.Web.WebEnc enc)
    {
        _webEncSelect = enc;
        EncChatLoad();
    }

    protected void EncChatLoad()
    {
        _encChat.CRUD = 1;
        _encChat.FuncType = 100;
        _encChat.MasterID = 2; //_AppDataState.Center.MasterID;
        _encChat.CenterID = _AppDataState.Center.CenterID;
        _encChat.WEncID = _webEncSelect.WEncID;
        _encChat.WProfileID = _webEncSelect.WProfileID;

        _EncChatList = _bllEncChat.EncChatCRUD(_encChat);

        _sendChat = new EncChat();
    }

    protected void Send()
    {
        _encChat = new EncChat();

        _encChat.CRUD = 0;
        _encChat.FuncType = 100;
        _encChat.MasterID = 2; //_AppDataState.Center.MasterID; 
        _encChat.CenterID = _AppDataState.Center.CenterID;
        _encChat.ChatText = _sendChat.ChatText;
        _encChat.WProfileID = _webEncSelect.WProfileID;
        _encChat.WEncID = _webEncSelect.WEncID;
        _encChat.ChatSide = 0;

        _EncChatList = _bllEncChat.EncChatCRUD(_encChat);

        _ChatID = _EncChatList.Last().ChatID;

        DoAttSave();
        ChatShow(_webEncSelect);
    }

    protected void DoAttSave()
    {
        foreach (var file in dicFile)
        {
            _att = new Att();

            _att.CRUD = 0;
            _att.FuncType = 0;
            _att.EncID = 0;
            _att.WEncID = _webEncSelect.WEncID;
            _att.FileName = file.Value.FileName;
            _att.AttFileSize = file.Value.FileSize;
            _att.DepID = 1000;
            _att.AttTag = -1;
            _att.AttFileType = file.Value.FileType;
            _att.AttFile = file.Value.FileByte;
            _att.Note = Convert.ToString(_ChatID);
            _att.UserPersID = 0;

            _bllAttFile.AttFilePortal(_att);
        }
    }

    private async Task OnFilesUploading(FilesUploadingEventArgs args)
    {
        for (var i = 0; i < args.Files.Count; i++)
        {
            var file = args.Files[i];
            // int fileSize = System.Convert.ToInt32( (double)file.Size / 1024 );
            var fileSize = (int)file.Size;
            var fileName = file.Name;
            var AttFileType = 0;

            if (file.Type == "image/jpeg" || file.Type == "image/png") AttFileType = 1;

            if (file.Type == "application/pdf") AttFileType = 2;

            var stream = file.OpenReadStream(fileSize);

            try
            {
                var totalBytesRead = 0;
                var bytesReadCount = 0;
                var FileBytes = new byte[fileSize];
                do
                {
                    bytesReadCount = await stream.ReadAsync(FileBytes, totalBytesRead, fileSize - totalBytesRead);
                    totalBytesRead += bytesReadCount;
                } while (bytesReadCount != 0);

                FileBytes = await ResizeAndCompressImageAsync(FileBytes);


                _byteFileArray[i] = FileBytes;
                dicFile.Add(i, (FileBytes, fileName, fileSize, AttFileType));
            }
            finally
            {
                stream?.Close();
            }

            Send();

            dicFile.Clear();
        }
    }

    public async Task<byte[]> ResizeAndCompressImageAsync(byte[] imageBytes, int width = 800, int height = 800,
        int quality = 50) //تنظیمات واتس اپ-85
    {
        using (var memoryStream = new MemoryStream(imageBytes))
        {
            using (var image = await Image.LoadAsync(memoryStream))
            {
                // تغییر اندازه تصویر با حفظ نسبت‌ها
                image.Mutate(x => x.Resize(new ResizeOptions
                {
                    Size = new Size(width, height),
                    Mode = ResizeMode.Max // حفظ نسبت ابعاد اصلی
                }));

                var encoder = new JpegEncoder
                {
                    Quality = quality
                };

                using (var compressedStream = new MemoryStream())
                {
                    await image.SaveAsync(compressedStream, encoder);
                    return compressedStream.ToArray();
                }
            }
        }
    }

    private void OpenModal(string imageUrl)
    {
        SelectedImage = imageUrl;
        ShowModal = true;
    }

    private void CloseModal(MouseEventArgs e)
    {
        ShowModal = false;
    }

    protected void Finish()
    {
        webenc.CRUD = 2;
        webenc.CenterID = _AppDataState.Center.CenterID;
        webenc.EncStatus = 4;
        webenc.WProfileID = _webEncSelect.WProfileID;
        webenc.WEncID = _webEncSelect.WEncID;

        _bllWebEnc.WebEncCRUD(webenc);

        Load();
    }

    protected void EncSave()
    {
        //EncID
    }

    private void OnTextChanged(string newValue)
    {
        Load();
        _WebEncList = _WebEncList.Where(enc => enc.FullName.Contains(newValue)).ToList();
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }

    [Inject] protected NavigationManager NavigationManager { get; set; }

    [Inject] protected AppDataState _AppDataState { get; set; }

    #endregion
}