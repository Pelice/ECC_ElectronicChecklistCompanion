using ECC.Data.Models;

namespace ECC.Core
{
    public interface ISimConnectAutoMatcher
    {
        void ApplyAutomaticMatches(Checklist checklist);
    }
}
