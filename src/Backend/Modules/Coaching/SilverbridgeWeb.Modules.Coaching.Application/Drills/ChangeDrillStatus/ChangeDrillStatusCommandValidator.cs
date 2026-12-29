using FluentValidation;

namespace SilverbridgeWeb.Modules.Coaching.Application.Drills.ChangeDrillStatus;

internal sealed class ChangeDrillStatusCommandValidator : AbstractValidator<ChangeDrillStatusCommand>
{
    public ChangeDrillStatusCommandValidator()
    {
        RuleFor(c => c.Action).IsInEnum();
        RuleFor(c => c.Note).MaximumLength(1000);
    }
}
