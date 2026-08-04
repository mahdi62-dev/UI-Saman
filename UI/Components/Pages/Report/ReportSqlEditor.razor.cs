using System.Data;
using System.Text.RegularExpressions;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using UI.APK;

namespace UI.Components.Pages.Report;

public partial class ReportSqlEditor : ComponentBase
{
    private readonly BLL.Report _bllReport = new();

    protected List<BLL.Models.ReportRun> _reportList = new();
    protected BLL.Models.ReportRun _report = new();
    protected DataTable _resultTable = new();

    protected string _date1 = string.Empty;
    protected string _date2 = string.Empty;
    protected int _year = 0;
    protected int _mon = 0;

    protected string _message = string.Empty;
    protected bool _messageIsError;
    private int _messageVersion;
    protected bool _outputIsError;
    protected string _errorText = string.Empty;
    protected string _resultCaption = "بدون خروجی";
    protected bool _helpPopupVisible;
    protected string _lastTestSql = string.Empty;

    protected List<SqlTestParameter> _sqlParamList = new();
    protected List<string> _sqlParamTypeList = new() { "Text", "Number", "Date", "Raw" };
    protected string _newParamName = string.Empty;
    protected string _newParamValue = string.Empty;
    protected string _newParamType = "Text";

    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;
    [Inject] protected AppDataState AppDataState { get; set; } = default!;

    protected override void OnInitialized()
    {
        Load();
    }

    protected void Load()
    {
        ClearMessage();
        try
        {
            _outputIsError = false;
            _reportList = _bllReport.ReportEditorList();
            if (_report.RepID > 0)
            {
                var current = _reportList.FirstOrDefault(x => x.RepID == _report.RepID);
                if (current != null) _report = current;
            }
            DetectSqlParams(false);
        }
        catch (Exception ex)
        {
            ShowError("Error loading report list", ex);
        }
    }

    protected void NewReport()
    {
        ClearMessage();
        try
        {
            _report = new BLL.Models.ReportRun
            {
                RepID = _bllReport.ReportEditorNextRepID()
            };
            _resultTable = new DataTable();
            _errorText = string.Empty;
            _outputIsError = false;
            _resultCaption = "گزارش جدید";
            DetectSqlParams(false);
        }
        catch (Exception ex)
        {
            ShowError("Error creating new report", ex);
        }
    }

    protected void ReportRowClick(GridRowClickEventArgs e)
    {
        try
        {
            var repID = Convert.ToInt32(e.Grid.GetRowValue(e.VisibleIndex, "RepID"));
            LoadReport(repID);
        }
        catch (Exception ex)
        {
            ShowError("Error selecting report", ex);
        }
    }

    private void LoadReport(int repID)
    {
        ClearMessage();
        _report = _bllReport.ReportEditorLoad(repID);
        _resultTable = new DataTable();
        _errorText = string.Empty;
        _outputIsError = false;
        _resultCaption = "آماده اجرا";
        DetectSqlParams(false);
    }

    protected void SaveReport()
    {
        ClearMessage();
        try
        {
            if (_report.RepID <= 0)
            {
                SetMessage("RepID معتبر نیست.", true);
                return;
            }

            if (string.IsNullOrWhiteSpace(_report.Name))
            {
                SetMessage("نام گزارش را وارد کنید.", true);
                return;
            }

            _bllReport.ReportEditorSave(_report);
            SetMessage("گزارش در SamanReport.dbo.Report ذخیره شد.", false);
            Load();
        }
        catch (Exception ex)
        {
            ShowError("Error saving report", ex, _report.TSQL);
        }
    }

    protected void RunSql()
    {
        ClearMessage();
        _lastTestSql = string.Empty;
        var tsql = string.Empty;
        try
        {
            if (string.IsNullOrWhiteSpace(_report.TSQL))
            {
                ShowError("SQL is empty", new Exception("Please enter SQL text first."));
                return;
            }

            DetectSqlParams(false);
            tsql = BuildTestSql();
            _lastTestSql = tsql;
            _resultTable = _bllReport.RepRun(_report.RepType, _date1 ?? string.Empty, _date2 ?? string.Empty, _year, _mon, tsql);
            _errorText = string.Empty;
            _outputIsError = false;
            _resultCaption = $"{_resultTable.Rows.Count:N0} ردیف / {_resultTable.Columns.Count:N0} ستون";
            SetMessage("SQL با موفقیت اجرا شد.", false);
        }
        catch (Exception ex)
        {
            _resultTable = new DataTable();
            _resultCaption = "Execution error";
            ShowError("SQL execution error", ex, string.IsNullOrWhiteSpace(tsql) ? _report.TSQL : tsql);
        }
    }

    protected void DetectSqlParams(bool showMessage = true)
    {
        var sql = _report.TSQL ?? string.Empty;
        var oldValues = _sqlParamList.ToDictionary(x => x.Name, StringComparer.OrdinalIgnoreCase);
        var detectedNames = Regex.Matches(sql, @"(?<!@)@([A-Za-z_][A-Za-z0-9_]*)")
            .Select(m => m.Groups[1].Value)
            .Where(x => !IsBuiltInSqlParam(x));

        // متغیرهایی که دستی اضافه شده‌اند هم حفظ می‌شوند؛ حتی اگر هنوز داخل SQL نوشته نشده باشند.
        var manualNames = _sqlParamList.Where(x => x.IsManual).Select(x => x.Name);

        var names = detectedNames.Concat(manualNames)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x)
            .ToList();

        _sqlParamList = names.Select(name =>
        {
            if (oldValues.TryGetValue(name, out var oldItem)) return oldItem;
            return new SqlTestParameter
            {
                Name = name,
                ParamType = GuessParamType(name),
                Value = string.Empty
            };
        }).ToList();

        if (showMessage)
            SetMessage($"{_sqlParamList.Count:N0} متغیر تست شناسایی شد.", false);
    }

    protected void AddSqlParam()
    {
        var name = (_newParamName ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name)) return;
        if (name.StartsWith("@")) name = name[1..];
        if (IsBuiltInSqlParam(name))
        {
            SetMessage("متغیرهای Date1/Date2/Year/Mon از بالای صفحه مقدار می‌گیرند.", true);
            return;
        }
        if (!Regex.IsMatch(name, @"^[A-Za-z_][A-Za-z0-9_]*$"))
        {
            SetMessage("نام متغیر معتبر نیست. مثال: PatientID یا NationalCode", true);
            return;
        }
        if (_sqlParamList.Any(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            SetMessage("این متغیر قبلاً در لیست هست.", true);
            return;
        }

        _sqlParamList.Add(new SqlTestParameter { Name = name, Value = _newParamValue ?? string.Empty, ParamType = _newParamType ?? "Text", IsManual = true });
        _newParamName = _newParamValue = string.Empty;
        _newParamType = "Text";
        SetMessage("متغیر تست اضافه شد. اگر می‌خواهی داخل SQL هم استفاده شود، آن را با @Name در SQL بنویس.", false);
    }

    protected void RemoveSqlParam(string name)
    {
        _sqlParamList.RemoveAll(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    private string BuildTestSql()
    {
        var sql = (_report.TSQL ?? string.Empty).Replace("--filter--", string.Empty);

        return Regex.Replace(sql, @"(?<!@)@([A-Za-z_][A-Za-z0-9_]*)", m =>
        {
            var name = m.Groups[1].Value;
            if (string.Equals(name, "Date1", StringComparison.OrdinalIgnoreCase)) return ToSqlLiteral(_date1, "Date");
            if (string.Equals(name, "Date2", StringComparison.OrdinalIgnoreCase)) return ToSqlLiteral(_date2, "Date");
            if (string.Equals(name, "Year", StringComparison.OrdinalIgnoreCase)) return _year == 0 ? "NULL" : _year.ToString();
            if (string.Equals(name, "Mon", StringComparison.OrdinalIgnoreCase)) return _mon == 0 ? "NULL" : _mon.ToString();

            var item = _sqlParamList.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
            return item == null ? "NULL" : ToSqlLiteral(item.Value, item.ParamType);
        });
    }

    private static bool IsBuiltInSqlParam(string name)
        => string.Equals(name, "Date1", StringComparison.OrdinalIgnoreCase)
        || string.Equals(name, "Date2", StringComparison.OrdinalIgnoreCase)
        || string.Equals(name, "Year", StringComparison.OrdinalIgnoreCase)
        || string.Equals(name, "Mon", StringComparison.OrdinalIgnoreCase);

    private static string GuessParamType(string name)
    {
        if (name.Contains("Date", StringComparison.OrdinalIgnoreCase)) return "Date";
        if (name.EndsWith("ID", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Count", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Amount", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Price", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Num", StringComparison.OrdinalIgnoreCase)) return "Number";
        return "Text";
    }

    private static string ToSqlLiteral(string? value, string? paramType)
    {
        value = value?.Trim() ?? string.Empty;
        paramType = string.IsNullOrWhiteSpace(paramType) ? "Text" : paramType;

        if (string.IsNullOrEmpty(value)) return "NULL";

        if (string.Equals(paramType, "Number", StringComparison.OrdinalIgnoreCase))
            return value.Replace(",", string.Empty);

        if (string.Equals(paramType, "Raw", StringComparison.OrdinalIgnoreCase))
            return value;

        return "N'" + value.Replace("'", "''") + "'";
    }

    protected class SqlTestParameter
    {
        public string Name { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public string ParamType { get; set; } = "Text";
        public bool IsManual { get; set; }
    }

    protected void GoReportRun()
    {
        NavigationManager.NavigateTo("ReportRun");
    }

    private void SetMessage(string message, bool isError)
    {
        _message = message;
        _messageIsError = isError;
        var version = ++_messageVersion;
        _ = ClearMessageAfterDelay(version);
    }

    private async Task ClearMessageAfterDelay(int version)
    {
        await Task.Delay(5000);
        if (version != _messageVersion) return;
        _message = string.Empty;
        _messageIsError = false;
        await InvokeAsync(StateHasChanged);
    }

    private void ClearMessage()
    {
        _messageVersion++;
        _message = string.Empty;
        _messageIsError = false;
    }

    private void ShowError(string title, Exception ex, string? sql = null)
    {
        SetMessage(title, true);

        // Keep the original SQL/SqlException text unchanged; only section labels are English
        // to avoid Persian text rendering issues in the LTR debug output.
        var msg = title + Environment.NewLine + Environment.NewLine + ex.Message;
        if (ex.InnerException != null)
            msg += Environment.NewLine + ex.InnerException.Message;
        if (!string.IsNullOrWhiteSpace(sql))
            msg += Environment.NewLine + Environment.NewLine + "TSQL:" + Environment.NewLine + sql;

        if (!string.IsNullOrWhiteSpace(_lastTestSql) && !msg.Contains("Final test SQL:"))
            msg += Environment.NewLine + Environment.NewLine + "Final test SQL:" + Environment.NewLine + _lastTestSql;

        _errorText = msg;
        _outputIsError = true;
        _resultTable = new DataTable();
        _resultCaption = "Error";
    }
}
