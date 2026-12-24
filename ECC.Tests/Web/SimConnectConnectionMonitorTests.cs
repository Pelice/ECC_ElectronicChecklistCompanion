using Bunit;
using ECC.Core;
using ECC.Web.Components.Layout;
using ECC.Web.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MudBlazor;
using MudBlazor.Services;
using Moq;

namespace ECC.Tests.Web.Admin
{
    public class SimConnectConnectionMonitorTests
    {
        [Fact]
        public void Status_NotifiesOnlyOnTransitions()
        {
            var status = new SimConnectConnectionStatus();
            var notifications = 0;
            status.Changed += () => notifications++;

            status.SetConnected(false);
            Assert.Equal(0, notifications);
            status.SetConnected(true);
            Assert.True(status.IsConnected);
            Assert.Equal(1, notifications);
            status.SetConnected(true);
            Assert.Equal(1, notifications);
            status.SetConnected(false);
            Assert.False(status.IsConnected);
            Assert.Equal(2, notifications);
        }

        [Fact]
        public async Task Monitor_UpdatesStatusAndStopsWithHost()
        {
            var reader = new Mock<ISimConnectReader>();
            reader.Setup(r => r.CheckConnectionAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
            var status = new SimConnectConnectionStatus();
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["SimConnect:PollingIntervalSeconds"] = "1"
                })
                .Build();
            var monitor = new SimConnectConnectionMonitor(
                reader.Object,
                status,
                configuration,
                NullLogger<SimConnectConnectionMonitor>.Instance);

            await monitor.StartAsync(CancellationToken.None);
            await Task.Delay(100);
            Assert.True(status.IsConnected);

            await monitor.StopAsync(CancellationToken.None);
            Assert.False(status.IsConnected);
            reader.Verify(r => r.CheckConnectionAsync(It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        }
    }

    public class SimConnectStatusButtonTests : TestContext
    {
        public SimConnectStatusButtonTests()
        {
            Services.AddMudServices();
            JSInterop.Mode = JSRuntimeMode.Loose;
        }

        [Fact]
        public void Button_ShowsRedOfflineAndGreenOnline()
        {
            var status = new SimConnectConnectionStatus();
            Services.AddSingleton(status);
            var cut = RenderComponent<SimConnectStatusButton>();

            Assert.Contains("SimConnect: Offline", cut.Markup);
            Assert.True(cut.FindComponent<MudButton>().Instance.Color == Color.Error);

            status.SetConnected(true);
            cut.WaitForAssertion(() =>
            {
                Assert.Contains("SimConnect: Online", cut.Markup);
                Assert.True(cut.FindComponent<MudButton>().Instance.Color == Color.Success);
            });

            status.SetConnected(false);
            cut.WaitForAssertion(() =>
            {
                Assert.Contains("SimConnect: Offline", cut.Markup);
                Assert.True(cut.FindComponent<MudButton>().Instance.Color == Color.Error);
            });
        }
    }
}
