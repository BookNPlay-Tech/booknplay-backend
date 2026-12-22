using BookNPlay.Application.Common.Results;
using Microsoft.AspNetCore.Mvc;

namespace BookNPlay.API.Common;

public static class ServiceResultExtensions
{
    /// <summary>Success returns 200 (or whatever onSuccess builds). Failures become ProblemDetails.</summary>
    public static IActionResult ToActionResult<T>(
        this ServiceResult<T> result,
        ControllerBase controller,
        Func<T, IActionResult>? onSuccess = null)
    {
        if (result.IsSuccess)
        {
            return onSuccess is null ? controller.Ok(result.Value) : onSuccess(result.Value!);
        }

        return result.ErrorType switch
        {
            ServiceErrorType.NotFound => controller.Problem(
                title: "Not found", detail: result.Error, statusCode: StatusCodes.Status404NotFound),
            ServiceErrorType.Conflict => controller.Problem(
                title: "Conflict", detail: result.Error, statusCode: StatusCodes.Status409Conflict),
            ServiceErrorType.BusinessRule => controller.Problem(
                title: "Business rule violated", detail: result.Error, statusCode: StatusCodes.Status422UnprocessableEntity),
            _ => controller.Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
    }
}