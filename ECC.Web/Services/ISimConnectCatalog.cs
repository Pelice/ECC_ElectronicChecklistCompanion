namespace ECC.Web.Services
{
    public interface ISimConnectCatalog
    {
        IReadOnlyList<string> Variables { get; }
        IReadOnlyList<string> DataTypes { get; }
        string? GetDataType(string? variableName);
    }
}
