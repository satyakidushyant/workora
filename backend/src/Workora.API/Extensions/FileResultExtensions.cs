using Microsoft.AspNetCore.Mvc;
using Workora.Application.Common.Models;
using Workora.Shared.Responses;

namespace Workora.API.Extensions;

/// <summary>
/// Turns a download handler's answer into the HTTP response.
/// </summary>
public static class FileResultExtensions
{
    /// <summary>The file when the handler found it; otherwise the failed <see cref="ApiResponse{T}"/> as JSON.</summary>
    /// <param name="controller">The controller answering the request.</param>
    /// <param name="result">The handler's answer.</param>
    public static IActionResult ToFileResult<T>(this ControllerBase controller, ApiResponse<T> result) where T : class, IFileContent =>
        result is { IsSuccess: true, Data: { } file }
            ? controller.File(file.Content, file.ContentType, file.FileName)
            : controller.Ok(result);
}
