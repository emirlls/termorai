using System;
using System.Collections.Generic;

namespace Termorai.Dtos.Collections;

/// <summary>The complete member list; users not listed lose access to the collection.</summary>
public record CollectionMembersUpdateDto(
    IReadOnlyList<Guid> UserIds
);
