using System.Globalization;
using System.Text;
using ECC.Core;
using ECC.Data.Models;

namespace ECC.Web.Services
{
    public sealed class SimConnectAutoMatcher : ISimConnectAutoMatcher
    {
        private static readonly HashSet<string> IgnoredTokens = new(StringComparer.OrdinalIgnoreCase)
        {
            "A", "AN", "AND", "CHECK", "CLOSE", "CONFIRM", "DOWN", "ENSURE", "FOR", "OF",
            "OFF", "ON", "OPEN", "SET", "THE", "TO", "UP", "VERIFY"
        };

        private static readonly Dictionary<string, string> CommonAliases = new(StringComparer.OrdinalIgnoreCase)
        {
            ["landing gear"] = "GEAR HANDLE POSITION",
            ["gear"] = "GEAR HANDLE POSITION",
            ["parking brake"] = "BRAKE PARKING INDICATOR",
            ["brake parking"] = "BRAKE PARKING INDICATOR",
            ["speed brake"] = "SPOILERS HANDLE POSITION",
            ["speed brakes"] = "SPOILERS HANDLE POSITION",
            ["spoiler"] = "SPOILERS HANDLE POSITION",
            ["spoilers"] = "SPOILERS HANDLE POSITION",
            ["flaps"] = "FLAPS HANDLE INDEX",
            ["beacon"] = "LIGHT BEACON ON",
            ["beacon light"] = "LIGHT BEACON ON",
            ["strobe"] = "LIGHT STROBE ON",
            ["strobes"] = "LIGHT STROBE ON",
            ["landing light"] = "LIGHT LANDING ON",
            ["landing lights"] = "LIGHT LANDING ON",
            ["taxi light"] = "LIGHT TAXI ON",
            ["taxi lights"] = "LIGHT TAXI ON",
            ["battery"] = "ELECTRICAL MASTER BATTERY",
            ["battery master"] = "ELECTRICAL MASTER BATTERY",
            ["fuel pump"] = "GENERAL ENG FUEL PUMP SWITCH",
            ["fuel pumps"] = "GENERAL ENG FUEL PUMP SWITCH",
            ["pitot heat"] = "PITOT HEAT",
            ["starter"] = "GENERAL ENG STARTER",
            ["airspeed"] = "AIRSPEED TRUE",
            ["indicated airspeed"] = "AIRSPEED INDICATED",
            ["true airspeed"] = "AIRSPEED TRUE",
            ["altitude"] = "INDICATED ALTITUDE",
            ["heading"] = "PLANE HEADING DEGREES MAGNETIC"
        };

        private readonly ISimConnectCatalog _catalog;
        private readonly List<VariableEntry> _variables;
        private readonly Dictionary<string, string> _variablesByNormalizedName;

        public SimConnectAutoMatcher(ISimConnectCatalog catalog)
        {
            ArgumentNullException.ThrowIfNull(catalog);
            _catalog = catalog;

            _variables = catalog.Variables
                .Where(variable => !string.IsNullOrWhiteSpace(variable))
                .Select(variable => new VariableEntry(variable, Normalize(variable)))
                .Where(variable => variable.NormalizedName.Length > 0)
                .ToList();

            _variablesByNormalizedName = _variables
                .GroupBy(variable => variable.NormalizedName, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    group => group.Key,
                    group => group.First().Name,
                    StringComparer.OrdinalIgnoreCase);
        }

        public void ApplyAutomaticMatches(Checklist checklist)
        {
            ArgumentNullException.ThrowIfNull(checklist);

            foreach (var item in checklist.Sections.SelectMany(section => section.ChecklistItems))
            {
                // A manually selected variable always wins over the automatic suggestion.
                if (!string.IsNullOrWhiteSpace(item.SimConnect_VarID))
                    continue;

                var variable = FindVariable(item.Description);
                if (variable == null)
                    continue;

                item.SimConnect_VarID = variable;
                item.SimConnect_DataType = _catalog.GetDataType(variable) ?? "FLOAT64";
            }
        }

        private string? FindVariable(string? description)
        {
            var normalizedDescription = Normalize(description);
            if (normalizedDescription.Length == 0)
                return null;

            if (_variablesByNormalizedName.TryGetValue(normalizedDescription, out var exactMatch))
                return exactMatch;

            var descriptionTokens = normalizedDescription
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(token => !IgnoredTokens.Contains(token))
                .ToList();
            var descriptionTokenSet = descriptionTokens.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var meaningfulDescription = string.Join(" ", descriptionTokens);

            if (CommonAliases.TryGetValue(meaningfulDescription, out var alias) &&
                _variablesByNormalizedName.TryGetValue(Normalize(alias), out var aliasMatch))
            {
                return aliasMatch;
            }

            if (descriptionTokens.Count == 0)
                return null;

            VariableEntry? match = null;
            var ambiguous = false;

            foreach (var variable in _variables)
            {
                // Require every meaningful word from the item name to occur in the SimVar.
                // If more than one variable qualifies, leave the item unconfigured.
                if (!descriptionTokenSet.IsSubsetOf(variable.Tokens))
                    continue;

                if (match != null)
                {
                    ambiguous = true;
                    break;
                }

                match = variable;
            }

            return ambiguous ? null : match?.Name;
        }

        private static HashSet<string> Tokenize(string normalizedValue)
        {
            return normalizedValue
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        private static string Normalize(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            var decomposed = value.Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(decomposed.Length);

            foreach (var character in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                    continue;

                builder.Append(char.IsLetterOrDigit(character) ? char.ToUpperInvariant(character) : ' ');
            }

            return string.Join(" ", builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }

        private sealed record VariableEntry(string Name, string NormalizedName)
        {
            public HashSet<string> Tokens { get; } = Tokenize(NormalizedName);
        }
    }
}
