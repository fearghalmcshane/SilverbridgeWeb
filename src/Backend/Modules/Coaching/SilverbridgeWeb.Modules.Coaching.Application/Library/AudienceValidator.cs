using FluentValidation;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Library;

internal sealed class AudienceValidator : AbstractValidator<Audience>
{
    public AudienceValidator()
    {
        RuleFor(a => a.Code).IsInEnum();
        RuleFor(a => a.Group).IsInEnum();
        RuleFor(a => a.MinAge).InclusiveBetween(Audience.YoungestAge, Audience.AdultAge);
        RuleFor(a => a.MaxAge).InclusiveBetween(Audience.YoungestAge, Audience.AdultAge);
        RuleFor(a => a.MaxAge).GreaterThanOrEqualTo(a => a.MinAge)
            .WithMessage("The oldest age can't be below the youngest.");
    }
}
