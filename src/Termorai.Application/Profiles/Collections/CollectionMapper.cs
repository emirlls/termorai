using Termorai.Dtos.Collections;
using Termorai.Entities.Collections;
using Termorai.Identity;
using Volo.Abp.DependencyInjection;

namespace Termorai.Profiles.Collections;

public class CollectionMapper : ITransientDependency
{
    /// <param name="memberCount">Passed in because the list does not load the members.</param>
    public CollectionDto ToDto(Collection collection, int memberCount)
    {
        return new CollectionDto(
            collection.Id,
            collection.Name,
            collection.Description,
            collection.Category,
            collection.Kind,
            collection.Visibility,
            collection.RequiresReview,
            collection.IsArchived,
            collection.CreationTime,
            memberCount
        );
    }

    public CollectionMemberDto ToMemberDto(CollectionMember member, UserSummary? user)
    {
        return new CollectionMemberDto(member.UserId, user?.UserName, user?.Email, user?.FullName, member.AddedAt);
    }
}
