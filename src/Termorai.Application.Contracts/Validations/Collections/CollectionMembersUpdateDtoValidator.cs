using System;
using FluentValidation;
using Termorai.Constants;
using Termorai.Dtos.Collections;

namespace Termorai.Validations.Collections;

public class CollectionMembersUpdateDtoValidator : AbstractValidator<CollectionMembersUpdateDto>
{
    public CollectionMembersUpdateDtoValidator()
    {
        RuleFor(x => x.UserIds).NotNull();
        RuleFor(x => x.UserIds.Count).LessThanOrEqualTo(CollectionConstants.MaxMembers).When(x => x.UserIds is not null);
        RuleForEach(x => x.UserIds).NotEqual(Guid.Empty);
    }
}
