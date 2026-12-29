using FluentValidation;

namespace SilverbridgeWeb.Modules.Coaching.Application.Resources.ChangeResourceStatus;

internal sealed class ChangeResourceStatusCommandValidator : AbstractValidator<ChangeResourceStatusCommand>
{
    public ChangeResourceStatusCommandValidator()
    {
        RuleFor(c => c.Action).IsInEnum();
        RuleFor(c => c.Note).MaximumLength(1000);
    }
}
