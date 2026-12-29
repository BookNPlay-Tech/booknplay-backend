using BookNPlay.Application.Features.Users.Profile.DTOs;
using MediatR;

namespace BookNPlay.Application.Features.Users.Profile.Queries.GetMyProfile;

public sealed record GetMyProfileQuery : IRequest<UserProfileDto>;
