using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using BLL.Models;

namespace UI.Components.Shared.UC.SF;

/// <summary>
/// Applies only explicitly named field/value clauses from a reviewed English transcript.
/// It never saves the report; the existing Save button remains the only persistence path.
/// </summary>
internal static class EchoVoiceFieldUpdater
{
    internal sealed record UpdateResult(int AppliedCount, IReadOnlyList<string> Applied, IReadOnlyList<string> Skipped,
        IReadOnlyList<string> AppliedProperties, IReadOnlyList<string> SkippedProperties);
    private sealed record Candidate(PropertyInfo Property, string Alias, string Label);

    private static readonly Dictionary<string, string[]> ExtraAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AtriumLASize"] = ["LA size", "left atrial size"],
        ["AtriumLADiameter"] = ["LA diameter", "left atrial diameter"],
        ["AtriumLAArea"] = ["LA area", "left atrial area"],
        ["AtriumRASize"] = ["RA size", "right atrial size"],
        ["AtriumRADiameter"] = ["RA diameter", "right atrial diameter"],
        ["AtriumRAArea"] = ["RA area", "right atrial area"],
        ["AtriumAorticRootSize"] = ["aortic root size"],
        ["AtriumAorticRootDiameter"] = ["aortic root diameter", "root diameter"],
        ["ArtiumIAS"] = ["IAS"], ["ArtiumIntact"] = ["IAS intact"],
        ["ArtiumASD"] = ["ASD"], ["ArtiumPFO"] = ["PFO"],
        ["LVEDD"] = ["LV EDD", "EDD"], ["LVESD"] = ["LV ESD", "ESD"],
        ["LVDIVS"] = ["LV DIVS", "DIVS"], ["LVDPW"] = ["LV DPW", "DPW"],
        ["LVIVS"] = ["LV IVS", "IVS"], ["LvSimpsons"] = ["Simpsons", "Simpson's"],
        ["LVDiastolicFunction"] = ["diastolic function", "LV diastolic function"],
        ["RVTapse"] = ["TAPSE"], ["RVTickness"] = ["RV thickness"],
        ["RVOTDiameter"] = ["RVOT diameter"], ["RVSM"] = ["RV S prime", "RVSM"],
        ["MitralRegurgitationSeverity"] = ["mitral regurgitation severity", "MR severity"],
        ["MitralStenosisType"] = ["mitral stenosis type"], ["MitralPHT"] = ["mitral PHT"],
        ["MitralPlanimetery"] = ["mitral planimetry"], ["Mitralprolaptic"] = ["mitral prolapse"],
        ["MitralprolapticNote"] = ["mitral prolapse note"], ["AortRegurgitationSeverity"] = ["aortic regurgitation severity", "AR severity"],
        ["AortStenosisType"] = ["aortic stenosis type"], ["AortAera"] = ["aortic area"],
        ["AortThoracicAort"] = ["thoracic aorta"], ["AortThoracicAortDiameter"] = ["thoracic aorta diameter"],
        ["AortLVOTDiameter"] = ["LVOT diameter"], ["AortLVOTPG"] = ["LVOT PG"],
        ["AortLVOTMG"] = ["LVOT MG"], ["AortLVOTVTI"] = ["LVOT VTI"],
        ["Aortprolaptic"] = ["aortic prolapse"], ["AortprolapticNote"] = ["aortic prolapse note"],
        ["TricRegurgitationSeverity"] = ["tricuspid regurgitation severity", "TR severity"],
        ["TricStenosisType"] = ["tricuspid stenosis type"], ["TricSPAPSeverity"] = ["SPAP severity"],
        ["TricTRPvel"] = ["TR P velocity", "TR Pvel"], ["TricSPAP"] = ["SPAP"],
        ["PlumRegurgitationSeverity"] = ["pulmonary regurgitation severity"],
        ["PlumStenosisType"] = ["pulmonary stenosis type"], ["PlumACT"] = ["pulmonary ACT"],
        ["IVCStatus"] = ["IVC status"], ["IVCRespiratoryCollapse"] = ["IVC respiratory collapse"],
        ["PEGrade"] = ["pericardial effusion grade"], ["Pericardium"] = ["pericardium status"],
        ["Recomendation"] = ["recommendation"], ["RecomendationNote"] = ["recommendation note"],
        ["Conclusion"] = ["conclusion"]
    };

    private static readonly Dictionary<string, string> ComboListByProperty = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AtriumLASize"] = "AdrSFEchoLASizeList", ["AtriumRASize"] = "AdrSFEchoRASizeList",
        ["AtriumAorticRootSize"] = "AdrSFEchoAorticRootSizeList", ["LVSize"] = "AdrSFEchoLVSizeList",
        ["LVFunction"] = "AdrSFEchoLVFunctionList", ["LVThickness"] = "AdrSFEchoLVThicknessList",
        ["LVDiastolicFunction"] = "AdrSFEchoDiastolicFunctionList", ["RVSize"] = "AdrSFEchoRVSizeList",
        ["RVFunction"] = "AdrSFEchoRVFunctionList", ["MitralRegurgitationSeverity"] = "AdrSFEchoRegurgitationSeverityList",
        ["MitralStenosisType"] = "AdrSFEchoStenosisTypeList", ["AortRegurgitationSeverity"] = "AdrSFEchoRegurgitationSeverityList",
        ["AortStenosisType"] = "AdrSFEchoStenosisTypeList", ["AortThoracicAort"] = "AdrSFEchoThoracicAortList",
        ["TricRegurgitationSeverity"] = "AdrSFEchoRegurgitationSeverityList", ["TricStenosisType"] = "AdrSFEchoStenosisTypeList",
        ["TricSPAPSeverity"] = "AdrSFEchoSPAPSeverityList", ["PlumRegurgitationSeverity"] = "AdrSFEchoRegurgitationSeverityList",
        ["PlumStenosisType"] = "AdrSFEchoStenosisTypeList", ["IVCStatus"] = "AdrSFEchoIVCStatus",
        ["IVCRespiratoryCollapse"] = "AdrSFEchoIVCRespiratoryCollapse", ["Pericardium"] = "AdrSFEchoPericardiumList",
        ["PEGrade"] = "AdrSFEchoPEGradeList"
    };

    public static UpdateResult Apply(object model, string transcript, IReadOnlyDictionary<string, List<ADR>> optionLists)
    {
        var applied = new List<string>();
        var skipped = new List<string>();
        var appliedProperties = new List<string>();
        var skippedProperties = new List<string>();
        var candidates = BuildCandidates(model.GetType());
        var hits = FindFieldHits(transcript, candidates);

        for (var i = 0; i < hits.Count; i++)
        {
            var hit = hits[i];
            var end = i + 1 < hits.Count ? hits[i + 1].Index : transcript.Length;
            var rawValue = transcript[(hit.Index + hit.Alias.Length)..end].Trim(' ', ':', ',', ';', '.', '-', '—');
            rawValue = Regex.Replace(rawValue, @"^(?:is|equals|of)\s+", "", RegexOptions.IgnoreCase).Trim();
            if (rawValue.Length == 0)
            {
                var targetType = Nullable.GetUnderlyingType(hit.Property.PropertyType) ?? hit.Property.PropertyType;
                if (targetType == typeof(bool) && Normalize(hit.Alias).Contains("intact", StringComparison.Ordinal))
                {
                    hit.Property.SetValue(model, true);
                    applied.Add(hit.Label);
                    appliedProperties.Add(hit.Property.Name);
                }
                else { skipped.Add(hit.Label); skippedProperties.Add(hit.Property.Name); }
                continue;
            }

            try
            {
                if (!TrySet(model, hit.Property, rawValue, optionLists))
                {
                    skipped.Add(hit.Label);
                    skippedProperties.Add(hit.Property.Name);
                    continue;
                }
                applied.Add(hit.Label);
                appliedProperties.Add(hit.Property.Name);
            }
            catch
            {
                skipped.Add(hit.Label);
                skippedProperties.Add(hit.Property.Name);
            }
        }

        return new UpdateResult(applied.Count, applied, skipped, appliedProperties.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            skippedProperties.Distinct(StringComparer.OrdinalIgnoreCase).ToArray());
    }

    private static List<Candidate> BuildCandidates(Type type)
    {
        var result = new List<Candidate>();
        foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
        {
            if (!property.CanWrite || property.Name is "SFHeartEchoID" or "CRUD" or "EncID" or "PageID" or "ServiceCode" or "UserPersID" or "Date")
                continue;
            var labels = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                Humanize(property.Name), property.Name
            };
            if (ExtraAliases.TryGetValue(property.Name, out var extras))
                foreach (var alias in extras) labels.Add(alias);
            AddAnatomyAliases(property.Name, labels);
            foreach (var label in labels.Where(x => x.Length >= 3))
                result.Add(new Candidate(property, label, Humanize(property.Name)));
        }
        return result.OrderByDescending(x => x.Alias.Length).ToList();
    }

    private static List<(PropertyInfo Property, string Alias, string Label, int Index)> FindFieldHits(string transcript, List<Candidate> candidates)
    {
        var hits = new List<(PropertyInfo, string, string, int)>();
        foreach (var candidate in candidates)
        {
            var start = 0;
            while (start < transcript.Length)
            {
                var index = transcript.IndexOf(candidate.Alias, start, StringComparison.OrdinalIgnoreCase);
                if (index < 0) break;
                var before = index == 0 ? ' ' : transcript[index - 1];
                var afterIndex = index + candidate.Alias.Length;
                var after = afterIndex >= transcript.Length ? ' ' : transcript[afterIndex];
                var boundaryBefore = char.IsWhiteSpace(before) || before is ':' or ';' or ',' or '.';
                var boundaryAfter = char.IsWhiteSpace(after) || after is ':' or ';' or ',' or '.';
                var hasAssignmentCue = afterIndex < transcript.Length &&
                    Regex.IsMatch(transcript[afterIndex..Math.Min(transcript.Length, afterIndex + 12)], @"^\s*(?::|is\b|equals\b)", RegexOptions.IgnoreCase);
                if (boundaryBefore && (boundaryAfter || hasAssignmentCue))
                    hits.Add((candidate.Property, candidate.Alias, candidate.Label, index));
                start = index + candidate.Alias.Length;
            }
        }

        // At one position, keep the most specific alias. Ignore duplicate property hits.
        return hits.OrderBy(x => x.Item4).ThenByDescending(x => x.Item2.Length)
            .GroupBy(x => x.Item4).Select(g => g.First())
            .GroupBy(x => x.Item1.Name).SelectMany(g => g.OrderBy(x => x.Item4).Take(1))
            .Select(x => (x.Item1, x.Item2, x.Item3, x.Item4)).OrderBy(x => x.Item4).ToList();
    }

    private static bool TrySet(object model, PropertyInfo property, string rawValue, IReadOnlyDictionary<string, List<ADR>> optionLists)
    {
        if (ComboListByProperty.TryGetValue(property.Name, out var listName))
        {
            if (!optionLists.TryGetValue(listName, out var options)) return false;
            var normalized = Normalize(rawValue);
            var match = options.FirstOrDefault(o => Normalize(o.Name ?? "") == normalized);
            if (match is null) return false;
            SetConverted(model, property, match.ID);
            return true;
        }

        var targetType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
        if (targetType == typeof(bool))
        {
            var status = Normalize(rawValue);
            if (Regex.IsMatch(status, @"\b(absent|negative|no|not present|intact no|false|normal no)\b"))
                property.SetValue(model, false);
            else if (Regex.IsMatch(status, @"\b(present|positive|yes|intact|abnormal|true|checked)\b"))
                property.SetValue(model, true);
            else return false;
            return true;
        }

        if (targetType == typeof(string) && IsFreeTextField(property.Name))
        {
            property.SetValue(model, rawValue.Trim());
            return true;
        }

        if (!TryParseEnglishNumber(rawValue, out var numeric)) return false;
        if (property.Name.Equals("LVEF", StringComparison.OrdinalIgnoreCase) && (numeric < 0 || numeric > 100)) return false;
        if (targetType == typeof(string))
            property.SetValue(model, numeric.ToString(CultureInfo.InvariantCulture));
        else
            property.SetValue(model, Convert.ChangeType(numeric, targetType, CultureInfo.InvariantCulture));
        return true;
    }

    private static bool IsFreeTextField(string name) =>
        name.EndsWith("Note", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Conclusion", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Recomendation", StringComparison.OrdinalIgnoreCase);

    private static bool TryParseEnglishNumber(string raw, out decimal value)
    {
        var normalized = NormalizeDigits(raw);
        var numberMatch = Regex.Match(normalized, @"(?<![\w])[-+]?\d+(?:[\.,]\d+)?");
        if (numberMatch.Success && decimal.TryParse(numberMatch.Value.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out value))
            return true;

        var small = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["zero"] = 0, ["one"] = 1, ["two"] = 2, ["three"] = 3, ["four"] = 4, ["five"] = 5,
            ["six"] = 6, ["seven"] = 7, ["eight"] = 8, ["nine"] = 9, ["ten"] = 10,
            ["eleven"] = 11, ["twelve"] = 12, ["thirteen"] = 13, ["fourteen"] = 14, ["fifteen"] = 15,
            ["sixteen"] = 16, ["seventeen"] = 17, ["eighteen"] = 18, ["nineteen"] = 19,
            ["twenty"] = 20, ["thirty"] = 30, ["forty"] = 40, ["fifty"] = 50, ["sixty"] = 60,
            ["seventy"] = 70, ["eighty"] = 80, ["ninety"] = 90
        };
        var tokens = Regex.Matches(normalized.ToLowerInvariant(), @"[a-z]+")
            .Select(m => m.Value).ToArray();
        var point = Array.IndexOf(tokens, "point");
        if (point > 0 && point < tokens.Length - 1 && TryParseCardinal(tokens[..point], small, out var whole))
        {
            var fractionDigits = new System.Text.StringBuilder();
            foreach (var token in tokens[(point + 1)..])
            {
                if (small.TryGetValue(token, out var digit) && digit >= 0 && digit <= 9)
                    fractionDigits.Append(digit);
                else if (token != "and") break;
            }
            if (fractionDigits.Length > 0 && decimal.TryParse($"{whole.ToString(CultureInfo.InvariantCulture)}.{fractionDigits}", NumberStyles.Number, CultureInfo.InvariantCulture, out value))
                return true;
        }
        return TryParseCardinal(tokens, small, out value);
    }

    private static bool TryParseCardinal(string[] tokens, Dictionary<string, int> small, out decimal value)
    {
        var total = 0;
        var current = 0;
        var found = false;
        foreach (var token in tokens)
        {
            if (token == "and") continue;
            if (small.TryGetValue(token, out var n)) { current += n; found = true; continue; }
            if (token == "hundred" && current > 0) { current *= 100; found = true; continue; }
            if (token == "thousand" && current > 0) { total += current * 1000; current = 0; found = true; continue; }
        }
        value = total + current;
        return found;
    }

    private static void SetConverted(object model, PropertyInfo property, object value)
    {
        var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
        property.SetValue(model, Convert.ChangeType(value, type, CultureInfo.InvariantCulture));
    }

    private static void AddAnatomyAliases(string propertyName, HashSet<string> aliases)
    {
        var name = propertyName;
        if (name.StartsWith("WM", StringComparison.Ordinal))
        {
            var rest = name[2..];
            foreach (var region in new[] { "Anterior", "Inferior", "Leteral", "Posterior", "Septal", "Apical" })
                if (rest.StartsWith(region, StringComparison.Ordinal))
                {
                    var metric = rest[region.Length..];
                    aliases.Add($"{ReplaceTerms(region)} {ReplaceTerms(metric)}");
                    aliases.Add($"{ReplaceTerms(metric)} {ReplaceTerms(region)}");
                }
        }

        foreach (var (prefix, replacement) in new[]
                 {
                     ("Aort", "aortic"), ("Tric", "tricuspid"), ("Plum", "pulmonary"),
                     ("Artium", "atrial"), ("Atrium", "atrial"), ("Leteral", "lateral")
                 })
        {
            if (name.StartsWith(prefix, StringComparison.Ordinal))
                aliases.Add(Humanize(replacement + name[prefix.Length..]));
        }
    }

    private static string Humanize(string value)
    {
        value = Regex.Replace(value, @"([A-Z]+)([A-Z][a-z])", "$1 $2");
        value = Regex.Replace(value, @"([a-z0-9])([A-Z])", "$1 $2");
        return ReplaceTerms(value).ToLowerInvariant().Trim();
    }

    private static string ReplaceTerms(string value) => value
        .Replace("Aort", "Aortic", StringComparison.OrdinalIgnoreCase)
        .Replace("Tric", "Tricuspid", StringComparison.OrdinalIgnoreCase)
        .Replace("Plum", "Pulmonary", StringComparison.OrdinalIgnoreCase)
        .Replace("Artium", "Atrial", StringComparison.OrdinalIgnoreCase)
        .Replace("Atrium", "Atrial", StringComparison.OrdinalIgnoreCase)
        .Replace("Leteral", "Lateral", StringComparison.OrdinalIgnoreCase)
        .Replace("prolaptic", "prolapse", StringComparison.OrdinalIgnoreCase)
        .Replace("Tickness", "Thickness", StringComparison.OrdinalIgnoreCase)
        .Replace("Aera", "Area", StringComparison.OrdinalIgnoreCase)
        .Replace("Planimetery", "Planimetry", StringComparison.OrdinalIgnoreCase)
        .Replace("Recomendation", "Recommendation", StringComparison.OrdinalIgnoreCase);

    private static string Normalize(string value) => Regex.Replace(ReplaceTerms(value).ToLowerInvariant(), @"[^a-z0-9]+", " ").Trim();

    private static string NormalizeDigits(string value)
    {
        const string persian = "۰۱۲۳۴۵۶۷۸۹";
        const string arabic = "٠١٢٣٤٥٦٧٨٩";
        for (var i = 0; i < 10; i++) value = value.Replace(persian[i], (char)('0' + i)).Replace(arabic[i], (char)('0' + i));
        return value;
    }
}
