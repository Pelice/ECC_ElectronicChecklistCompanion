namespace ECC.Web.ErrorHandling
{
    public class ErrorDetails
    {
        public Guid ErrorId { get; set; } = Guid.NewGuid();
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public string ExceptionType { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string StackTrace { get; set; } = string.Empty;
        public string? InnerExceptionType { get; set; }
        public string? InnerExceptionMessage { get; set; }
        public string? InnerExceptionStackTrace { get; set; }
        public string RequestPath { get; set; } = string.Empty;
        public string RequestMethod { get; set; } = string.Empty;
        public string? UserAgent { get; set; }
        public string EnvironmentName { get; set; } = string.Empty;
        public string DotNetVersion { get; set; } = string.Empty;
        public string OSVersion { get; set; } = string.Empty;
        public string MachineName { get; set; } = string.Empty;
        public string? ExceptionDataJson { get; set; }

        /// <summary>
        /// Generates a Markdown report ready to be pasted into a GitHub issue.
        /// </summary>
        public string ToGitHubMarkdown()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("## 🐛 Error report — ECC");
            sb.AppendLine();
            sb.AppendLine($"**Error ID:** `{ErrorId}`");
            sb.AppendLine($"**Timestamp (UTC):** {Timestamp:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"**Environment:** {EnvironmentName}");
            sb.AppendLine();
            sb.AppendLine("### Exception");
            sb.AppendLine();
            sb.AppendLine($"- **Type:** `{ExceptionType}`");
            sb.AppendLine($"- **Message:** `{Message.Replace("`", "'")}`");
            if (!string.IsNullOrEmpty(InnerExceptionType))
            {
                sb.AppendLine($"- **Inner exception:** `{InnerExceptionType}` — `{InnerExceptionMessage}`");
            }
            sb.AppendLine();
            sb.AppendLine("### Stack trace");
            sb.AppendLine();
            sb.AppendLine("```");
            sb.AppendLine(StackTrace);
            if (!string.IsNullOrEmpty(InnerExceptionStackTrace))
            {
                sb.AppendLine();
                sb.AppendLine("--- Inner exception ---");
                sb.AppendLine(InnerExceptionStackTrace);
            }
            sb.AppendLine("```");
            sb.AppendLine();
            sb.AppendLine("### Request");
            sb.AppendLine();
            sb.AppendLine($"- **Method:** {RequestMethod}");
            sb.AppendLine($"- **Path:** `{RequestPath}`");
            if (!string.IsNullOrEmpty(UserAgent))
                sb.AppendLine($"- **User-Agent:** `{UserAgent}`");
            sb.AppendLine();
            sb.AppendLine("### Environment");
            sb.AppendLine();
            sb.AppendLine($"- **.NET:** {DotNetVersion}");
            sb.AppendLine($"- **OS:** {OSVersion}");
            sb.AppendLine($"- **Machine:** {MachineName}");
            if (!string.IsNullOrEmpty(ExceptionDataJson))
            {
                sb.AppendLine();
                sb.AppendLine("### Exception data");
                sb.AppendLine();
                sb.AppendLine("```json");
                sb.AppendLine(ExceptionDataJson);
                sb.AppendLine("```");
            }
            sb.AppendLine();
            sb.AppendLine("---");
            sb.AppendLine("*Report generated automatically by ECC error page.*");
            return sb.ToString();
        }
    }
}
