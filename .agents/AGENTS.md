# Workora Backend Coding Standards

Any agent writing or changing backend code in `backend/src` MUST follow **§40 of `backend/docs/CodeStructure.md`** (the authoritative module code standard). Tenancy rules come from `backend/docs/MultiTenancy_Architecture.md`. In Claude Code, the `backend-standards` agent (`.claude/agents/backend-standards.md`) applies these rules for reviews and fixes.

Reference modules to copy: Onboarding and Recruitment (controller, `Features/<Module>`, entities, repository, messages, migration).

## 1. Layers and CQRS
- `API → Application → Domain`; `Infrastructure`/`Persistence` implement Application/Domain interfaces. Domain has no external dependencies.
- MediatR separates Commands (writes) from Queries (reads). Commands and queries are records returning `ApiResponse<T>`.
- Module layout: `Features/<Module>/Commands`, `Queries`, `Validators`, `DTOs`, `Handlers`, `Common` — one public type per file. Handlers are grouped per module (`<Module>CommandHandlers`, `<Module>QueryHandlers`).

## 2. Controllers (AuthController style)
- Inject only `IMediator`; block-bodied constructor with `<param name="mediator">The mediator instance.</param>`.
- `[Route("api/v1/<resource>")]`, `[RequiresModule(ModuleCodes.X)]` on the class; `[Authorize(Policy = PolicyNames.X.Y)]` on each action (plain `[Authorize]` only when the handler's actor decides). Never raw roles.
- Multi-line `/// <summary>`, a `<param>` for every parameter (`cancellationToken` = "Cancels the request."), `<returns>` on every action.
- Signature on one line, `=> await _mediator.Send(..., cancellationToken);` on the next; actions grouped in `#region <Resource>` blocks.
- No logic in actions, file actions included: an upload passes `form.File.ToUploadedFile()` (or `ToOptionalUploadedFile()` when the file may be left out) from `Workora.API.Extensions`; a download is `=> this.ToFileResult(await _mediator.Send(..., cancellationToken));` (file on success, the `ApiResponse` on failure; the result DTO implements `IFileContent`). No `try`/`finally`, `if` or stream handling in a controller.
- Return the handler's `ApiResponse<T>` as is. Ids in routes are `{id:int}`; state changes are `POST <resource>/{id}/<verb>`.

## 3. Application layer
- A FluentValidation validator for every command with input; messages from `Workora.Shared/Constants/Messages/<Module>Messages.cs`.
- Per-record permissions live in one `<Module>Actor` record built by `I<Module>ActorResolver`; it produces the `...ActionsDto` sent to the client and guards the handler.
- Handler flow: resolve actor → load via repository → check the allowed action → call the entity method → save once → reload and return the DTO. Not found and not allowed-to-see return the same `...NotFound` message.
- DTOs map with static `From(...)` methods (older modules keep their AutoMapper `Mappings/` profile). Lists return a page DTO `(Items, TotalCount, PageNumber, PageSize)`; list queries inherit `PagedQueryBase`.

## 4. Domain layer
- Rich entities: private setters, private EF constructor, `static Create(...)`, behaviour methods that throw `DomainException` with a messages-class text.
- Tenant-owned entities inherit `TenantAuditableEntity`; company-owned ones also implement `ICompanyScoped`.
- Repository interfaces live in `Workora.Domain/Interfaces`.

## 5. Enums
- Only in `Workora.Domain/Enums`, one per file, explicit values starting at 1. Use enums for every status, type and move instead of strings or ints.

## 6. Persistence
- `IEntityTypeConfiguration<T>` per entity in `Persistence/Configurations`; tables in `snake_case`.
- Repositories: `...Async` methods, `CancellationToken cancellationToken = default` last, `AsNoTracking()` for reads, no `tenantId` parameters (named query filters scope every query).
- Never edit an existing migration. New migrations are generated and then hand-edited (data conversions, same-tenant composite FKs, row-level security on new tables, a working `Down`).

## 7. Text, constants, comments
- No user-facing literals in code: `<Module>Messages` (use `...Format` + `string.Format` for values), limits in `Constants/Domain/<Module>Limits.cs`, policies in `PolicyNames`, module codes in `ModuleCodes`.
- XML comments on every public class, method and property. File-scoped namespaces matching the folder; usings sorted System, Microsoft, third-party, Workora.
- Use the `Workora.*` naming; never "HRMS".

## 8. Before declaring work done
- `dotnet build Workora.slnx --no-incremental` with no new warnings.
- `dotnet test` for `tests/Workora.Application.UnitTests` and `tests/Workora.ArchitectureTests`; add unit tests for new domain rules and actor permissions.
- `dotnet ef migrations has-pending-model-changes` reports no changes.
- Update `TechnicalDocument.md` / `Workora_FRD.md` when tables, endpoints or behaviour change.
