using FluentValidation;
using SilverbridgeWeb.Modules.Coaching.Application.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Drills.GetDrills;

internal sealed class GetDrillsQueryValidator : AbstractValidator<GetDrillsQuery>
{
    public GetDrillsQueryValidator()
    {
        RuleFor(q => q.Filter).SetValidator(new LibraryFilterValidator());
        RuleFor(q => q.Section).IsInEnum();
        RuleFor(q => q.Setting).IsInEnum();
    }
}
