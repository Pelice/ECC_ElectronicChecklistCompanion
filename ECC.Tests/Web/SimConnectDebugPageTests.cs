using Bunit;
using ECC.Core;
using ECC.Data.Models;
using ECC.Web.Components.Layout;
using ECC.Web.Components.Pages;
using ECC.Web.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Moq;

namespace ECC.Tests.Web.Admin
{
    public class SimConnectDebugPageTests : TestContext
    {
        private readonly Mock<ISimConnectCatalog> _catalog = new();
        private readonly Mock<ISimConnectReader> _reader = new();
        private readonly SimConnectConnectionStatus _status = new();

        public SimConnectDebugPageTests()
        {
            Services.AddLogging();
            Services.AddMudServices();
            JSInterop.Mode = JSRuntimeMode.Loose;

            _catalog.SetupGet(c => c.Variables).Returns(new List<string>
            {
                "AIRSPEED TRUE",
                "GEAR HANDLE POSITION"
            });
            _catalog.SetupGet(c => c.DataTypes).Returns(new List<string> { "FLOAT64", "STRING256" });
            Services.AddSingleton(_catalog.Object);
            Services.AddSingleton(_reader.Object);
            Services.AddSingleton(_status);
            Services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["SimConnect:DebugPollingIntervalSeconds"] = "60"
                })
                .Build());
        }

        [Fact]
        public void DebugPage_ReadsAndDisplaysAllVariablesWithoutPagination()
        {
            var variables = Enumerable.Range(1, 12)
                .Select(index => index == 1 ? "AIRSPEED TRUE" : $"VARIABLE {index:00}")
                .ToList();
            _catalog.SetupGet(c => c.Variables).Returns(variables);
            foreach (var variable in variables)
            {
                _catalog.Setup(c => c.GetDataType(variable))
                    .Returns(variable == "AIRSPEED TRUE" ? "FLOAT64" : "INT32");
            }
            _status.SetConnected(true);
            _reader.Setup(r => r.CheckConnectionAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            _reader.Setup(r => r.ReadAsync(
                    It.IsAny<IEnumerable<ChecklistItem>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((IEnumerable<ChecklistItem> items, CancellationToken _) =>
                    (IReadOnlyList<SimConnectReading>)items.Select(item => new SimConnectReading
                    {
                        Description = item.Description ?? string.Empty,
                        VariableName = item.SimConnect_VarID ?? string.Empty,
                        DataType = item.SimConnect_DataType ?? "FLOAT64",
                        Value = "123.45"
                    }).ToList());

            RenderComponent<MudPopoverProvider>();
            var cut = RenderComponent<SimConnectDebugPage>();

            cut.WaitForAssertion(() =>
            {
                Assert.Contains("AIRSPEED TRUE", cut.Markup);
                Assert.Contains("VARIABLE 12", cut.Markup);
                Assert.Contains("123.45", cut.Markup);
                Assert.Contains("INT32", cut.Markup);
                Assert.DoesNotContain("Read as data type", cut.Markup);
                Assert.DoesNotContain("Next", cut.Markup);
                Assert.DoesNotContain("Previous", cut.Markup);
            });
        }

        [Fact]
        public async Task DebugPage_Offline_DoesNotReadOrShowConnectionErrors()
        {
            _status.SetConnected(false);
            RenderComponent<MudPopoverProvider>();
            var cut = RenderComponent<SimConnectDebugPage>();

            await cut.InvokeAsync(() => Refresh(cut));

            Assert.Contains("AIRSPEED TRUE", cut.Markup);
            Assert.DoesNotContain("Unable to connect", cut.Markup);
            Assert.DoesNotContain("Waiting", cut.Markup);
            _reader.Verify(r => r.ReadAsync(
                It.IsAny<IEnumerable<ChecklistItem>>(),
                It.IsAny<CancellationToken>()), Times.Never);
            _reader.Verify(r => r.CheckConnectionAsync(
                It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DebugPage_ConnectionFailure_DoesNotShowRawErrorInRows()
        {
            const string connectionError = "Unable to connect to MSFS at localhost:500. Could not connect to Flight Simulator: Unexpected HRESULT has been returned from a call to a COM component.";
            _status.SetConnected(true);
            _reader.Setup(r => r.CheckConnectionAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            _reader.Setup(r => r.ReadAsync(
                    It.IsAny<IEnumerable<ChecklistItem>>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException(connectionError));

            RenderComponent<MudPopoverProvider>();
            var cut = RenderComponent<SimConnectDebugPage>();
            await cut.InvokeAsync(() => Refresh(cut));

            Assert.DoesNotContain("Unable to connect", cut.Markup);
            Assert.DoesNotContain("Unexpected HRESULT", cut.Markup);
            Assert.DoesNotContain("COM component", cut.Markup);
        }

        [Fact]
        public void NavMenu_ContainsSimConnectDebugLink()
        {
            var cut = RenderComponent<NavMenu>();

            Assert.Contains("href=\"/debug/simconnect\"", cut.Markup);
            Assert.Contains("SimConnect debug", cut.Markup);
        }

        private static Task Refresh(IRenderedComponent<SimConnectDebugPage> cut)
        {
            var method = typeof(SimConnectDebugPage).GetMethod(
                "RefreshAsync",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
            return (Task)method.Invoke(cut.Instance, new object[] { CancellationToken.None })!;
        }
    }
}
