using ECC.Data.Models;

namespace ECC.Core
{
    public interface ISimConnectReader
    {
        Task<bool> CheckConnectionAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<SimConnectReading>> ReadAsync(
            IEnumerable<ChecklistItem> items,
            CancellationToken cancellationToken = default);
    }
}
