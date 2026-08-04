using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using BLL.Models;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using UI.APK;

namespace UI.Components.Pages.Report;

public partial class ReportRun : ComponentBase, IDisposable
{
    private const string ExportFileName = "ExportResult";

    protected BLL.Report bllReportRun = new();
    protected string Date1, Date2, Date1Caption, Date2Caption, Date, StartDate, EndDate;
    protected DataTable dtRepResult = new();
    protected DataTable dtRepResult1 = new();
    protected Oper oper = new();
    protected string RepFilter, RepFilterDescription;
    protected ReportFilter reportfilter = new();
    protected List<ReportFilter> reportFilterList = new();
    protected BLL.Models.ReportRun reportRun = new();
    protected List<BLL.Models.ReportRun> reportRunList = new();
    private string TSQL;
    protected bool DateVisible, StartDateVisible, EndDateVisible, CashDateVisible;
    protected string PageTitle = "/ گزارشگیری";
    protected string ReportSelectName = "";
    protected string SelectedReport = "";
    protected bool _SqlErrorPopupVisible;
    protected string _SqlErrorText = string.Empty;
    protected DxTreeView treeView;
    protected int Year { get; set; }
    protected int Mon { get; set; }
    protected IGrid MyGrid { get; set; }

    [Inject] protected IJSRuntime JS { get; set; }
    [Inject] protected NavigationManager NavigationManager { get; set; }
    [Inject] protected AppDataState AppDataState { get; set; }

    protected override void OnInitialized() => Load();

    protected void Load()
    {
        reportRun.CRUD = 1;
        reportRun.FuncType = 2;
        reportRun.UserPersID = AppDataState.Oper.OperPersID;
        reportRunList = bllReportRun.ReportTreeLoad(reportRun);
    }

    protected void SelectReportChanged(TreeViewNodeEventArgs e)
    {
        FormNull();
        treeView.CollapseAll();
        treeView.ExpandToNode(n => n.Text == e.NodeInfo.Text);
        if (!e.NodeInfo.IsLeaf) treeView.SetNodeExpanded(n => n.Text == e.NodeInfo.Text, true);
        ReportSelectName = e.NodeInfo.Text;
        reportRun = reportRunList.Find(report => report.FullName == ReportSelectName);
        SelectedReport = e.NodeInfo.Text;
        ReportFilterLoad();
    }

    private void ReportFilterLoad()
    {
        reportfilter.CRUD = 1;
        reportfilter.FuncType = 3;
        reportfilter.RepID = reportRun.RepID;
        reportFilterList = bllReportRun.RepFilterLoad(reportfilter);
        SetFilterControls();
    }

    private void SetFilterControls()
    {
        DateVisible = StartDateVisible = EndDateVisible = CashDateVisible = false;
        Date1Caption = Date2Caption = "";
        foreach (var filter in reportFilterList)
        {
            var ControlName = filter.ControlName;
            if (ControlName == "Date" || ControlName == "e.ActionDate") { DateVisible = true; Date1Caption = "تاریخ از :"; Date2Caption = "تا :"; }
            if (ControlName == "e.StartDate") { StartDateVisible = true; Date1Caption = "تاریخ پذیرش از :"; Date2Caption = "تا :"; }
            if (ControlName == "e.EndDate") { EndDateVisible = true; Date1Caption = "تاریخ ترخیص از :"; Date2Caption = "تا :"; }
            if (ControlName == "c.CashDate") { CashDateVisible = true; Date1Caption = "تاریخ قبض از :"; Date2Caption = "تا :"; }
        }
    }

    private void FormNull()
    {
        reportFilterList = new List<ReportFilter>();
        reportRun = new BLL.Models.ReportRun();
        reportfilter = new ReportFilter();
        dtRepResult = new DataTable();
        SelectedReport = "";
        reportRun.FilterCaption = "";
    }

    private async Task DoRepRun()
    {
        try
        {
            _SqlErrorPopupVisible = false;
            _SqlErrorText = string.Empty;

            reportRun.FilterCaption = "";
            GetFilterControls();
            TSQL = reportRun.TSQL ?? string.Empty;
            TSQL = TSQL.Replace("--filter--", RepFilter ?? "");
            dtRepResult = bllReportRun.RepRun(reportRun.RepType, Date1, Date2, Year, Mon, TSQL);
            reportRun.FilterCaption = Date + StartDate + EndDate;

            await InvokeAsync(StateHasChanged);
            await Task.Delay(100);
            await CalculateGridPageSize();
            MyGrid?.AutoFitColumnWidths();
        }
        catch (Exception ex)
        {
            dtRepResult = new DataTable();
            _SqlErrorText = BuildSqlErrorText(ex, TSQL);
            _SqlErrorPopupVisible = true;
        }
    }

    private static string BuildSqlErrorText(Exception ex, string? tsql)
    {
        var msg = ex.Message;
        if (ex.InnerException != null)
            msg += Environment.NewLine + ex.InnerException.Message;

        return "خطا در اجرای کوئری گزارش:" + Environment.NewLine + Environment.NewLine +
               msg + Environment.NewLine + Environment.NewLine +
               "TSQL:" + Environment.NewLine + (tsql ?? string.Empty);
    }

    private void GetFilterControls()
    {
        RepFilter = null; RepFilterDescription = null; Date = StartDate = EndDate = "";
        if (DateVisible && !string.IsNullOrEmpty(Date1) && Date1.Length >= 10)
        { RepFilter += " AND e.ActionDate BETWEEN '" + Date1 + "' AND '" + Date2 + "'"; Date = "تاریخ از :" + Date1.Substring(11, 5) + " " + Date1.Substring(0, 10) + " تا " + Date2.Substring(11, 5) + " " + Date2.Substring(0, 10); }
        if (StartDateVisible && !string.IsNullOrEmpty(Date1)) { RepFilter += " AND e.StartDate BETWEEN '" + Date1 + "' AND '" + Date2 + "'"; StartDate = "تاریخ پذیرش از :" + Date1.Substring(11, 5) + " " + Date1.Substring(0, 10) + " تا " + Date2.Substring(11, 5) + " " + Date2.Substring(0, 10); }
        if (EndDateVisible && !string.IsNullOrEmpty(Date1)) { RepFilter += " AND e.EndDate BETWEEN '" + Date1 + "' AND '" + Date2 + "'"; EndDate = "تاریخ ترخیص از :" + Date1.Substring(11, 5) + " " + Date1.Substring(0, 10) + " تا " + Date2.Substring(11, 5) + " " + Date2.Substring(0, 10); }
        if (CashDateVisible && !string.IsNullOrEmpty(Date1)) { RepFilter += " AND c.CashDate BETWEEN '" + Date1 + "' AND '" + Date2 + "'"; EndDate = "تاریخ قبض از :" + Date1.Substring(11, 5) + " " + Date1.Substring(0, 10) + " تا " + Date2.Substring(11, 5) + " " + Date2.Substring(0, 10); }
    }

    private void GridCustomizeSummaryDisplayText(GridCustomizeSummaryDisplayTextEventArgs e)
    {
        if (e.Item.FieldName.Contains("avg")) e.DisplayText = "میانگین: " + e.Value;
        if (e.Item.FieldName.Contains("sum")) e.DisplayText = "جمع: " + e.Value;
        if (e.Item.FieldName.Contains("count")) e.DisplayText = "تعداد: " + e.Value;
        if (e.Value == null) return;
        var number = Convert.ToDecimal(e.Value);
        e.DisplayText = e.Item.SummaryType == GridSummaryItemType.Avg ? number.ToString("N2") : number.ToString("N0");
    }

    private async Task DoExportXlsx() => await MyGrid.ExportToXlsxAsync("ExportResult", new GridXlExportOptions { });
    private void ColumnChooserButton_Click() => MyGrid.ShowColumnChooser();
    private async Task ExportXlsxItem_Click() => await MyGrid.ExportToXlsxAsync(ExportFileName);

    // ===== Grid sizing + Print =====
    private ElementReference gridContainer;
    private int GridPageSize = 20;
    private DotNetObjectReference<ReportRun>? dotNetRef;
    private bool jsInitialized = false;

    // Print
    protected bool printPreviewVisible = false;
    protected List<DataRow[]> printPages = new();
    protected string PrintOrientation = "portrait";
    private int printRowsPerPagePortrait = 26;
    private int printRowsPerPageLandscape = 18;
    protected int printRowsPerPage => PrintOrientation == "landscape" ? printRowsPerPageLandscape : printRowsPerPagePortrait;
    protected int printTotalPages => printPages.Count;
    protected string printHeaderText => $"پیش نمایش چاپ - {(PrintOrientation == "landscape" ? "افقی" : "عمودی")}";
    protected static readonly CultureInfo faIR = new CultureInfo("fa-IR");

    protected string FormatPrintCell(object value, string columnName = "")
    {
        if (value == null || value == DBNull.Value) return "";
        var s = value.ToString();
        if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) || decimal.TryParse(s, NumberStyles.Any, faIR, out d))
        {
            if (!string.IsNullOrEmpty(columnName) && columnName.Contains("avg", StringComparison.OrdinalIgnoreCase))
                return d.ToString("N2", faIR);
            return d.ToString("N0", faIR);
        }
        return s;
    }

    public class GridMeasurement
    {
        public double ScrollWidth { get; set; }
        public double ClientWidth { get; set; }
        public bool HasHorizontalScroll { get; set; }
        public double TotalHeaderWidth { get; set; }
        public double ContentMaxWidth { get; set; }
        public int RowCount { get; set; }
        public int ColCount { get; set; }
    }

    private async Task<string> DetectPrintOrientationAsync()
    {
        if (dtRepResult == null || dtRepResult.Columns.Count == 0) return "portrait";
        const double A4_PORTRAIT_USABLE_PX = 733;
        const double A4_LANDSCAPE_USABLE_PX = 1062;
        try
        {
            var measurement = await JS.InvokeAsync<GridMeasurement>("reportRun.measureGridColumns", ".grid-scroll .dxbl-grid");
            if (measurement != null && measurement.TotalHeaderWidth > 0)
            {
                double effectiveWidth = Math.Max(measurement.ScrollWidth, measurement.TotalHeaderWidth);
                if (effectiveWidth <= A4_PORTRAIT_USABLE_PX) return "portrait";
                if (measurement.HasHorizontalScroll) return "landscape";
                if (effectiveWidth <= A4_LANDSCAPE_USABLE_PX) return "landscape";
                return "landscape";
            }
        }
        catch { }
        return DetectPrintOrientationByContent();
    }

    private string DetectPrintOrientationByContent()
    {
        if (dtRepResult == null || dtRepResult.Columns.Count == 0) return "portrait";
        int colCount = dtRepResult.Columns.Count;
        if (colCount <= 5) return "portrait";
        if (colCount >= 8) return "landscape";
        double estimatedWidthMm = 0;
        foreach (DataColumn col in dtRepResult.Columns)
        {
            var caption = col.ColumnName.Replace("count", "").Replace("sum", "").Replace("avg", "");
            double headerWidthMm = caption.Length * 2.2;
            double maxContentMm = 0;
            int sampleSize = Math.Min(50, dtRepResult.Rows.Count);
            for (int i = 0; i < sampleSize; i++)
            {
                var val = dtRepResult.Rows[i][col]?.ToString() ?? "";
                bool isNumeric = double.TryParse(val, out _);
                double cellWidthMm = isNumeric ? Math.Min(val.Length * 1.5, 25) : val.Length * 2.0;
                if (cellWidthMm > maxContentMm) maxContentMm = cellWidthMm;
            }
            estimatedWidthMm += Math.Max(headerWidthMm, maxContentMm) + 4;
        }
        return estimatedWidthMm > 194 ? "landscape" : "portrait";
    }

    private void BuildPrintPages()
    {
        printPages.Clear();
        if (dtRepResult == null || dtRepResult.Rows.Count == 0) return;
        var rows = dtRepResult.AsEnumerable().ToList();
        int rpp = printRowsPerPage;
        for (int i = 0; i < rows.Count; i += rpp)
            printPages.Add(rows.Skip(i).Take(rpp).ToArray());
    }

    private bool _printMeasureNeeded = false;

    protected async Task ShowPrintPreview()
    {
        if (dtRepResult == null || dtRepResult.Rows.Count == 0) return;
        PrintOrientation = await DetectPrintOrientationAsync();
        BuildPrintPages();
        printPreviewVisible = true;
        _printMeasureNeeded = true;
        StateHasChanged();
    }

    protected async Task TogglePrintOrientation()
    {
        PrintOrientation = PrintOrientation == "portrait" ? "landscape" : "portrait";
        BuildPrintPages();
        _printMeasureNeeded = true;
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// چاپ نهایی - با باز کردن پنجره جدید و print مستقیم
    /// تضمین می‌کند خروجی = popup preview (بدون هیچ تغییر)
    /// </summary>
    protected async Task PrintReport()
    {
        await JS.InvokeVoidAsync("reportRun.printReportInNewWindow", PrintOrientation);
    }

    private const string ReportRunJs = @"
window.reportRun = window.reportRun || {
    getGridHeight: function (element) {
        if (!element) return 600;
        const h = element.clientHeight || element.offsetHeight || 600;
        return h;
    },
    _handler: null,
    initResize: function (dotNetRef) {
        if (this._handler) window.removeEventListener('resize', this._handler);
        let timer;
        this._handler = () => { clearTimeout(timer); timer = setTimeout(() => { dotNetRef.invokeMethodAsync('CalculateGridPageSize'); }, 200); };
        window.addEventListener('resize', this._handler);
    },
    dispose: function() { if (this._handler) { window.removeEventListener('resize', this._handler); this._handler = null; } },

    measureGridColumns: function(gridSelector) {
        try {
            const grid = document.querySelector(gridSelector);
            if (!grid) return null;
            const scrollWidth = grid.scrollWidth || 0;
            const clientWidth = grid.clientWidth || 0;
            const hasHorizontalScroll = scrollWidth > clientWidth + 1;
            const headerCells = grid.querySelectorAll('.dxbl-grid-header-row .dxbl-grid-header-cell, thead th');
            let totalHeaderWidth = 0;
            headerCells.forEach(h => { totalHeaderWidth += (h.offsetWidth || 0); });
            const dataCells = grid.querySelectorAll('.dxbl-grid .dxbl-grid-row td, .dxbl-grid .dxbl-grid-data-row td');
            let contentMaxWidth = 0;
            dataCells.forEach(c => {
                const w = c.scrollWidth || c.offsetWidth || 0;
                if (w > contentMaxWidth) contentMaxWidth = w;
            });
            const rows = grid.querySelectorAll('.dxbl-grid-row, [data-rowindex]');
            const cols = grid.querySelectorAll('.dxbl-grid-header-cell');
            return {
                scrollWidth: scrollWidth, clientWidth: clientWidth,
                hasHorizontalScroll: hasHorizontalScroll,
                totalHeaderWidth: totalHeaderWidth, contentMaxWidth: contentMaxWidth,
                rowCount: rows.length, colCount: cols.length
            };
        } catch(e) { return null; }
    },

    measurePrintRows: function(pageSelector) {
        try {
            const page = document.querySelector(pageSelector);
            if(!page) return 20;
            const wrapper = page.querySelector('.print-table-wrapper');
            const thead = page.querySelector('thead');
            const tbody = page.querySelector('tbody');
            const firstRow = tbody ? tbody.querySelector('tr') : null;
            if(!wrapper || !firstRow) return 20;
            const available = wrapper.clientHeight - (thead ? thead.offsetHeight : 0) - 20;
            const rowH = firstRow.offsetHeight || 28;
            const rows = Math.floor(available / rowH);
            return Math.max(8, Math.min(50, rows));
        } catch(e) { return 20; }
    },

    // ============================================================
    // راه‌حل قطعی: باز کردن پنجره جدید با محتوای popup
    // این تضمین می‌کند:
    // 1. تعداد صفحات دقیقاً مثل popup
    // 2. سایز A4 صحیح
    // 3. Layout 100% یکسان
    // 4. مارجین حداقل (0)
    // ============================================================
    printReportInNewWindow: function(orientation) {
        try {
            const container = document.getElementById('printContainer');
            if (!container) {
                alert('Container not found');
                return;
            }

            // باز کردن پنجره جدید
            const w = window.open('', '_blank', 'width=1100,height=800');
            if (!w) {
                alert('لطفاً Popup Blocker را غیرفعال کنید تا چاپ انجام شود');
                return;
            }

            const isLandscape = orientation === 'landscape';
            const fontSize = isLandscape ? '10px' : '11px';
            const cellPad = isLandscape ? '3px 5px' : '5px 7px';
            const titleSize = isLandscape ? '14px' : '16px';
            const subtitleSize = isLandscape ? '12px' : '13px';
            const footerSize = '10px';

            // CSS کامل که دقیقاً popup را شبیه‌سازی می‌کند
            const pageCss = `
                @page {
                    size: A4 ${orientation};
                    margin: 0;
                }
                * {
                    box-sizing: border-box;
                    -webkit-print-color-adjust: exact !important;
                    print-color-adjust: exact !important;
                }
                html, body {
                    margin: 0 !important;
                    padding: 0 !important;
                    background: white !important;
                    font-family: 'IRANSansXFaNum','IRANSansX',Tahoma,sans-serif !important;
                    color: #222;
                }
                body {
                    direction: rtl;
                }
                .print-page {
                    background: white;
                    color: #222;
                    width: ${isLandscape ? '297mm' : '210mm'};
                    min-height: ${isLandscape ? '210mm' : '297mm'};
                    padding: ${isLandscape ? '8mm' : '10mm 8mm'};
                    box-sizing: border-box;
                    display: flex;
                    flex-direction: column;
                    direction: rtl;
                    font-family: 'IRANSansXFaNum','IRANSansX',Tahoma,sans-serif !important;
                    page-break-after: always;
                    break-after: page;
                }
                .print-page:last-child {
                    page-break-after: avoid;
                    break-after: avoid;
                }
                .print-page.landscape {
                    width: 297mm !important;
                    min-height: 210mm !important;
                    padding: 8mm !important;
                    page: A4 landscape;
                }
                .print-page.portrait {
                    width: 210mm !important;
                    min-height: 297mm !important;
                    padding: 10mm 8mm !important;
                    page: A4 portrait;
                }
                .print-header {
                    display: flex !important;
                    flex-direction: row-reverse !important;
                    justify-content: space-between !important;
                    align-items: flex-start !important;
                    border-bottom: 2px solid #333 !important;
                    padding-bottom: 8px !important;
                    margin-bottom: 12px !important;
                    gap: 12px !important;
                    flex-wrap: wrap !important;
                }
                .print-header-title { text-align: right !important; }
                .print-header-title h4 {
                    margin: 0 !important;
                    font-size: ${titleSize} !important;
                    color: #222 !important;
                }
                .print-header-title h5 {
                    margin: 4px 0 0 0 !important;
                    font-size: ${subtitleSize} !important;
                    color: #444 !important;
                    font-weight: 600 !important;
                }
                .print-header-filter {
                    text-align: left !important;
                    color: #666 !important;
                    font-size: 11px !important;
                    max-width: 50% !important;
                    line-height: 1.5 !important;
                }
                .print-table-wrapper {
                    flex: 1 !important;
                    overflow: hidden !important;
                }
                .print-table {
                    width: 100% !important;
                    border-collapse: collapse !important;
                    font-size: ${fontSize} !important;
                    table-layout: fixed !important;
                }
                .print-table th, .print-table td {
                    border: 1px solid #999 !important;
                    padding: ${cellPad} !important;
                    text-align: right !important;
                    word-break: break-word !important;
                    line-height: 1.4 !important;
                }
                .print-table thead th {
                    background: #f0f0f0 !important;
                    font-weight: 700 !important;
                }
                .print-table tfoot th {
                    background: #f8f8f8 !important;
                    font-weight: 700 !important;
                }
                .print-table tbody tr:nth-child(even) {
                    background: #fafafa !important;
                }
                .print-table .col-row-num {
                    width: 45px !important;
                    text-align: center !important;
                    color: #666 !important;
                }
                .print-footer {
                    margin-top: auto !important;
                    border-top: 1px solid #ccc !important;
                    padding-top: 6px !important;
                    font-size: ${footerSize} !important;
                    color: #777 !important;
                    display: flex !important;
                    flex-direction: row-reverse !important;
                    justify-content: space-between !important;
                    align-items: center !important;
                }
                .print-footer-right { text-align: right !important; }
                .print-footer-left { text-align: left !important; }
            `;

            const htmlContent = `<!DOCTYPE html>
<html lang=""fa"" dir=""rtl"">
<head>
    <meta charset=""utf-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>چاپ گزارش - ${orientation === 'landscape' ? 'افقی' : 'عمودی'}</title>
    <link rel=""stylesheet"" href=""https://cdn.jsdelivr.net/gh/rastikerdar/vazirmatn@v33.003/Vazirmatn-font-face.css"">
    <style>${pageCss}
    body { font-family: 'Vazirmatn', 'IRANSansXFaNum', 'IRANSansX', Tahoma, sans-serif !important; }
    </style>
</head>
<body>
${container.innerHTML}
<script>
    // وقتی صفحه کامل لود شد، print را فراخوانی کن
    window.addEventListener('load', function() {
        setTimeout(function() {
            try {
                window.focus();
                window.print();
            } catch(e) {
                console.error('Print error:', e);
            }
        }, 500);
    });

    // بعد از چاپ، پنجره را ببند
    window.addEventListener('afterprint', function() {
        setTimeout(function() { window.close(); }, 200);
    });

    // Fallback: اگر afterprint فایر نشد
    setTimeout(function() {
        try { window.close(); } catch(e) {}
    }, 60000);
</script>
</body>
</html>`;

            w.document.open();
            w.document.write(htmlContent);
            w.document.close();

        } catch (e) {
            console.error('printReportInNewWindow error:', e);
            alert('خطا در چاپ: ' + e.message);
        }
    }
};";

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        MyGrid?.AutoFitColumnWidths();
        if (firstRender && !jsInitialized)
        {
            await JS.InvokeVoidAsync("eval", ReportRunJs);
            jsInitialized = true;
            dotNetRef = DotNetObjectReference.Create(this);
            await JS.InvokeVoidAsync("reportRun.initResize", dotNetRef);
            await CalculateGridPageSize();
        }

        if (printPreviewVisible && _printMeasureNeeded)
        {
            _printMeasureNeeded = false;
            await Task.Delay(150);
            try
            {
                var measured = await JS.InvokeAsync<int>("reportRun.measurePrintRows", ".print-page");
                if (measured >= 8 && measured <= 50)
                {
                    bool changed = false;
                    if (PrintOrientation == "landscape" && measured != printRowsPerPageLandscape)
                    { printRowsPerPageLandscape = measured; changed = true; }
                    else if (PrintOrientation == "portrait" && measured != printRowsPerPagePortrait)
                    { printRowsPerPagePortrait = measured; changed = true; }

                    if (changed)
                    {
                        BuildPrintPages();
                        StateHasChanged();
                        _printMeasureNeeded = true;
                        return;
                    }
                }
            }
            catch { }
        }
    }

    [JSInvokable]
    public async Task CalculateGridPageSize()
    {
        try
        {
            var height = await JS.InvokeAsync<double>("reportRun.getGridHeight", gridContainer);
            // ارتفاع‌های ثابت گرید: toolbar + group panel + filter row + header + pager + summary
            // تعداد ردیف بر اساس فضای واقعی صفحه محاسبه می‌شود تا pager و بدنه گرید ثابت بمانند.
            var rows = (int)Math.Max(5, Math.Floor((height - 170) / 34));
            if (rows != GridPageSize) { GridPageSize = rows; StateHasChanged(); }
        }
        catch { }
    }

    public void Dispose()
    {
        dotNetRef?.Dispose();
        _ = JS.InvokeVoidAsync("reportRun.dispose");
    }

    protected List<BLL.Models.ReportRun> _reportRunList => reportRunList;
    protected BLL.Models.ReportRun _reportRun => reportRun;
    protected string _Date1 { get => Date1; set => Date1 = value; }
    protected string _Date2 { get => Date2; set => Date2 = value; }
    protected string _Date1Caption => Date1Caption;
    protected string _Date2Caption => Date2Caption;
    protected DataTable _dtRepResult => dtRepResult;


    // این متد را اضافه کنید
    private void OnCustomizeElement(GridCustomizeElementEventArgs e)
    {
        if (e.ElementType == GridElementType.DataRow)
        {
            if (e.VisibleIndex % 2 == 1) // زوج = 1, 3, 5, ...
            {
                e.CssClass = "dx-grid-alt-row";
            }
        }
    }

}
