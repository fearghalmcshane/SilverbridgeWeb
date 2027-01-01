using FluentValidation;

namespace SilverbridgeWeb.Modules.Coaching.Application.Sessions.CreateSession;

internal sealed class CreateSessionCommandValidator : AbstractValidator<CreateSessionCommand>
{
    public CreateSessionCommandValidator()
    {
        RuleFor(c => c.Content).NotNull().SetValidator(new SessionContentValidator());
    }
}
