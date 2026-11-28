namespace Digisign.Server.Features.Auth.DeviceToken;

public sealed record DeviceTokenResult(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt
);
