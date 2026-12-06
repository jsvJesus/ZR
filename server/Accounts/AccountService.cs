using System.Security.Cryptography;
using Server.Persistence.Repositories;

namespace Server.Accounts;

internal enum RegistrationResult
{
    Created,
    InvalidLogin,
    InvalidEmail,
    InvalidPassword,
    Unavailable
}

internal sealed class AccountService
{
    private readonly AccountRepository _repository;

    private readonly string _dummyPasswordHash;

    public AccountService(AccountRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);

        _repository = repository;

        _dummyPasswordHash = PasswordHasher.HashPassword(
            Convert.ToHexString(
                RandomNumberGenerator.GetBytes(32)));
    }

    public async Task<RegistrationResult> RegisterAsync(
        string? login,
        string? email,
        string? password,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!AccountValidation.TryNormalizeLogin(
                login,
                out string normalizedLogin,
                out byte[] loginKey))
        {
            return RegistrationResult.InvalidLogin;
        }

        if (!AccountValidation.TryNormalizeEmail(
                email,
                out string normalizedEmail,
                out byte[] emailKey))
        {
            return RegistrationResult.InvalidEmail;
        }

        if (!AccountValidation.IsValidRegistrationPassword(
                password))
        {
            return RegistrationResult.InvalidPassword;
        }

        string passwordHash =
            PasswordHasher.HashPassword(password!);

        cancellationToken.ThrowIfCancellationRequested();

        bool created = await _repository.CreateAsync(
            normalizedLogin,
            loginKey,
            normalizedEmail,
            emailKey,
            passwordHash,
            AccountStatus.Active,
            cancellationToken);

        return created
            ? RegistrationResult.Created
            : RegistrationResult.Unavailable;
    }

    public async Task<long?> VerifyCredentialsAsync(
        string? login,
        string? password,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!AccountValidation.TryNormalizeLogin(
                login,
                out _,
                out byte[] loginKey) ||
            !AccountValidation.IsValidLoginPassword(
                password))
        {
            return null;
        }

        AccountCredentials? credentials =
            await _repository.FindByLoginAsync(
                loginKey,
                cancellationToken);

        string storedHash = credentials?.PasswordHash
            ?? _dummyPasswordHash;

        bool passwordValid =
            PasswordHasher.VerifyPassword(
                password!,
                storedHash);

        cancellationToken.ThrowIfCancellationRequested();

        if (credentials is null ||
            !passwordValid ||
            credentials.Status != AccountStatus.Active)
        {
            return null;
        }

        bool updated =
            await _repository.UpdateLastLoginAsync(
                credentials.Id,
                credentials.PasswordHash,
                cancellationToken);

        return updated
            ? credentials.Id
            : null;
    }
}
