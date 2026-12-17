# Ziyad — Week 1 Plan (BookNPlay Backend)

**Name:** Ziyad  
**Week:** Week 1 (Foundation)  
**Assigned task:** Exceptions / Handler setup  
**Branch:** `feature/ziyad-week1-exceptions-handler-setup`

## Goal
Deliver a small, safe backend foundation slice:
1. Global exception handling (consistent API errors + correlation/trace ID)
2. Handler setup foundation (basic structure on top of existing handler tables/entities)

## Already exists in repo (do not recreate)
- Handler migration: `database/migrations/002_create_owner_handler_management.sql`
- Handler entities: `src/BookNPlay.Domain/Entities/Handlers/*`
- FluentValidation filter exists: `src/BookNPlay.API/Filters/FluentValidationFilter.cs`

## Day-by-day
- **Day 1:** Setup branch, understand code, confirm scope with team.
- **Day 2:** Add global exception handling middleware + custom exceptions + Program.cs wiring.
- **Day 3:** Add handler DTOs/validators/interfaces/service skeleton.
- **Day 4:** Add handler repository + controller minimal endpoints.
- **Day 5:** Test (`dotnet build`, `dotnet test`), clean up, open PR.

## Exception handling scope (Day 2)
- `NotFoundException` -> 404
- `ForbiddenException` -> 403
- `ConflictException` -> 409
- `ValidationException` / FluentValidation errors -> 400
- Unexpected error -> 500 (safe message, no stack trace)
- Include `traceId` / `X-Correlation-ID` in response.

## Safety rules
- Do not commit to `main`/`develop` directly.
- Do not edit old migrations (`001-011`).
- Do not change other members' features.
- Keep shared-file edits minimal (`Program.cs`, DI files).
- No secrets in git.
