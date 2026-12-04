using FluentValidation;
using RoyalStore.Application.Common.Pagination;

namespace RoyalStore.Application.Notifications.Queries.GetMyNotifications;

public sealed class GetMyNotificationsQueryValidator : AbstractValidator<GetMyNotificationsQuery>
{
    public GetMyNotificationsQueryValidator()
    {
        RuleFor(x => x.Page!)
            .SetValidator(new PageRequestValidator())
            .When(x => x.Page is not null);
    }
}
