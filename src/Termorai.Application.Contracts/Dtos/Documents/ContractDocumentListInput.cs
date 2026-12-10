using System;
using Termorai.Dtos.Common;
using Termorai.Enums;

namespace Termorai.Dtos.Documents;

public class ContractDocumentListInput : PagedListInput
{
    public Guid? CollectionId { get; set; }
    public DocumentStatus? Status { get; set; }
    /// <summary>Text searched in the document title.</summary>
    public string? Filter { get; set; }
    public bool IncludeArchived { get; set; }
}
