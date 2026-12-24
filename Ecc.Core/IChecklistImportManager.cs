using ECC.Data.Models;

namespace ECC.Core
{
    public interface IChecklistImportManager
    {
        Task<Checklist> ImportChecklistAsync(Stream content, string fileName, int airplaneId);
        byte[] CreateTemplate(string format);
    }
}
