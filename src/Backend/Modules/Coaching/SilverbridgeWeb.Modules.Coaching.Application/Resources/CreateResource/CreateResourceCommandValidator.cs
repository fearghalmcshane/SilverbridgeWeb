using FluentValidation;

namespace SilverbridgeWeb.Modules.Coaching.Application.Resources.CreateResource;

internal sealed class CreateResourceCommandValidator : AbstractValidator<CreateResourceCommand>
{
    public CreateResourceCommandValidator()
    {
        RuleFor(c => c.Kind).IsInEnum();
        RuleFor(c => c.Content).NotNull().SetValidator(new ResourceContentValidator());
        RuleFor(c => c.File!.FileName).MaximumLength(200).When(c => c.File is not null)
            .WithMessage("The file name is too long. Rename the file and try again.");
    }
}
