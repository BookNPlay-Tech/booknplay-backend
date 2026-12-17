# Ziyad — Week 1 Plan (BookNPlay Backend)

**Name:** Ziyad  
**Week:** Week 1 (Foundation)  
**Assigned task:** Exceptions / Handler setup  
**Branch:** `feature/ziyad-week1-exceptions-handler-setup`

## Goal
Deliver a small, safe backend foundation slice:
1. Global exception handling (consistent API errors + correlation/trace ID) ✅
2. Handler setup foundation (basic structure on top of existing handler tables/entities) ⏳ (next, after team confirms endpoint/DTO contract)

## Already exists in repo (do not recreate)
- Handler migration: `database/migrations/002_create_owner_handler_management.sql`
- Handler entities: `src/BookNPlay.Domain/Entities/Handlers/*`
- FluentValidation filter exists: `src/BookNPlay.API/Filters/FluentValidationFilter.cs`

## Week 1 progress (completed / remaining)
- **Day 1:** Setup branch, understood code, confirmed scope. ✅
- **Day 2:** Added global exception handling middleware + custom exceptions + minimal `Program.cs` wiring. ✅
- **Day 3:** Handler DTOs/validators/interfaces/service skeleton. ⏳ Pending team API/DTO contract.
- **Day 4:** Handler repository + controller minimal endpoints. ⏳ Pending team API/DTO contract.
- **Day 5:** Build/test/cleanup/PR. ✅ (exception-handling slice built and unit-tested)

## Exception handling scope (completed)
- `NotFoundException` -> 404
- `ForbiddenException` -> 403
- `ConflictException` -> 409
- `ValidationException` / FluentValidation errors -> 400 (includes validation `errors`)
- `BadHttpRequestException` -> 400
- `UnauthorizedAccessException` -> 401
- Unexpected error -> 500 (safe message, no stack trace/internal leak)
- Includes `traceId` and `X-Correlation-ID` in response.

## Verification completed
- `dotnet build` (API) ✅ passed
- Unit tests (xUnit, `GlobalExceptionMiddlewareTests`) ✅ **6 passed, 0 failed**
- Bug fixed: validation error details serialization corrected (`ValidationProblemDetails` serialized by runtime type)

## Safety rules
- Do not commit to `main`/`develop` directly.
- Do not edit old migrations (`001-011`).
- Do not change other members' features.
- Keep shared-file edits minimal (`Program.cs`, DI files).
- No secrets in git.
