using FluentValidation;

namespace SilverbridgeWeb.Modules.Coaching.Application.Drills.EditDrill;

internal sealed class EditDrillCommandValidator : AbstractValidator<EditDrillCommand>
{
    public EditDrillCommandValidator()
    {
        RuleFor(c => c.Content).NotNull().SetValidator(new DrillContentValidator());
    }
}
