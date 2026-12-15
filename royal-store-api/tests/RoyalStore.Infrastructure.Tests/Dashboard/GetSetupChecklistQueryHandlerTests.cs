using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Dashboard.DTOs;
using RoyalStore.Application.Dashboard.Queries.GetSetupChecklist;

namespace RoyalStore.Infrastructure.Tests.Dashboard;

public sealed class GetSetupChecklistQueryHandlerTests
{
    [Fact]
    public async Task Reads_the_checklist_for_the_signed_in_user()
    {
        var expected = new SetupChecklistResponse(true, false, true, false, true, false);
        var reader = new FakeReader(expected);

        var result = await new GetSetupChecklistQueryHandler(new FakeUser("user-1"), reader)
            .Handle(new GetSetupChecklistQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(expected, result.Value);
        Assert.Equal("user-1", reader.UserId);
    }

    [Fact]
    public async Task Fails_without_a_signed_in_user()
    {
        var reader = new FakeReader(new SetupChecklistResponse(false, false, false, false, false, false));

        var result = await new GetSetupChecklistQueryHandler(new FakeUser(null), reader)
            .Handle(new GetSetupChecklistQuery(), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Null(reader.UserId);
    }

    private sealed class FakeUser(string? userId) : ICurrentUserService
    {
        public string? CurrentUserId => userId;
    }

    private sealed class FakeReader(SetupChecklistResponse response) : ISetupChecklistReader
    {
        public string? UserId { get; private set; }

        public Task<SetupChecklistResponse> GetAsync(string userId, CancellationToken ct = default)
        {
            UserId = userId;
            return Task.FromResult(response);
        }
    }
}
