using FluentValidation;

namespace SilverbridgeWeb.Modules.Coaching.Application.Sessions.EditSession;

internal sealed class EditSessionCommandValidator : AbstractValidator<EditSessionCommand>
{
    public EditSessionCommandValidator()
    {
        RuleFor(c => c.Content).NotNull().SetValidator(new SessionContentValidator());
    }
}
