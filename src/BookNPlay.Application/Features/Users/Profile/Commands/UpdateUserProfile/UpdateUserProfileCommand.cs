using BookNPlay.Application.Features.Users.Profile.DTOs;
using BookNPlay.Application.Common.Models;
using MediatR;

namespace BookNPlay.Application.Features.Users.Profile.Commands.UpdateUserProfile;

public sealed record UpdateUserProfileCommand(
    string FullName,
    string? UserName,
    string? City,
    DateOnly? DateOfBirth,
    string? Bio,
    string? PreferredLanguage,
    string? PreferredCity
) : IRequest<ApiResponse<UserProfileDto>>;