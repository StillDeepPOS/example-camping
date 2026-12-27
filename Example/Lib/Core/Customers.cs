using StillDeep.Intelligence.Contracts.V1;

namespace SimpleCamping.Core;

/// <summary>The campground's customers (members): search by name, phone or email.</summary>
public sealed class Customers(StillDeepPost post)
{
    /// <summary>Customers matching <paramref name="text"/> (<c>MemberService.SearchMembers</c>), at most 50.</summary>
    public async Task<IReadOnlyList<Member>> SearchAsync(string text)
        => (await post.Client.Member.SearchMembersAsync(new SearchMembersRequest
        {
            FreeText = text,
            Pagination = new Pagination { Page = 1, PageSize = 50 },
        })).Items;
}
