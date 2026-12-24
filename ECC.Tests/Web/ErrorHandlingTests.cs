using ECC.Web.ErrorHandling;
using Microsoft.Extensions.Logging;
using Moq;

namespace ECC.Tests.Web.ErrorHandling
{
    public class ErrorDetailsTests
    {
        [Fact]
        public void ToGitHubMarkdown_ContainsAllKeySections()
        {
            // Arrange
            var details = new ErrorDetails
            {
                ExceptionType = "System.InvalidOperationException",
                Message = "Something failed",
                StackTrace = "at MyApp.Foo()",
                RequestPath = "/admin/checklist/new",
                RequestMethod = "GET",
                EnvironmentName = "Development",
                DotNetVersion = "10.0.0",
                OSVersion = "Windows 11",
                MachineName = "TEST-PC"
            };

            // Act
            var markdown = details.ToGitHubMarkdown();

            // Assert
            Assert.Contains("Error report", markdown);
            Assert.Contains("System.InvalidOperationException", markdown);
            Assert.Contains("Something failed", markdown);
            Assert.Contains("at MyApp.Foo()", markdown);
            Assert.Contains("/admin/checklist/new", markdown);
            Assert.Contains("Development", markdown);
            Assert.Contains("10.0.0", markdown);
            Assert.Contains(details.ErrorId.ToString(), markdown);
        }

        [Fact]
        public void ToGitHubMarkdown_IncludesInnerException_WhenPresent()
        {
            // Arrange
            var details = new ErrorDetails
            {
                ExceptionType = "System.Exception",
                Message = "Outer",
                InnerExceptionType = "System.NullReferenceException",
                InnerExceptionMessage = "Inner failed",
                InnerExceptionStackTrace = "at Inner.Foo()"
            };

            // Act
            var markdown = details.ToGitHubMarkdown();

            // Assert
            Assert.Contains("System.NullReferenceException", markdown);
            Assert.Contains("Inner failed", markdown);
            Assert.Contains("at Inner.Foo()", markdown);
        }

        [Fact]
        public void ToGitHubMarkdown_IncludesExceptionData_WhenPresent()
        {
            // Arrange
            var details = new ErrorDetails
            {
                ExceptionType = "System.Exception",
                Message = "Test",
                ExceptionDataJson = "{\n  \"key\": \"value\"\n}"
            };

            // Act
            var markdown = details.ToGitHubMarkdown();

            // Assert
            Assert.Contains("Exception data", markdown);
            Assert.Contains("\"key\": \"value\"", markdown);
        }

        [Fact]
        public void ErrorDetails_DefaultValues_AreSet()
        {
            // Act
            var details = new ErrorDetails();

            // Assert
            Assert.NotEqual(Guid.Empty, details.ErrorId);
            Assert.NotEqual(default(DateTime), details.Timestamp);
        }
    }

    public class ErrorTrackerTests
    {
        private readonly ErrorTracker _tracker;

        public ErrorTrackerTests()
        {
            var mockLogger = new Mock<ILogger<ErrorTracker>>();
            _tracker = new ErrorTracker(mockLogger.Object);
        }

        [Fact]
        public void Track_AndGetById_ReturnsDetails()
        {
            // Arrange
            var details = new ErrorDetails { Message = "Test error" };

            // Act
            _tracker.Track(details);
            var retrieved = _tracker.GetById(details.ErrorId);

            // Assert
            Assert.NotNull(retrieved);
            Assert.Equal("Test error", retrieved.Message);
        }

        [Fact]
        public void GetById_UnknownId_ReturnsNull()
        {
            // Act
            var result = _tracker.GetById(Guid.NewGuid());

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public void GetAll_ReturnsAllTrackedErrors()
        {
            // Arrange
            _tracker.Track(new ErrorDetails { Message = "Error 1" });
            _tracker.Track(new ErrorDetails { Message = "Error 2" });

            // Act
            var all = _tracker.GetAll();

            // Assert
            Assert.Equal(2, all.Count);
        }

        [Fact]
        public void Count_ReflectsTrackedErrors()
        {
            // Arrange & Act
            _tracker.Track(new ErrorDetails());

            // Assert
            Assert.Equal(1, _tracker.Count);
        }
    }
}
