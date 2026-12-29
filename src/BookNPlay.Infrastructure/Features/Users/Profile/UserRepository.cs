using BookNPlay.Application.Features.Users.Profile.DTOs;
using BookNPlay.Application.Features.Users.Profile.Interfaces;
using BookNPlay.Application.Features.Users.Profile.Commands.UpdateUserProfile;
using Dapper;
using Npgsql;

namespace BookNPlay.Infrastructure.Features.Users.Profile;

public sealed class UserRepository : IUserRepository
{
    private readonly NpgsqlDataSource _dataSource;
    public UserRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

//get my profile
    public async Task<UserProfileDto?> GetProfileByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
DefaultTypeMap.MatchNamesWithUnderscores = true;
        const string sql = "SELECT * FROM fn_get_user_profile_by_id(@UserId);";
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        var command = new CommandDefinition( commandText: sql,
            parameters: new { UserId = userId },
            cancellationToken: cancellationToken
        );

        return await connection.QuerySingleOrDefaultAsync<UserProfileDto>(command);
    }

//update profile
public async Task<UserProfileDto?> UpdateProfileAsync(Guid userId, UpdateUserProfileCommand command, CancellationToken cancellationToken = default)
{
    var userName = string.IsNullOrWhiteSpace(command.UserName) ? null : command.UserName.Trim();
    var normalizedUserName = userName?.ToUpperInvariant();

    const string sql = """
        SELECT *
        FROM public.fn_update_user_profile(
            @UserId,
            @FullName,
            @UserName,
            @NormalizedUserName,
            @City,
            @DateOfBirth,
            @Bio,
            @PreferredLanguage,
            @PreferredCity
        );
        """;

    await using var connection =await _dataSource.OpenConnectionAsync(cancellationToken);
    var parameters = new
    {
        UserId = userId,
        command.FullName,
        UserName = userName,
        NormalizedUserName = normalizedUserName,
        command.City,
        command.DateOfBirth,
        command.Bio,
        command.PreferredLanguage,
        command.PreferredCity
    };

    var dbCommand = new CommandDefinition(commandText: sql, parameters: parameters, cancellationToken: cancellationToken);
    return await connection.QuerySingleOrDefaultAsync<UserProfileDto>(dbCommand);
}

//UpdatePhoneNumber
public async Task<PhoneNumberUpdateResultDto> UpdatePhoneNumberAsync(
    Guid userId, string phoneNumber, CancellationToken cancellationToken = default)
{
    const string sql = "SELECT * FROM public.fn_update_user_phone_number(@UserId, @PhoneNumber);";
    await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
    return await connection.QuerySingleAsync<PhoneNumberUpdateResultDto>(
        new CommandDefinition(sql,new
            {
                UserId = userId,
                PhoneNumber = phoneNumber
            },
            cancellationToken: cancellationToken));
}

// Update profile image
public async Task<ProfileImageUpdateResultDto> UpdateProfileImageAsync(Guid userId, string imageUrl, string publicId, CancellationToken cancellationToken = default)
{
    const string sql = "SELECT * FROM public.fn_update_user_profile_image( @UserId, @ImageUrl, @PublicId);";
    await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
    var command = new CommandDefinition(commandText: sql, parameters: new
        {
            UserId = userId,
            ImageUrl = imageUrl,
            PublicId = publicId
        },
        cancellationToken: cancellationToken
    );

    return await connection.QuerySingleAsync<ProfileImageUpdateResultDto>(command);
}


// Delete profile image
public async Task<ProfileImageDeleteResultDto> DeleteProfileImageAsync(Guid userId,CancellationToken cancellationToken = default)
{
    const string sql = "SELECT * FROM public.fn_delete_user_profile_image(@UserId);";
    await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
    var command = new CommandDefinition(commandText: sql,
        parameters: new { UserId = userId },
        cancellationToken: cancellationToken
    );

    return await connection.QuerySingleAsync<ProfileImageDeleteResultDto>(command);
}

}