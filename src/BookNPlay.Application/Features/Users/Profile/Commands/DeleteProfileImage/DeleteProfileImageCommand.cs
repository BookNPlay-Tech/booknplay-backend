using BookNPlay.Application.Common.Models;
using MediatR;

namespace BookNPlay.Application.Features.Users.Profile.Commands.DeleteProfileImage;

public sealed record DeleteProfileImageCommand: IRequest<ApiResponse<object>>;