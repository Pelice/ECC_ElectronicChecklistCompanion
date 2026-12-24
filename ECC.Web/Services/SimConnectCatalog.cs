using System.Text.Json;

namespace ECC.Web.Services
{
    public sealed class SimConnectCatalog : ISimConnectCatalog
    {
        private static readonly string[] SupportedDataTypes =
        {
            "FLOAT64",
            "FLOAT32",
            "INT32",
            "INT64",
            "STRING8",
            "STRING32",
            "STRING64",
            "STRING128",
            "STRING256",
            "STRING260"
        };

        private readonly Dictionary<string, string> _variableDataTypes = new(StringComparer.OrdinalIgnoreCase);

        public SimConnectCatalog(IWebHostEnvironment environment)
        {
            var filePath = Path.Combine(environment.ContentRootPath, "Data", "simvars.json");
            var variables = JsonSerializer.Deserialize<List<string>>(File.ReadAllText(filePath))
                ?? new List<string>();

            Variables = variables
                .Where(variable => !string.IsNullOrWhiteSpace(variable) &&
                    !variable.Equals("NONE", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(variable => variable)
                .ToList();
            DataTypes = SupportedDataTypes;

            var typesFilePath = Path.Combine(environment.ContentRootPath, "Data", "simvar-types.json");
            if (!File.Exists(typesFilePath))
                return;

            var documentedTypes = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(typesFilePath))
                ?? new Dictionary<string, string>();
            foreach (var entry in documentedTypes)
            {
                if (string.IsNullOrWhiteSpace(entry.Key) || string.IsNullOrWhiteSpace(entry.Value))
                    continue;

                var dataType = entry.Value.Trim().ToUpperInvariant();
                if (SupportedDataTypes.Contains(dataType))
                    _variableDataTypes[entry.Key.Trim()] = dataType;
            }
        }

        public IReadOnlyList<string> Variables { get; }
        public IReadOnlyList<string> DataTypes { get; }

        public string? GetDataType(string? variableName)
        {
            if (string.IsNullOrWhiteSpace(variableName))
                return null;

            return _variableDataTypes.TryGetValue(variableName.Trim(), out var dataType) ? dataType : null;
        }
    }
}
