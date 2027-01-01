using FluentValidation;

namespace SilverbridgeWeb.Modules.Coaching.Application.Sessions.ChangeSessionStatus;

internal sealed class ChangeSessionStatusCommandValidator : AbstractValidator<ChangeSessionStatusCommand>
{
    public ChangeSessionStatusCommandValidator()
    {
        RuleFor(c => c.Action).IsInEnum();
        RuleFor(c => c.Note).MaximumLength(1000);
    }
}
