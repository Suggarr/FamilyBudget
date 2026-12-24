namespace FamilyBudget.Core.Enums;

public enum JoinByInviteError
{
    UserNotFound,
    UserInFamily,
    InviteDoesNotExist,
    InviteExpired,
    InviteUnavailable,
    MembershipConflict,
    JoinFailed
}