namespace Termorai.Enums;

/// <summary>
/// Who may read a collection besides the roles that see every collection. Restricted is the default, so a new
/// collection never opens up by accident.
/// </summary>
public enum CollectionVisibility
{
    /// <summary>Only the members added to the collection.</summary>
    Restricted = 1,

    /// <summary>Every active member of the workspace, including those who join later (policies, procedures).</summary>
    AllMembers = 2
}
