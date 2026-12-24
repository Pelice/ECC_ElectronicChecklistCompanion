using System.Globalization;
using System.Runtime.InteropServices;
using CTrue.FsConnect;
using ECC.Core;
using ECC.Data.Models;
using Microsoft.FlightSimulator.SimConnect;

namespace ECC.Web.Services
{
    public sealed class SimConnectReader : ISimConnectReader, IDisposable
    {
        private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(5);

        private readonly IFsConnect _fsConnect;
        private readonly SemaphoreSlim _sync = new(1, 1);
        private readonly Dictionary<string, int> _definitionIds = new();
        private readonly string _hostName;
        private readonly uint _port;
        private int _nextRequestId = 1;
        private bool _disposed;

        public SimConnectReader(IConfiguration configuration, IFsConnect fsConnect)
        {
            _fsConnect = fsConnect;
            _hostName = configuration["SimConnect:HostName"] ?? "localhost";
            _port = uint.TryParse(configuration["SimConnect:Port"], out var port) ? port : 500;
        }

        public async Task<bool> CheckConnectionAsync(CancellationToken cancellationToken = default)
        {
            await _sync.WaitAsync(cancellationToken);
            try
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                await EnsureConnectedAsync(cancellationToken);
                return _fsConnect.Connected;
            }
            finally
            {
                _sync.Release();
            }
        }

        public async Task<IReadOnlyList<SimConnectReading>> ReadAsync(
            IEnumerable<ChecklistItem> items,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(items);
            var itemList = items.ToList();
            var readings = itemList.Select(CreateReading).ToList();
            if (itemList.Count == 0)
                return readings;

            await _sync.WaitAsync(cancellationToken);
            try
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                await EnsureConnectedAsync(cancellationToken);

                for (var i = 0; i < itemList.Count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    try
                    {
                        readings[i].Value = await ReadValueAsync(itemList[i], cancellationToken);
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        readings[i].Error = ex.Message;
                    }
                }

                return readings;
            }
            finally
            {
                _sync.Release();
            }
        }

        private static SimConnectReading CreateReading(ChecklistItem item)
        {
            return new SimConnectReading
            {
                ChecklistItemId = item.ChecklistItemId,
                Description = item.Description ?? string.Empty,
                VariableName = item.SimConnect_VarID ?? string.Empty,
                DataType = item.SimConnect_DataType ?? "FLOAT64",
                ExpectedValue = item.SimConnect_ExpectedExactValue
            };
        }

        private async Task EnsureConnectedAsync(CancellationToken cancellationToken)
        {
            if (_fsConnect.Connected)
                return;

            _definitionIds.Clear();
            var connected = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            EventHandler<bool> handler = (_, isConnected) =>
            {
                if (isConnected)
                    connected.TrySetResult(true);
            };

            _fsConnect.ConnectionChanged += handler;
            try
            {
                try
                {
                    _fsConnect.SimConnectFileLocation = SimConnectFileLocation.Local;
                    _fsConnect.Connect("ECC", _hostName, _port, SimConnectProtocol.Ipv4);
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException(
                        $"Unable to connect to MSFS at {_hostName}:{_port}. Ensure MSFS is running and SimConnect is enabled. {ex.Message}",
                        ex);
                }

                if (_fsConnect.Connected)
                    connected.TrySetResult(true);

                try
                {
                    await connected.Task.WaitAsync(ReadTimeout, cancellationToken);
                }
                catch (TimeoutException)
                {
                    throw new TimeoutException(
                        $"Timed out connecting to MSFS at {_hostName}:{_port}. Check the SimConnect.xml configuration and that the simulator is running.");
                }
            }
            finally
            {
                _fsConnect.ConnectionChanged -= handler;
            }
        }

        private Task<string> ReadValueAsync(ChecklistItem item, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(item.SimConnect_VarID))
                throw new InvalidDataException("SimConnect variable is not configured.");

            var dataType = ParseDataType(item.SimConnect_DataType);
            var unit = string.IsNullOrWhiteSpace(item.SimConnect_Unit) ? null : item.SimConnect_Unit;

            return dataType switch
            {
                SIMCONNECT_DATATYPE.INT32 => ReadValueCoreAsync<Int32Value>(item, dataType, unit,
                    value => value.Value.ToString(CultureInfo.InvariantCulture), cancellationToken),
                SIMCONNECT_DATATYPE.INT64 => ReadValueCoreAsync<Int64Value>(item, dataType, unit,
                    value => value.Value.ToString(CultureInfo.InvariantCulture), cancellationToken),
                SIMCONNECT_DATATYPE.FLOAT32 => ReadValueCoreAsync<Float32Value>(item, dataType, unit,
                    value => value.Value.ToString(CultureInfo.InvariantCulture), cancellationToken),
                SIMCONNECT_DATATYPE.FLOAT64 => ReadValueCoreAsync<Float64Value>(item, dataType, unit,
                    value => value.Value.ToString(CultureInfo.InvariantCulture), cancellationToken),
                SIMCONNECT_DATATYPE.STRING8 => ReadValueCoreAsync<String8Value>(item, dataType, unit,
                    value => value.Value ?? string.Empty, cancellationToken),
                SIMCONNECT_DATATYPE.STRING32 => ReadValueCoreAsync<String32Value>(item, dataType, unit,
                    value => value.Value ?? string.Empty, cancellationToken),
                SIMCONNECT_DATATYPE.STRING64 => ReadValueCoreAsync<String64Value>(item, dataType, unit,
                    value => value.Value ?? string.Empty, cancellationToken),
                SIMCONNECT_DATATYPE.STRING128 => ReadValueCoreAsync<String128Value>(item, dataType, unit,
                    value => value.Value ?? string.Empty, cancellationToken),
                SIMCONNECT_DATATYPE.STRING256 => ReadValueCoreAsync<String256Value>(item, dataType, unit,
                    value => value.Value ?? string.Empty, cancellationToken),
                SIMCONNECT_DATATYPE.STRING260 => ReadValueCoreAsync<String260Value>(item, dataType, unit,
                    value => value.Value ?? string.Empty, cancellationToken),
                _ => throw new InvalidDataException($"SimConnect data type '{dataType}' is not supported.")
            };
        }

        private async Task<string> ReadValueCoreAsync<T>(
            ChecklistItem item,
            SIMCONNECT_DATATYPE dataType,
            string? unit,
            Func<T, string> formatter,
            CancellationToken cancellationToken) where T : struct
        {
            var defineId = GetDefinitionId<T>(item, dataType, unit);
            var requestId = _nextRequestId++;
            var received = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

            EventHandler<FsDataReceivedEventArgs> handler = (_, args) =>
            {
                if (args.RequestId != (uint)requestId)
                    return;

                if (args.Data?.FirstOrDefault() is T value)
                    received.TrySetResult(formatter(value));
                else
                    received.TrySetException(new InvalidOperationException(
                        $"SimConnect returned no readable data for '{item.SimConnect_VarID}'."));
            };

            _fsConnect.FsDataReceived += handler;
            try
            {
                _fsConnect.RequestData(requestId, defineId);
                return await received.Task.WaitAsync(ReadTimeout, cancellationToken);
            }
            catch (TimeoutException)
            {
                throw new TimeoutException($"Timed out reading SimConnect variable '{item.SimConnect_VarID}'.");
            }
            finally
            {
                _fsConnect.FsDataReceived -= handler;
            }
        }

        private int GetDefinitionId<T>(ChecklistItem item, SIMCONNECT_DATATYPE dataType, string? unit) where T : struct
        {
            var key = $"{item.SimConnect_VarID}|{unit}|{dataType}";
            if (_definitionIds.TryGetValue(key, out var existingId))
                return existingId;

            var definition = new List<SimVar>
            {
                new SimVar(item.SimConnect_VarID, unit, dataType)
            };
            var defineId = _fsConnect.RegisterDataDefinition<T>(definition);
            _definitionIds.Add(key, defineId);
            return defineId;
        }

        private static SIMCONNECT_DATATYPE ParseDataType(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return SIMCONNECT_DATATYPE.FLOAT64;

            if (Enum.TryParse(value.Trim(), true, out SIMCONNECT_DATATYPE dataType) &&
                Enum.IsDefined(typeof(SIMCONNECT_DATATYPE), dataType) &&
                dataType != SIMCONNECT_DATATYPE.INVALID &&
                dataType != SIMCONNECT_DATATYPE.MAX)
            {
                return dataType;
            }

            throw new InvalidDataException($"Unsupported SimConnect data type '{value}'.");
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _sync.Dispose();
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi, Pack = 1)]
        private struct Int32Value { public int Value; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi, Pack = 1)]
        private struct Int64Value { public long Value; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi, Pack = 1)]
        private struct Float32Value { public float Value; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi, Pack = 1)]
        private struct Float64Value { public double Value; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi, Pack = 1)]
        private struct String8Value { [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 8)] public string? Value; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi, Pack = 1)]
        private struct String32Value { [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string? Value; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi, Pack = 1)]
        private struct String64Value { [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string? Value; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi, Pack = 1)]
        private struct String128Value { [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string? Value; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi, Pack = 1)]
        private struct String256Value { [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string? Value; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi, Pack = 1)]
        private struct String260Value { [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string? Value; }
    }
}
