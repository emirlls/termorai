namespace Termorai.Enums;

/// <summary>What an obligation is about; drives the default priority of an AI suggestion and the reports.</summary>
public enum ObligationCategory
{
    Other = 0,
    Renewal = 1,

    /// <summary>A notice to end the contract or not to renew it.</summary>
    Termination = 2,

    /// <summary>A price update.</summary>
    Pricing = 3,
    Payment = 4,
    Delivery = 5,

    /// <summary>Service levels and incident notices.</summary>
    Sla = 6,
    Reporting = 7,
    Maintenance = 8,

    /// <summary>Certificates, permits and licences to keep valid.</summary>
    Compliance = 9,
    Penalties = 10,

    /// <summary>An action a confidentiality clause requires, such as returning or destroying information.</summary>
    Confidentiality = 11,
    Insurance = 12,
    Audit = 13
}
