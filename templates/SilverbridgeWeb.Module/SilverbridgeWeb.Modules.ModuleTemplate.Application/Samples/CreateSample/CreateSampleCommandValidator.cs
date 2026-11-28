using FluentValidation;

namespace SilverbridgeWeb.Modules.ModuleTemplate.Application.Samples.CreateSample;

internal sealed class CreateSampleCommandValidator : AbstractValidator<CreateSampleCommand>
{
    public CreateSampleCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(200);
    }
}
