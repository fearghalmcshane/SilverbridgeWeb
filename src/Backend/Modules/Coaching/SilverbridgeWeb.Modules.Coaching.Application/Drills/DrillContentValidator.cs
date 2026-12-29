using FluentValidation;
using SilverbridgeWeb.Modules.Coaching.Application.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;

namespace SilverbridgeWeb.Modules.Coaching.Application.Drills;

internal sealed class DrillContentValidator : AbstractValidator<DrillContent>
{
    private const int MaxTextLength = 2000;

    public DrillContentValidator()
    {
        RuleFor(c => c.Title).NotEmpty().MaximumLength(Drill.MaxTitleLength);
        RuleFor(c => c.Summary).NotEmpty().MaximumLength(300);
        RuleFor(c => c.Section).IsInEnum();
        RuleFor(c => c.Setting).IsInEnum();
        RuleFor(c => c.Focus).Must(focus => focus != DrillFocus.None && (focus & ~DrillFocus.All) == 0)
            .WithMessage("Choose at least one thing the drill works on.");
        RuleFor(c => c.Audience).NotNull().SetValidator(new AudienceValidator());
        RuleFor(c => c.DurationMinutes).InclusiveBetween(1, 180);
        RuleFor(c => c.MinPlayers).InclusiveBetween(1, 60);
        RuleFor(c => c.MaxPlayers).InclusiveBetween(1, 60);
        RuleFor(c => c.MaxPlayers).GreaterThanOrEqualTo(c => c.MinPlayers)
            .WithMessage("The most players can't be below the fewest.");
        RuleFor(c => c.Equipment).MaximumLength(500);
        RuleFor(c => c.Setup).MaximumLength(MaxTextLength);
        RuleFor(c => c.CoachingPoints).MaximumLength(MaxTextLength);
        RuleFor(c => c.Easier).MaximumLength(MaxTextLength);
        RuleFor(c => c.Harder).MaximumLength(MaxTextLength);
        RuleFor(c => c.Diagram).Must(diagram => diagram is null || diagram.IsValid())
            .WithMessage("The drawing can't be saved. It may have too many steps, players or lines.");
    }
}
