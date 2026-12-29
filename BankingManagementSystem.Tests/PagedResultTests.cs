using BankingManagementSystem.Infrastructure;
using Xunit;

namespace BankingManagementSystem.Tests;

public class PagedResultTests
{
    [Fact]
    public void Create_ComputesTotalPagesAndNavigationFlags()
    {
        var result = PagedResult<string>.Create(["a", "b"], page: 2, pageSize: 2, totalCount: 5);

        Assert.Equal(2, result.Page);
        Assert.Equal(2, result.PageSize);
        Assert.Equal(3, result.TotalPages);
        Assert.True(result.HasPrevious);
        Assert.True(result.HasNext);
    }

    [Fact]
    public void Create_ClampsPageAndPageSize()
    {
        var result = PagedResult<int>.Create([1], page: -5, pageSize: 999, totalCount: 1);

        Assert.Equal(1, result.Page);
        Assert.Equal(200, result.PageSize);
        Assert.False(result.HasPrevious);
        Assert.False(result.HasNext);
    }
}
