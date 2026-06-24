using Blazor.DownloadFileFast.Interfaces;
using BLL.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Pages.Report;

public partial class ReportDef : ComponentBase
{
    protected List<ReportQuery> _bllReportList = new();

    protected BLL.Report _bllReportRun = new();
    protected string _RepID, _RepName;

    protected ReportQuery _Report = new();
    protected int _SelectedValueReport;
    private MemoryStream ms = new();
    protected string PageTitle = "/ گزارشات";

    protected string RequiredRepID, RequiredRepName;

    private IReadOnlyList<IBrowserFile> selectedFiles;
    protected bool Success;


    protected override void OnInitialized()
    {
        _Report.CRUD = 1;
        _Report.FuncType = 4;
        _bllReportList = _bllReportRun.GetReportList(_Report);
    }

    private async void OnInputFileChange(InputFileChangeEventArgs e)
    {
        if (string.IsNullOrEmpty(_RepID))
        {
            RequiredRepID = "badge bg-danger";
            return;
        }

        if (string.IsNullOrEmpty(_RepName))
        {
            RequiredRepName = "badge bg-danger";
            return;
        }

        selectedFiles = e.GetMultipleFiles();
        long fileSize;
        long maxAllowedSize = 15728640; //mega byte (1024 * 1024 * 15)

        byte[] fileByteArray = { };
        byte[] fileThumbnailByteArray = { };
        ms = new MemoryStream();
        foreach (var file in selectedFiles)
        {
            var stream = file.OpenReadStream(maxAllowedSize);
            await stream.CopyToAsync(ms);
            stream.Close();

            fileByteArray = ms.ToArray();

            _bllReportRun.RepRptFileSave(Convert.ToInt32(_RepID), _RepName, fileByteArray,
                _AppDataState.Oper.OperPersID);

            Success = true;
        }

        OnInitialized();
    }

    protected void OnValueChanged(int tagid)
    {
        _SelectedValueReport = tagid;
        _Report = _bllReportList.Find(rep => rep.RepID == tagid);
    }


    private async Task DoDownload()
    {
        await BlazorDownloadFileService.DownloadFileAsync(_Report.FileName + ".mrt", _Report.RptFile);
    }

    #region Inject

    [Inject] private IJSRuntime JSRuntime { get; set; }
    [Inject] protected NavigationManager NavigationManager { get; set; }
    [Inject] protected AppDataState _AppDataState { get; set; }
    [Inject] public IBlazorDownloadFileService BlazorDownloadFileService { get; set; }

    #endregion
}