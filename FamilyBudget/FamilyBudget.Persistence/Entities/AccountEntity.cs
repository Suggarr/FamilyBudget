namespace FamilyBudget.Persistence.Entities;

public sealed class AccountEntity
{
    public Guid Id { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? DisabledAtUtc { get; set; }

    public LocalCredentialEntity? LocalCredential { get; set; }
    public UserEntity? User { get; set; }
    public ICollection<RefreshTokenEntity> RefreshTokens { get; set; } = [];
    public ICollection<ExternalLoginEntity> ExternalLogins { get; set; } = [];
}
