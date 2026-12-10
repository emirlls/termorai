namespace Termorai.Enums;

/// <summary>Business area of a collection (supplier, employment, sales ...); free classification, not a schema.</summary>
public enum ContractCategory
{
    Supplier = 1,
    Employment = 2,
    Sales = 3,
    NonDisclosure = 4,
    Service = 5,
    Lease = 6,
    Other = 99
}
