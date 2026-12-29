using FluentValidation;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Library;

internal sealed class LibraryFilterValidator : AbstractValidator<LibraryFilter>
{
    public LibraryFilterValidator()
    {
        RuleFor(f => f.View).IsInEnum();
        RuleFor(f => f.Search).MaximumLength(200);
        RuleFor(f => f.Age).InclusiveBetween(Audience.YoungestAge, Audience.AdultAge);
        RuleFor(f => f.Group).IsInEnum();
        RuleFor(f => f.Code).IsInEnum();
        RuleFor(f => f.Page).InclusiveBetween(1, 100_000);
        RuleFor(f => f.PageSize).InclusiveBetween(1, 100);
    }
}
