using System.Reflection;
using CTrue.FsConnect;
using ECC.Data.Models;
using ECC.Web.Services;
using Microsoft.Extensions.Configuration;
using Moq;

namespace ECC.Tests.Web.Admin
{
    public class SimConnectReaderTests
    {
        [Fact]
        public async Task ReadAsync_EmptyItems_ReturnsEmptyWithoutConnecting()
        {
            var fsConnect = new Mock<IFsConnect>();
            using var reader = new SimConnectReader(new ConfigurationBuilder().Build(), fsConnect.Object);

            var result = await reader.ReadAsync(Array.Empty<ChecklistItem>());

            Assert.Empty(result);
            fsConnect.VerifyGet(f => f.Connected, Times.Never);
        }

        [Fact]
        public async Task ConnectionComError_IsIgnoredAndReadsAreSkipped()
        {
            var fsConnect = new Mock<IFsConnect>();
            fsConnect.Setup(f => f.Connect("ECC", "localhost", 500, SimConnectProtocol.Ipv4))
                .Throws(new Exception("Could not connect to Flight Simulator: Unexpected HRESULT has been returned from a call to a COM component."));
            using var reader = new SimConnectReader(new ConfigurationBuilder().Build(), fsConnect.Object);
            var item = new ChecklistItem
            {
                ChecklistItemId = 1,
                Description = "Airspeed",
                SimConnect_VarID = "AIRSPEED TRUE",
                SimConnect_DataType = "FLOAT64"
            };

            var connected = await reader.CheckConnectionAsync();
            var readings = await reader.ReadAsync(new[] { item });

            Assert.False(connected);
            var reading = Assert.Single(readings);
            Assert.Null(reading.Value);
            Assert.Null(reading.Error);
            fsConnect.Verify(f => f.RequestData(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<uint>(),
                It.IsAny<FsConnectSimobjectType>()), Times.Never);
        }

        [Fact]
        public async Task ReadAsync_InvalidDataType_ReturnsItemError()
        {
            var fsConnect = new Mock<IFsConnect>();
            fsConnect.SetupGet(f => f.Connected).Returns(true);
            using var reader = new SimConnectReader(new ConfigurationBuilder().Build(), fsConnect.Object);
            var item = new ChecklistItem
            {
                ChecklistItemId = 1,
                Description = "Gear",
                SimConnect_VarID = "GEAR HANDLE POSITION",
                SimConnect_DataType = "NOT_A_TYPE"
            };

            var result = await reader.ReadAsync(new[] { item });

            var reading = Assert.Single(result);
            Assert.Contains("Unsupported SimConnect data type", reading.Error);
        }

        [Fact]
        public async Task ReadAsync_Float64Value_ReturnsInvariantValue()
        {
            var fsConnect = new Mock<IFsConnect>();
            fsConnect.SetupGet(f => f.Connected).Returns(true);
            fsConnect.Setup(f => f.RequestData(
                    It.IsAny<int>(),
                    It.IsAny<int>(),
                    It.IsAny<uint>(),
                    It.IsAny<FsConnectSimobjectType>()))
                .Callback<int, int, uint, FsConnectSimobjectType>((requestId, _, _, _) =>
                {
                    var valueType = typeof(SimConnectReader).GetNestedType("Float64Value", BindingFlags.NonPublic)!;
                    var value = Activator.CreateInstance(valueType)!;
                    valueType.GetField("Value")!.SetValue(value, 123.45);
                    fsConnect.Raise(f => f.FsDataReceived += null, new FsDataReceivedEventArgs
                    {
                        RequestId = (uint)requestId,
                        Data = new List<object> { value }
                    });
                });

            using var reader = new SimConnectReader(new ConfigurationBuilder().Build(), fsConnect.Object);
            var item = new ChecklistItem
            {
                ChecklistItemId = 1,
                Description = "Airspeed",
                SimConnect_VarID = "AIRSPEED TRUE",
                SimConnect_Unit = "knots",
                SimConnect_DataType = "FLOAT64"
            };

            var result = await reader.ReadAsync(new[] { item });

            var reading = Assert.Single(result);
            Assert.Null(reading.Error);
            Assert.Equal("123.45", reading.Value);
        }
    }
}
