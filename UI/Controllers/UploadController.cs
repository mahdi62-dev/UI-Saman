using System.Drawing;
using APP;
using BLL;
using BLL.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Mvc;
using UI.APK;

namespace UI.Controllers;

[Microsoft.AspNetCore.Mvc.Route("api/[controller]")]
public class UploadController : Controller
{
    private readonly Attach _bllAttFile = new();
    private readonly ImageLib _imgLib = new();
    protected Att _att = new();
    protected string imgSrc;
    private MemoryStream ms = new();
    [Inject] protected AppDataState _AppDataState { get; set; }

    [HttpPost]
    [Microsoft.AspNetCore.Mvc.Route(
        "Upload/{IDType}/{ID}/{TagID}/{Date}/{Note}/{OutOfCenter}/{imageLimit}/{pdfLimit}/{DepID}/{UserPersID}")]

    // "myFile" is the value of the Upload's "Name" property.
    public async Task<ActionResult> Upload(IFormFile myFile, int IDType, string ID, int TagID, string Date, string Note,
        bool OutOfCenter, long ImageLimit, long PdfLimit, int DepID, int UserPersID)
    {
        if (TagID == 0) return new EmptyResult();

        if (!string.IsNullOrEmpty(Date)) Date = Date.Replace("-", "/");

        if (myFile.ContentType == "image/jpeg" && myFile.Length <= ImageLimit)
            try
            {
                long fileSize;
                long maxAllowedSize = 15728640; //mega byte (1024 * 1024 * 15)

                byte[] fileByteArray = { };
                byte[] fileThumbnailByteArray = { };
                ms = new MemoryStream();

                _att.AttFileSize = (double)myFile.Length / 1048576;
                _att.FileName = myFile.FileName;
                _att.AttFileContentType = myFile.ContentType;

                var stream = myFile.OpenReadStream();
                await stream.CopyToAsync(ms);
                stream.Close();


                _att.AttFileType = 1;

                fileByteArray = ResizeImageByteArray(ms.ToArray());
                fileThumbnailByteArray = ResizeImageThumbnailByteArray(ms.ToArray());

                var base64 = Convert.ToBase64String(fileThumbnailByteArray);
                imgSrc = string.Format("data:image/jpeg;base64,{0}", base64);


                _att.CRUD = 0;
                _att.FuncType = 0;
                _att.EncID = Convert.ToInt32(ID);
                _att.DepID = DepID;
                _att.AttFile = fileByteArray;
                _att.AttFileThumbnail = fileThumbnailByteArray;
                _att.UserPersID = UserPersID;

                //-----------
                _att.AttTag = TagID;
                _att.Date = Date;
                _att.Note = Note;
                _att.OutOfCenter = OutOfCenter;

                _bllAttFile.AttListCRUD(_att);
            }
            catch
            {
                Response.StatusCode = 400;
            }

        if (myFile.ContentType == "application/pdf" && myFile.Length <= PdfLimit)
            try
            {
                long fileSize;
                long maxAllowedSize = 15728640; //mega byte (1024 * 1024 * 15)

                byte[] fileByteArray = { };
                byte[] fileThumbnailByteArray = { };
                ms = new MemoryStream();

                _att.AttFileSize = (double)myFile.Length / 1048576;
                _att.FileName = myFile.FileName;
                _att.AttFileContentType = myFile.ContentType;

                var stream = myFile.OpenReadStream();
                await stream.CopyToAsync(ms);
                stream.Close();

                _att.AttFileType = 2;
                fileByteArray = ms.ToArray();

                _att.CRUD = 0;
                _att.FuncType = 0;
                _att.EncID = Convert.ToInt32(ID);
                _att.DepID = DepID;
                _att.AttFile = fileByteArray;
                _att.AttFileThumbnail = fileThumbnailByteArray;
                _att.UserPersID = UserPersID;

                //-----------
                _att.AttTag = TagID;
                _att.Date = Date;
                _att.Note = Note;
                _att.OutOfCenter = OutOfCenter;

                _bllAttFile.AttListCRUD(_att);
            }
            catch
            {
                Response.StatusCode = 400;
            }

        return new EmptyResult();
    }

    #region Resize

    private byte[] ResizeImageByteArray(byte[] data)
    {
        var image = Image.FromStream(ms);
        image = EditEXIF(image);
        var myBitmap = (Bitmap)image;

        int standardW = 824, standardH = 1170;
        //int standardW = 842, standardH = 595;
        //int standardW = 595, standardH = 842;
        int w = 0, h = 0;

        var wi = image.Width;
        var hi = image.Height;

        //Landscape
        if (image.Width > image.Height && image.Width > standardW)
        {
            var percent = image.Width / (float)standardW;
            h = (int)(image.Height / percent);

            w = standardW;
            myBitmap = new Bitmap(myBitmap, w, h);
            // myBitmap.RotateFlip(RotateFlipType.Rotate270FlipNone);
        }

        if (image.Height > image.Width && image.Height > standardH)
        {
            var percent = image.Height / (float)standardH;
            w = (int)(image.Width / percent);

            h = standardH;

            myBitmap = new Bitmap(myBitmap, w, h);
        }

        if (image.Width == image.Height && image.Width > standardW)
        {
            var percent = image.Width / (float)standardW;
            h = (int)(image.Height / percent);

            w = standardW;
            myBitmap = new Bitmap(myBitmap, w, h);
        }

        return _imgLib.ComperessTifArrayFromBitmap(myBitmap);
    }

    private byte[] ResizeImageThumbnailByteArray(byte[] data)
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
}