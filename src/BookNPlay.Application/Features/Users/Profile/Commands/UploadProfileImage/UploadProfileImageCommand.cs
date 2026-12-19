using BookNPlay.Application.Features.Users.Profile.DTOs;
using MediatR;
using BookNPlay.Application.Common.Models;

namespace BookNPlay.Application.Features.Users.Profile.Commands.UploadProfileImage;

public sealed record UploadProfileImageCommand(
    Stream FileStream,
    string FileName,
    string ContentType,
    long FileSize
) : IRequest<ApiResponse<ProfileImageUploadResultDto>>;