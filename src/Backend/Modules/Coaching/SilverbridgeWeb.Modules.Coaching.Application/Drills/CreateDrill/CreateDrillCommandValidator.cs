using FluentValidation;

namespace SilverbridgeWeb.Modules.Coaching.Application.Drills.CreateDrill;

internal sealed class CreateDrillCommandValidator : AbstractValidator<CreateDrillCommand>
{
    public CreateDrillCommandValidator()
    {
        RuleFor(c => c.Content).NotNull().SetValidator(new DrillContentValidator());
    }
}
