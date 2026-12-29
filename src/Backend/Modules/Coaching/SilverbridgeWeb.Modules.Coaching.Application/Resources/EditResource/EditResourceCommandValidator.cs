using FluentValidation;

namespace SilverbridgeWeb.Modules.Coaching.Application.Resources.EditResource;

internal sealed class EditResourceCommandValidator : AbstractValidator<EditResourceCommand>
{
    public EditResourceCommandValidator()
    {
        RuleFor(c => c.Content).NotNull().SetValidator(new ResourceContentValidator());
    }
}
