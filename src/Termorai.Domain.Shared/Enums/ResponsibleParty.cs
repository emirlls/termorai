namespace Termorai.Enums;

/// <summary>Which side of the contract must act: the workspace's company, the other party, or both.</summary>
public enum ResponsibleParty
{
    Unknown = 0,
    Us = 1,
    Counterparty = 2,
    Both = 3
}
