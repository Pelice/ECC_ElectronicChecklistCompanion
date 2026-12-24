using ECC.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Moq;

namespace ECC.Tests.Web.Admin
{
    public class SimConnectCatalogTests
    {
        [Fact]
        public void Catalog_LoadsDistinctVariablesAndSupportedDataTypes()
        {
            var folder = Path.Combine(Path.GetTempPath(), $"ECCCatalogTests_{Guid.NewGuid()}");
            Directory.CreateDirectory(Path.Combine(folder, "Data"));
            File.WriteAllText(
                Path.Combine(folder, "Data", "simvars.json"),
                "[\"NONE\",\"ZULU TIME\",\"AIRSPEED TRUE\",\"AIRSPEED TRUE\"]");
            File.WriteAllText(
                Path.Combine(folder, "Data", "simvar-types.json"),
                "{\"AIRSPEED TRUE\":\"FLOAT64\",\"LIGHT BEACON ON\":\"INT32\",\"ADF IDENT\":\"STRING256\",\"UNKNOWN\":\"NOT_A_TYPE\"}");
            var environment = new Mock<IWebHostEnvironment>();
            environment.SetupGet(e => e.ContentRootPath).Returns(folder);

            var catalog = new SimConnectCatalog(environment.Object);

            Assert.Equal(new[] { "AIRSPEED TRUE", "ZULU TIME" }, catalog.Variables);
            Assert.Contains("FLOAT64", catalog.DataTypes);
            Assert.Contains("STRING256", catalog.DataTypes);
            Assert.DoesNotContain("STRINGV", catalog.DataTypes);
            Assert.Equal("FLOAT64", catalog.GetDataType("airspeed true"));
            Assert.Equal("INT32", catalog.GetDataType("LIGHT BEACON ON"));
            Assert.Equal("STRING256", catalog.GetDataType("ADF IDENT"));
            Assert.Null(catalog.GetDataType("ZULU TIME"));
            Assert.Null(catalog.GetDataType("UNKNOWN"));
        }
    }
}
