using FluentValidation;
using SilverbridgeWeb.Modules.Coaching.Application.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Sessions.GetSessions;

internal sealed class GetSessionsQueryValidator : AbstractValidator<GetSessionsQuery>
{
    public GetSessionsQueryValidator()
    {
        RuleFor(q => q.Filter).SetValidator(new LibraryFilterValidator());
    }
}
