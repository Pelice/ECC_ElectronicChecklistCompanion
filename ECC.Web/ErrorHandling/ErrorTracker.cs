using System.Collections.Concurrent;

namespace ECC.Web.ErrorHandling
{
    /// <summary>
    /// Centralized in-memory store for unhandled errors.
    /// Errors are kept for the lifetime of the application process.
    /// </summary>
    public class ErrorTracker
    {
        private readonly ConcurrentDictionary<Guid, ErrorDetails> _errors = new();
        private readonly ILogger<ErrorTracker> _logger;

        public ErrorTracker(ILogger<ErrorTracker> logger)
        {
            _logger = logger;
        }

        public void Track(ErrorDetails details)
        {
            _errors[details.ErrorId] = details;
            _logger.LogError(
                "Error tracked: {ErrorId} — {ExceptionType}: {Message}",
                details.ErrorId, details.ExceptionType, details.Message);
        }

        public ErrorDetails? GetById(Guid errorId)
        {
            return _errors.TryGetValue(errorId, out var details) ? details : null;
        }

        public IReadOnlyCollection<ErrorDetails> GetAll() => _errors.Values.ToList().AsReadOnly();

        public int Count => _errors.Count;
    }
}
