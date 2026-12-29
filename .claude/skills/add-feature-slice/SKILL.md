---
name: add-feature-slice
description: Adds a vertical feature slice to a backend module — a CQRS command or query, its handler, a FluentValidation validator, a Minimal API IEndpoint (route, tags, permissions) and a unit test — following this repo's Result/ISender conventions. Use when asked to "add an endpoint", "add a command", "add a query", "new use case", "expose X over the API", "add a handler/validator", or to add a permission-protected API operation to an existing module (Events, News, Payments, Bookings, Users, Matches, ...). Not for creating a whole new module (use add-module) or cross-module messaging (use add-integration-event).
---

# Add a feature slice (command/query + handler + validator + endpoint)

A slice spans three projects of one module. Copy the closest existing slice and rename it. Reference files:

| File | Example |
|---|---|
| Command | `src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Application/Categories/CreateCategory/CreateCategoryCommand.cs` |
| Handler | `.../News.Application/Categories/CreateCategory/CreateCategoryCommandHandler.cs` |
| Validator | `.../News.Application/Categories/CreateCategory/CreateCategoryCommandValidator.cs` |
| Endpoint | `src/Backend/Modules/News/SilverbridgeWeb.Modules.News.Presentation/Categories/CreateCategory.cs` |
| Dapper query | `src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.Application/Categories/GetCategory/GetCategoryQueryHandler.cs` |
| Errors | `src/Backend/Modules/Events/SilverbridgeWeb.Modules.Events.Domain/Categories/CategoryErrors.cs` |
| Permissions / tags | `<Module>.Presentation/Permissions.cs`, `<Module>.Presentation/Tags.cs` |
| Handler unit test | `src/Backend/Modules/News/test/SilverbridgeWeb.Modules.News.UnitTests/CreateMatchReportFromCompletionCommandHandlerTests.cs` |
| Validator unit test | `src/Backend/Modules/Matches/test/SilverbridgeWeb.Modules.Matches.UnitTests/CaptureMatchCompletionCommandValidatorTests.cs` |

Abstractions live in `src/Backend/Common`: `ICommand`, `ICommand<T>`, `IQuery<T>`, `ICommandHandler<,>`,
`IQueryHandler<,>`, `ISender` (`SilverbridgeWeb.Common.Application.Messaging`); `Result`, `Result<T>`, `Error`,
`ErrorType` (`SilverbridgeWeb.Common.Domain`); `IEndpoint`, `ApiResults`, `Match` (`SilverbridgeWeb.Common.Presentation`).
This is a custom dispatcher — **not MediatR**.

## Steps

1. **Pick names.** `{Verb}{Noun}Command` / `{Verb}{Noun}Query`, `...CommandHandler` / `...QueryHandler`,
   `...CommandValidator`. Folder: `<Module>.Application/<Aggregate>/<Verb><Noun>/`; namespace mirrors the folder.
   The module's ArchitectureTests enforce: commands/queries `sealed` with those suffixes; handlers and validators
   `sealed` and not `public`.

2. **Domain errors** (if the slice can fail for a business reason): add to `<Module>.Domain/<Aggregate>/<Aggregate>Errors.cs`
   with `Error.NotFound` (→404), `Error.Problem` (→400), `Error.Conflict` (→409) or `Error.Failure` (→500).
   Codes look like `"Categories.NotFound"`. Validation errors (400) come from the validator automatically.

3. **Command or query** — `public sealed record` in the Application project:

   ```csharp
   using SilverbridgeWeb.Common.Application.Messaging;

   namespace SilverbridgeWeb.Modules.News.Application.Categories.RenameCategory;

   public sealed record RenameCategoryCommand(Guid CategoryId, string Name) : ICommand;   // handler returns Result
   // public sealed record CreateCategoryCommand(string Name) : ICommand<Guid>;         // returns Result<Guid>
   // public sealed record GetCategoryQuery(Guid CategoryId) : IQuery<CategoryResponse>; // returns Result<CategoryResponse>
   ```

   Query response DTOs are `public sealed record`s in the same folder (e.g. `GetCategory/CategoryResponse.cs`).

4. **Handler** — `internal sealed`, primary constructor. Handlers are registered by assembly scan in `AddApplication`
   (`Common.Application/ApplicationConfiguration.cs`); nothing to register. Commands use the module repository and
   `IUnitOfWork` (`<Module>.Application/Abstractions/Data/IUnitOfWork.cs`); `SaveChangesAsync` also writes raised
   domain events to the outbox.

   ```csharp
   using SilverbridgeWeb.Common.Application.Messaging;
   using SilverbridgeWeb.Common.Domain;
   using SilverbridgeWeb.Modules.News.Application.Abstractions.Data;
   using SilverbridgeWeb.Modules.News.Domain.Categories;

   namespace SilverbridgeWeb.Modules.News.Application.Categories.RenameCategory;

   internal sealed class RenameCategoryCommandHandler(ICategoryRepository categoryRepository, IUnitOfWork unitOfWork)
       : ICommandHandler<RenameCategoryCommand>
   {
       public async Task<Result> Handle(RenameCategoryCommand request, CancellationToken cancellationToken)
       {
           Category? category = await categoryRepository.GetAsync(request.CategoryId, cancellationToken);
           if (category is null)
           {
               return Result.Failure(CategoryErrors.NotFound(request.CategoryId));
           }

           category.ChangeName(request.Name);
           await unitOfWork.SaveChangesAsync(cancellationToken);

           return Result.Success();
       }
   }
   ```

   `Result<T>` converts implicitly from `T`, so `return category.Id;` is fine. Queries usually read with Dapper via
   `IDbConnectionFactory`, selecting snake_case columns from the module schema and aliasing them with `nameof`:

   ```csharp
   internal sealed class GetCategoryQueryHandler(IDbConnectionFactory dbConnectionFactory)
       : IQueryHandler<GetCategoryQuery, CategoryResponse>
   {
       public async Task<Result<CategoryResponse>> Handle(GetCategoryQuery request, CancellationToken cancellationToken)
       {
           await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();

           const string sql =
               $"""
                SELECT
                    id AS {nameof(CategoryResponse.Id)},
                    name AS {nameof(CategoryResponse.Name)}
                FROM news.categories
                WHERE id = @CategoryId
                """;

           CategoryResponse? category = await connection.QuerySingleOrDefaultAsync<CategoryResponse>(sql, request);
           if (category is null)
           {
               return Result.Failure<CategoryResponse>(CategoryErrors.NotFound(request.CategoryId));
           }

           return category;
       }
   }
   ```

   - Need "now"? Inject `IDateTimeProvider` (`Common.Application.Clock`), not `DateTime.UtcNow`, so tests can pin time.
   - New entities get IDs from `Ulid.NewUlid().ToGuid()` (see `News.Domain/Categories/Category.cs`). Some older
     Events/Ticketing/Users entities still use `Guid.NewGuid()` — don't copy them.
   - `ICacheService` (`Common.Application.Caching`) exists but is only used by Ticketing's `CartService`; there is no
     caching-query convention, so don't add caching unless asked.

5. **Validator** — `internal sealed`, same folder. Discovered by `AddValidatorsFromAssemblies(..., includeInternalTypes: true)`
   and run by `ValidationPipelineBehavior` for commands **and** queries; failures return a 400 with an `errors` list.

   ```csharp
   using FluentValidation;

   namespace SilverbridgeWeb.Modules.News.Application.Categories.RenameCategory;

   internal sealed class RenameCategoryCommandValidator : AbstractValidator<RenameCategoryCommand>
   {
       public RenameCategoryCommandValidator()
       {
           RuleFor(c => c.CategoryId).NotEmpty();
           RuleFor(c => c.Name).NotEmpty().MaximumLength(200);   // keep in sync with the EF column length
       }
   }
   ```

6. **Endpoint** — `internal sealed`, one class per endpoint in `<Module>.Presentation/<Aggregate>/<Verb><Noun>.cs`.
   It is registered by `services.AddEndpoints(Presentation.AssemblyReference.Assembly)` in `<Module>Module.cs` and
   mapped by `app.MapEndpoints()` in the API — no manual wiring.

   ```csharp
   using Microsoft.AspNetCore.Builder;
   using Microsoft.AspNetCore.Http;
   using Microsoft.AspNetCore.Routing;
   using SilverbridgeWeb.Common.Application.Messaging;
   using SilverbridgeWeb.Common.Domain;
   using SilverbridgeWeb.Common.Presentation.Endpoints;
   using SilverbridgeWeb.Common.Presentation.Results;
   using SilverbridgeWeb.Modules.News.Application.Categories.RenameCategory;

   namespace SilverbridgeWeb.Modules.News.Presentation.Categories;

   internal sealed class RenameCategory : IEndpoint
   {
       public void MapEndpoint(IEndpointRouteBuilder app)
       {
           app.MapPut("news/categories/{id}", async (Guid id, Request request, ISender sender) =>
           {
               Result result = await sender.Send(new RenameCategoryCommand(id, request.Name));

               return result.Match(Results.NoContent, ApiResults.Problem);
           })
           .RequireAuthorization(Permissions.ModifyCategories)
           .WithTags(Tags.News);
       }

       internal sealed class Request
       {
           public string Name { get; init; }
       }
   }
   ```

   - Routes are lowercase/kebab-case, plural nouns, prefixed by module: `news/articles/{id}/publish`,
     `payments/{id}/refunds`, `users/profile`. (Older Events routes such as `categories` have no prefix.)
   - Finish with `result.Match(Results.Ok, ApiResults.Problem)` for `Result<T>` or
     `result.Match(Results.NoContent, ApiResults.Problem)` for `Result`. `ApiResults.Problem` maps `ErrorType` to ProblemDetails.
   - Tag with a constant from `Tags.cs` (add a constant if the aggregate is new).
   - Current user: add a `ClaimsPrincipal claims` parameter and call `claims.GetUserId()` (`Users.Presentation/Users/GetUserProfile.cs`).
   - Public endpoints use `.AllowAnonymous()` (`News.Presentation/Articles/GetArticles.cs`).

7. **Permissions** (only when you need a new permission code). `RequireAuthorization("<code>")` accepts any string — the
   policy is created on demand and the user's permissions are loaded from the Users module. A new code must exist in:
   1. `<Module>.Presentation/Permissions.cs` — `internal const string RenameThings = "<area>:<action>";`
   2. `src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.Domain/Users/Permission.cs` — `public static readonly Permission ...`
   3. `src/Backend/Modules/Users/SilverbridgeWeb.Modules.Users.Infrastructure/Users/PermissionConfiguration.cs` — add it to
      the permissions `HasData(...)` and grant it with `CreateRolePermission(Role.<Role>, Permission.<New>)` (always for `Role.Administrator`).
   4. A Users migration — use the `add-ef-migration` skill (precedent: `20261029161621_AddPaymentsPermissions`).
   If the WebUI hides/shows UI by it, also add it to `src/Frontend/SilverbridgeWeb.WebUI/Services/Authorization/AppPermissions.cs`.

8. **Unit test.** Unit-test projects exist for Coaching, Matches, News, Payments and Social only
   (`src/Backend/Modules/<Module>/test/SilverbridgeWeb.Modules.<Module>.UnitTests`): xUnit v3 + `Assert`, no mocking
   library — write small fakes for repositories and `IUnitOfWork`. Handlers/validators are internal, so the Application
   project needs `Properties/AssemblyInfo.cs` with `[assembly: InternalsVisibleTo("SilverbridgeWeb.Modules.<Module>.UnitTests")]`.
   Coaching, Matches, News and Payments have it. Social has it only in Infrastructure, so add that file to `Social.Application` before
   writing its first handler or validator test.
   For another module: copy `News.UnitTests/SilverbridgeWeb.Modules.News.UnitTests.csproj` (no `Version=` attributes),
   add the `InternalsVisibleTo`, and add the project to `SilverbridgeWeb.slnx`.

   ```csharp
   using SilverbridgeWeb.Modules.News.Application.Categories.RenameCategory;

   namespace SilverbridgeWeb.Modules.News.UnitTests;

   public sealed class RenameCategoryCommandValidatorTests
   {
       [Fact]
       public void Validate_Fails_WhenNameIsEmpty()
       {
           var validator = new RenameCategoryCommandValidator();

           Assert.False(validator.Validate(new RenameCategoryCommand(Guid.NewGuid(), "")).IsValid);
       }
   }
   ```

9. **WebUI** (only if the UI calls it): add a method to the module's typed client in
   `src/Frontend/SilverbridgeWeb.WebUI/Services/ApiClients/` — see the `add-webui-page` skill.
10. **Docs**: add the endpoint (method, route, permission) to `docs/modules/<module>.md`.

No `.http` convention: `src/Backend/API/SilverbridgeWeb.Api/SilverbridgeWeb.Api.http` is an unused template stub.
In Development the API maps OpenAPI and Scalar (`MapScalarApiReference`) — use those (URL via `aspire describe`) for manual calls.

## Verify

```bash
dotnet build
dotnet test --project src/Backend/Modules/<Module>/test/SilverbridgeWeb.Modules.<Module>.ArchitectureTests
dotnet test --project src/Backend/Modules/<Module>/test/SilverbridgeWeb.Modules.<Module>.UnitTests --filter-class "*RenameCategory*"
dotnet test --project test/SilverbridgeWeb.ArchitectureTests
```

## Common mistakes

- Making a handler or validator `public`, or not `sealed` — module ArchitectureTests fail.
- `var` where the type isn't apparent, or `this.` — the build fails (style rules are errors).
- VSTest filters (`--filter "FullyQualifiedName~X"`) — this repo uses Microsoft Testing Platform; use `--filter-class` / `--filter-method`.
- Adding the permission only to `Permissions.cs` — without the Users seed data and migration nobody holds it, so every call is 403.
- Throwing for expected failures instead of returning `Result.Failure(...)`.
- Using another module's Application/Domain types — only `*.IntegrationEvents` may cross module boundaries.
- `Results.Ok(result)` instead of `result.Match(...)` — leaks the `Result` wrapper and loses ProblemDetails.
- Storing local times — persist UTC; convert to Europe/Dublin only in the WebUI with `ClubTime`.
