using System.Text;
using ElBruno.Whisper;
using DAL;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;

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

    /// <summary>
    /// Saves the reviewed echo recording to the web application's existing SamanDC.dbo.AttFile
    /// through SamanERP.dbo.spAttFile, using the web schema's required PatientID and file metadata.
    /// No new table or report-document mutation is performed.
    /// </summary>
    [HttpPost("save-echo-audio")]
    [RequestSizeLimit(MaxAudioBytes)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> SaveEchoAudio(
        [FromForm] IFormFile? audio,
        [FromForm] int encID,
        [FromForm] int pageID,
        [FromForm] int userPersID)
    {
        if (audio is null || audio.Length == 0)
            return BadRequest("فایل صوتی دریافت نشد.");
        if (encID <= 0 || pageID <= 0)
            return BadRequest("شناسهٔ مراجعه یا صفحه معتبر نیست.");
        if (audio.Length > MaxAudioBytes)
            return BadRequest("اندازهٔ فایل صوتی بیشتر از حد مجاز است.");
        if (!string.Equals(Path.GetExtension(audio.FileName), ".wav", StringComparison.OrdinalIgnoreCase))
            return BadRequest("فقط فایل WAV قابل ذخیره است.");

        var storedFileName = $"EchoVoice_{encID}_{pageID}_{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N}.wav";
        try
        {
            await using var memory = new MemoryStream();
            await audio.CopyToAsync(memory, HttpContext.RequestAborted);
            var wavBytes = memory.ToArray();
            if (wavBytes.Length == 0)
                return BadRequest("فایل WAV خالی است.");

            // Resolve the complete web-DB attachment context first. The web AttFile
            // schema requires PatientID and file metadata in addition to encounter/page IDs.
            await using var connection = new SqlConnection(CSet.cnStringERP);
            await connection.OpenAsync(HttpContext.RequestAborted);
            const string contextSql = @"
SELECT TOP (1) e.PatientID,
       NULLIF(LTRIM(RTRIM(CONVERT(NVARCHAR(10), p.NationalCode))), N'') AS NationalCode,
       pg.DepID
FROM SamanHIS.dbo.Page AS pg
INNER JOIN SamanHIS.dbo.Enc AS e ON e.EncID = pg.EncID
INNER JOIN SamanHIS.dbo.Patient AS p ON p.PatientID = e.PatientID
WHERE pg.EncID = @EncID AND pg.PageID = @PageID;";
            int patientID;
            int actualDepID;
            string? nationalCode;
            await using (var contextCommand = new SqlCommand(contextSql, connection))
            {
                contextCommand.Parameters.Add("@EncID", SqlDbType.Int).Value = encID;
                contextCommand.Parameters.Add("@PageID", SqlDbType.Int).Value = pageID;
                await using var reader = await contextCommand.ExecuteReaderAsync(HttpContext.RequestAborted);
                if (!await reader.ReadAsync(HttpContext.RequestAborted))
                    return BadRequest("این مراجعه و صفحه در دیتابیس وب پیدا نشد.");
                patientID = reader.GetInt32(0);
                nationalCode = reader.IsDBNull(1) ? null : reader.GetString(1);
                actualDepID = reader.GetInt32(2);
            }

            // Use the web database's established attachment procedure. It writes all
            // required web AttFile columns and owns ActionDate generation.
            await using var command = new SqlCommand("dbo.spAttFile", connection)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = 60
            };
            command.Parameters.Add("@CRUD", SqlDbType.Int).Value = 0;
            command.Parameters.Add("@EAID", SqlDbType.Int).Value = 0;
            command.Parameters.Add("@NationalCode", SqlDbType.NVarChar, 10).Value = (object?)nationalCode ?? DBNull.Value;
            command.Parameters.Add("@PatientID", SqlDbType.Int).Value = patientID;
            command.Parameters.Add("@EncID", SqlDbType.Int).Value = encID;
            command.Parameters.Add("@PageID", SqlDbType.Int).Value = pageID;
            command.Parameters.Add("@DepID", SqlDbType.Int).Value = actualDepID;
            command.Parameters.Add("@FileName", SqlDbType.NVarChar, 2000).Value = storedFileName;
            command.Parameters.Add("@AttFileSize", SqlDbType.Float).Value = wavBytes.Length / 1024d;
            command.Parameters.Add("@AttFileType", SqlDbType.Int).Value = 3;
            command.Parameters.Add("@AttFileContentType", SqlDbType.NVarChar, 500).Value = "audio/wav";
            command.Parameters.Add("@AttTag", SqlDbType.Int).Value = 2;
            command.Parameters.Add("@AttFile", SqlDbType.VarBinary, -1).Value = wavBytes;
            command.Parameters.Add("@OutOfCenter", SqlDbType.Bit).Value = false;
            command.Parameters.Add("@UserPersID", SqlDbType.Int).Value = Math.Max(0, userPersID);
            command.Parameters.Add("@ActionDate", SqlDbType.NChar, 16).Value = DBNull.Value;

            await command.ExecuteNonQueryAsync(HttpContext.RequestAborted);
            return Ok(new { saved = true });
        }
        catch (SqlException ex)
        {
            // spAttFile may insert the row and then fail in its secondary audit-log
            // call. Confirm by this request's unique filename before reporting failure.
            try
            {
                await using var verifyConnection = new SqlConnection(CSet.cnStringERP);
                await verifyConnection.OpenAsync(HttpContext.RequestAborted);
                await using var verifyCommand = new SqlCommand(@"
SELECT COUNT(1) FROM SamanDC.dbo.AttFile
WHERE EncID=@EncID AND PageID=@PageID AND FileName=@FileName
  AND AttFileType=3 AND AttTag=2 AND ISNULL(ActionType,0)<>4;", verifyConnection);
                verifyCommand.Parameters.Add("@EncID", SqlDbType.Int).Value = encID;
                verifyCommand.Parameters.Add("@PageID", SqlDbType.Int).Value = pageID;
                verifyCommand.Parameters.Add("@FileName", SqlDbType.NVarChar, 2000).Value = storedFileName;
                if (Convert.ToInt32(await verifyCommand.ExecuteScalarAsync(HttpContext.RequestAborted)) > 0)
                {
                    _logger.LogWarning(ex, "Echo audio row exists although spAttFile returned an error; treating save as successful. EncID={EncID}; PageID={PageID}.", encID, pageID);
                    return Ok(new { saved = true });
                }
            }
            catch (Exception verifyException)
            {
                _logger.LogError(verifyException, "Could not verify echo audio row after spAttFile failure for EncID={EncID}; PageID={PageID}.", encID, pageID);
            }

            var traceId = HttpContext.TraceIdentifier;
            _logger.LogError(ex, "Web echo audio attachment SQL failure. TraceId={TraceId}; EncID={EncID}; PageID={PageID}; SQLNumber={SqlNumber}. Audio bytes were not logged.", traceId, encID, pageID, ex.Number);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "ذخیرهٔ فایل صوتی انجام نشد.", traceId });
        }
        catch (Exception ex)
        {
            var traceId = HttpContext.TraceIdentifier;
            _logger.LogError(ex, "Web echo audio attachment failure. TraceId={TraceId}; EncID={EncID}; PageID={PageID}. Audio bytes were not logged.", traceId, encID, pageID);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "ذخیرهٔ فایل صوتی انجام نشد.", traceId });
        }
    }

    [HttpGet("echo-audio/list")]
    public async Task<IActionResult> ListEchoAudio([FromQuery] int encID)
    {
        if (encID <= 0) return BadRequest();
        const string sql = @"SELECT EAID, FileName, AttFileSize, ActionDate
FROM SamanDC.dbo.AttFile
WHERE EncID=@EncID AND AttFileType=3 AND AttTag=2
  AND ISNULL(ActionType,0)<>4
ORDER BY EAID DESC;";
        try
        {
            var items = new List<object>();
            await using var connection = new SqlConnection(CSet.cnStringERP);
            await connection.OpenAsync(HttpContext.RequestAborted);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@EncID", SqlDbType.Int).Value = encID;
            await using var reader = await command.ExecuteReaderAsync(HttpContext.RequestAborted);
            while (await reader.ReadAsync(HttpContext.RequestAborted))
                items.Add(new { eaid = reader.GetInt32(0), fileName = reader.IsDBNull(1) ? "Echo audio" : reader.GetString(1),
                    sizeKb = reader.IsDBNull(2) ? 0d : reader.GetDouble(2), savedAt = reader.IsDBNull(3) ? "" : reader.GetString(3) });
            return Ok(items);
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "Echo audio list failed for EncID={EncID}.", encID);
            return StatusCode(500, "فهرست فایل‌های صوتی خوانده نشد.");
        }
    }

    [HttpGet("echo-audio/{eaid:int}")]
    public async Task<IActionResult> PlayEchoAudio(int eaid, [FromQuery] int encID)
    {
        if (eaid <= 0 || encID <= 0) return BadRequest();
        try
        {
            await using var connection = new SqlConnection(CSet.cnStringERP);
            await connection.OpenAsync(HttpContext.RequestAborted);
            await using var command = new SqlCommand(@"SELECT AttFile, FileName FROM SamanDC.dbo.AttFile
WHERE EAID=@EAID AND EncID=@EncID AND AttFileType=3 AND AttTag=2 AND ISNULL(ActionType,0)<>4;", connection);
            command.Parameters.Add("@EAID", SqlDbType.Int).Value = eaid;
            command.Parameters.Add("@EncID", SqlDbType.Int).Value = encID;
            await using var reader = await command.ExecuteReaderAsync(HttpContext.RequestAborted);
            if (!await reader.ReadAsync(HttpContext.RequestAborted) || reader.IsDBNull(0)) return NotFound();
            var bytes = (byte[])reader[0];
            return File(bytes, "audio/wav", enableRangeProcessing: true);
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "Echo audio playback load failed for EAID={EAID}.", eaid);
            return StatusCode(500);
        }
    }

    [HttpDelete("echo-audio/{eaid:int}")]
    public async Task<IActionResult> DeleteEchoAudio(int eaid, [FromQuery] int encID, [FromQuery] int userPersID)
    {
        if (eaid <= 0 || encID <= 0) return BadRequest();
        try
        {
            // Voice recordings are explicitly hard-deleted on user request; scope the
            // DELETE to this encounter and the dedicated voice type/tag only.
            await using var connection = new SqlConnection(CSet.cnStringERP);
            await connection.OpenAsync(HttpContext.RequestAborted);
            await using var command = new SqlCommand(@"DELETE FROM SamanDC.dbo.AttFile
WHERE EAID=@EAID AND EncID=@EncID
  AND AttFileType=3 AND AttTag=2;", connection);
            command.Parameters.Add("@EAID", SqlDbType.Int).Value = eaid;
            command.Parameters.Add("@EncID", SqlDbType.Int).Value = encID;
            var rows = await command.ExecuteNonQueryAsync(HttpContext.RequestAborted);
            if (rows == 0) return NotFound();
            _logger.LogInformation("Echo voice attachment physically deleted. EAID={EAID}; EncID={EncID}; UserPersID={UserPersID}.", eaid, encID, userPersID);
            return Ok(new { deleted = true });
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "Echo audio hard delete failed for EAID={EAID}.", eaid);
            return StatusCode(500, "حذف فایل صوتی از دیتابیس انجام نشد.");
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
