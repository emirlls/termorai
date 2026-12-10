using System;
using Termorai.Enums;

namespace Termorai.Models.Documents;

public sealed record DocumentListFilter(
    Guid? CollectionId = null,
    DocumentStatus? Status = null,
    string? Text = null,
    bool IncludeArchived = false);
