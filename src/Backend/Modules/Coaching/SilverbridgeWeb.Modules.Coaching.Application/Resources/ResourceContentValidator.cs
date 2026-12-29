using FluentValidation;
using SilverbridgeWeb.Modules.Coaching.Application.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Resources;

namespace SilverbridgeWeb.Modules.Coaching.Application.Resources;

internal sealed class ResourceContentValidator : AbstractValidator<ResourceContent>
{
    public ResourceContentValidator()
    {
        RuleFor(c => c.Title).NotEmpty().MaximumLength(120);
        RuleFor(c => c.Summary).NotEmpty().MaximumLength(300);
        RuleFor(c => c.Category).IsInEnum();
        RuleFor(c => c.Audience).NotNull().SetValidator(new AudienceValidator());
        RuleFor(c => c.Link).MaximumLength(1000);
        RuleFor(c => c.Body).MaximumLength(20_000);
    }
}
