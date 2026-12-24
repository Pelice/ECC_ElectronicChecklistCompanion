using ECC.Core;
using ECC.Data.Models;

namespace ECC.Tests.Core
{
    public class UtilsTests
    {
        [Fact]
        public void GetLocalIPAddress_ReturnsValidIPv4()
        {
            // Act
            var ip = Utils.GetLocalIPAddress();

            // Assert
            Assert.NotNull(ip);
            Assert.Matches(@"^\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}$", ip);
        }

        [Fact]
        public void ChecklistFileExampleGeneration_CreatesValidJsonFile()
        {
            // Arrange
            var tempFolder = Path.Combine(Path.GetTempPath(), $"ECCUtilsTests_{Guid.NewGuid()}");
            Directory.CreateDirectory(tempFolder);

            try
            {
                // Act
                Utils.ChecklistFileExampleGeneration(tempFolder);

                // Assert
                var jsonFile = Path.Combine(tempFolder, "example.json");
                Assert.True(File.Exists(jsonFile));

                var json = File.ReadAllText(jsonFile);
                Assert.NotNull(json);
                Assert.Contains("Example", json);
                Assert.Contains("Secure cabin", json);
            }
            finally
            {
                if (Directory.Exists(tempFolder))
                    Directory.Delete(tempFolder, recursive: true);
            }
        }
    }
}
