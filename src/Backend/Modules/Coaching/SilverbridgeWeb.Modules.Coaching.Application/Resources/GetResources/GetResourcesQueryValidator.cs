using FluentValidation;
using SilverbridgeWeb.Modules.Coaching.Application.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Resources.GetResources;

internal sealed class GetResourcesQueryValidator : AbstractValidator<GetResourcesQuery>
{
    public GetResourcesQueryValidator()
    {
        RuleFor(q => q.Filter).SetValidator(new LibraryFilterValidator());
        RuleFor(q => q.Category).IsInEnum();
    }
}
