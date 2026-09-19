using BLL.Models;
using Microsoft.AspNetCore.Components;
using UI.APK;

namespace UI.Components.Shared.UC.Def;

public partial class CashReceiptTemplateSetting : ComponentBase
{
    private readonly BLL.CashReceiptTemplateSettingBLL _bll = new();
    protected List<BLL.Models.CashReceiptTemplateSetting> _templateList = new();
    protected BLL.Models.CashReceiptTemplateSetting _template = new();
    protected string _message = "";
    protected bool _messageIsError;
    private int _messageVersion;

    protected List<OptionItem> _paperSizes = new()
    {
        new("Thermal80", "حرارتی 80mm"),
        new("Thermal58", "حرارتی 58mm"),
        new("A5", "A5"),
        new("A4", "A4"),
        new("Custom", "سفارشی")
    };

    protected List<OptionItem> _receiptTypes = new()
    {
        new("CashEnc", "صندوق بستری / DayCare"),
        new("CashPage", "صندوق سرپایی"),
        new("CashOther", "صندوق متفرقه")
    };

    protected string PreviewStyle => $"width:{Math.Max(_template.WidthMm, 40)}mm;font-family:{_template.FontName};font-size:{_template.FontSize}px;margin:{_template.MarginTopMm}mm { _template.MarginRightMm}mm { _template.MarginBottomMm}mm { _template.MarginLeftMm}mm;";

    protected override void OnInitialized() => Load();

    protected void Load()
    {
        try
        {
            _templateList = _bll.LoadList("");
            _template = _templateList.FirstOrDefault(x => x.ReceiptType == "CashEnc" && x.IsDefault)
                        ?? _templateList.FirstOrDefault()
                        ?? _bll.LoadDefault("CashEnc");
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در بارگذاری تنظیمات قالب قبض: " + ex.Message, true);
        }
    }

    protected void NewTemplate()
    {
        _template = new BLL.Models.CashReceiptTemplateSetting
        {
            TemplateName = "قالب جدید قبض",
            ReceiptType = "CashEnc",
            PaperSize = "Thermal80",
            WidthMm = 80,
            MarginTopMm = 2,
            MarginRightMm = 2,
            MarginBottomMm = 2,
            MarginLeftMm = 2,
            FontName = "Tahoma",
            FontSize = 11,
            ShowLogo = true,
            LogoPath = "images/logo-mini.png",
            LogoWidthMm = 16,
            CenterName = "سامان سلامت",
            FooterText = "با تشکر از مراجعه شما",
            ShowPageDetails = true,
            ShowOperatorName = true,
            ShowPrintDate = true,
            Copies = 1,
            IsDefault = false,
            IsActive = true
        };
    }

    protected void SelectTemplate(BLL.Models.CashReceiptTemplateSetting item)
    {
        _template = item ?? new BLL.Models.CashReceiptTemplateSetting();
    }

    protected void PaperSizeChanged(string value)
    {
        _template.PaperSize = value;
        if (value == "Thermal58") { _template.WidthMm = 58; _template.HeightMm = 0; _template.FontSize = 10; }
        else if (value == "Thermal80") { _template.WidthMm = 80; _template.HeightMm = 0; _template.FontSize = 11; }
        else if (value == "A5") { _template.WidthMm = 148; _template.HeightMm = 210; _template.FontSize = 12; }
        else if (value == "A4") { _template.WidthMm = 210; _template.HeightMm = 297; _template.FontSize = 12; }
    }

    protected void Save()
    {
        try
        {
            _template = _bll.Save(_template, _AppDataState.Oper.OperPersID);
            _templateList = _bll.LoadList("");
            ShowMessage("قالب قبض با موفقیت ذخیره شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در ذخیره قالب قبض: " + ex.Message, true);
        }
    }

    protected void Delete()
    {
        try
        {
            _bll.Delete(_template.TemplateID, _AppDataState.Oper.OperPersID);
            Load();
            ShowMessage("قالب قبض غیرفعال شد.", false);
        }
        catch (Exception ex)
        {
            ShowMessage("خطا در حذف قالب قبض: " + ex.Message, true);
        }
    }

    private void ShowMessage(string message, bool isError)
    {
        _ = ShowMessageAsync(message, isError);
    }

    private async Task ShowMessageAsync(string message, bool isError)
    {
        var version = ++_messageVersion;
        _message = message;
        _messageIsError = isError;
        await InvokeAsync(StateHasChanged);
        await Task.Delay(5000);
        if (version != _messageVersion) return;
        _message = "";
        _messageIsError = false;
        await InvokeAsync(StateHasChanged);
    }

    protected record OptionItem(string Value, string Text);

    [Inject] protected AppDataState _AppDataState { get; set; }
}
