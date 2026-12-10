using Termorai.Enums;

namespace Termorai.Dtos.Collections;

/// <param name="Kind">Used when the collection is created; an update keeps the kind it was created with.</param>
/// <param name="Visibility">Restricted unless set: a collection never opens to every member by omission.</param>
public record CollectionSaveDto(
    string Name,
    string? Description,
    ContractCategory Category,
    bool RequiresReview,
    CollectionKind Kind = CollectionKind.Contracts,
    CollectionVisibility Visibility = CollectionVisibility.Restricted
);
