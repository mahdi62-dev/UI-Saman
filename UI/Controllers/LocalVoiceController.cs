using System.Text;
using ElBruno.Whisper;
using Microsoft.AspNetCore.Mvc;

namespace UI.Controllers;

/// <summary>
/// On-premises speech-to-text for the LVEF pilot. Inference runs in this Blazor
/// server process; the uploaded WAV is held in memory and is not persisted.
/// </summary>
[ApiController]
[Route("api/localvoice")]
public sealed class LocalVoiceController : ControllerBase
{
    private const long MaxAudioBytes = 15 * 1024 * 1024;

    // One shared local model/client per web-server process. WhisperClient serializes
    // inference by default; this is appropriate for the first single-field pilot.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Lazy<Task<WhisperClient>>> Clients = new();
    private readonly ILogger<LocalVoiceController> _logger;

    public LocalVoiceController(ILogger<LocalVoiceController> logger)
    {
        _logger = logger;
    }

    [HttpPost("transcribe")]
    [RequestSizeLimit(MaxAudioBytes)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Transcribe([FromForm] IFormFile? audio, [FromForm] string? language)
    {
        if (audio is null || audio.Length == 0)
            return BadRequest("فایل صوتی دریافت نشد.");
        if (audio.Length > MaxAudioBytes)
            return BadRequest("اندازهٔ فایل صوتی بیشتر از حد مجاز است.");
        if (!string.Equals(Path.GetExtension(audio.FileName), ".wav", StringComparison.OrdinalIgnoreCase))
            return BadRequest("برای نمونهٔ اولیه، صوت باید به‌صورت WAV ارسال شود.");

        try
        {
            var requestClock = System.Diagnostics.Stopwatch.StartNew();
            var modelLanguage = string.Equals(language, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "fa";
            // Warning level is intentional: this app's console sink only displays Warning+.
            _logger.LogWarning("LocalVoice stage: request accepted; language={Language}; audio size={AudioSize} bytes.", modelLanguage, audio.Length);
            var clientSlot = Clients.GetOrAdd(modelLanguage,
                key => new Lazy<Task<WhisperClient>>(() => CreateClientAsync(key)));
            if (!clientSlot.IsValueCreated)
                _logger.LogWarning("LocalVoice stage: initializing Whisper client/model for {Language}.", modelLanguage);

            var client = await clientSlot.Value;
            _logger.LogWarning("LocalVoice stage: model ready after {ElapsedSeconds}s; starting transcription.", requestClock.Elapsed.TotalSeconds);
            await using var audioStream = audio.OpenReadStream();
            var result = await client.TranscribeAsync(audioStream);
            _logger.LogWarning("LocalVoice stage: transcription finished after {ElapsedSeconds}s; text length={TextLength}.", requestClock.Elapsed.TotalSeconds, result.Text?.Length ?? 0);
            if (string.IsNullOrWhiteSpace(result.Text))
                return BadRequest("گفتاری برای تشخیص دریافت نشد.");

            var displayText = RepairCommonMojibake(result.Text);
            return Ok(new { text = displayText });
        }
        catch (Exception ex)
        {
            // Do not log audio or transcript; keep diagnostic details server-side.
            _logger.LogError(ex, "Local Whisper transcription failed for the LVEF pilot.");
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                "موتور گفتار محلی آماده نیست یا پردازش انجام نشد. مدل باید روی سرور برنامه آماده باشد.");
        }
    }

    // The first Persian output showed UTF-8 bytes decoded as Western characters
    // (e.g. "Ú©Ø³Ø±"). Repair only when those mojibake markers are present.
    private static string RepairCommonMojibake(string text)
    {
        if (string.IsNullOrEmpty(text) ||
            !(text.Contains('Ø') || text.Contains('Ù') || text.Contains('Û') || text.Contains('Ú')))
            return text;

        var byteMap = new Dictionary<char, byte>
        {
            // The package output also surfaced these bytes as Latin Extended glyphs.
            ['ĩ'] = 0x87, ['Į'] = 0x8C, ['Ĩ'] = 0x86, ['Ħ'] = 0x84, ['ħ'] = 0x88, ['ģ'] = 0x84, ['Ī'] = 0x88,
            ['Š'] = 0x8A, ['‹'] = 0x8B, ['Œ'] = 0x8C, ['Ž'] = 0x8E,
            ['‘'] = 0x91, ['’'] = 0x92, ['“'] = 0x93, ['”'] = 0x94,
            ['•'] = 0x95, ['–'] = 0x96, ['—'] = 0x97, ['˜'] = 0x98,
            ['™'] = 0x99, ['š'] = 0x9A, ['›'] = 0x9B, ['œ'] = 0x9C,
            ['ž'] = 0x9E, ['Ÿ'] = 0x9F, ['†'] = 0x86, ['‡'] = 0x87,
            ['ˆ'] = 0x88, ['‰'] = 0x89, ['ƒ'] = 0x83, ['€'] = 0x80
        };

        var bytes = new byte[text.Length];
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (byteMap.TryGetValue(ch, out var mapped))
                bytes[i] = mapped;
            else if (ch <= byte.MaxValue)
                bytes[i] = (byte)ch;
            else
                return text; // Unknown glyph: do not risk damaging otherwise valid output.
        }

        var repaired = Encoding.UTF8.GetString(bytes);
        if (repaired.Contains('\uFFFD')) return text;

        // Small, explicit normalizations observed in the first LVEF pilot transcript.
        return repaired.Replace("چیلو", "چهل", StringComparison.Ordinal)
            .Replace("چیو", "چهل", StringComparison.Ordinal)
            .Replace("درسه", "درصد", StringComparison.Ordinal)
            .Replace("زخیبه", "ذخیره", StringComparison.Ordinal)
            .Replace("زخیره", "ذخیره", StringComparison.Ordinal);
    }

    private static Task<WhisperClient> CreateClientAsync(string language)
    {
        var options = new WhisperOptions
        {
            // Reuse the already-cached multilingual Small model for both language buttons.
            // Language still guides decoding, but no separate English model download is needed.
            Model = KnownWhisperModels.WhisperSmall,
            Language = language,
            Temperature = 0f
        };
        return WhisperClient.CreateAsync(options);
    }
}
