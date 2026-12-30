namespace Billiards.Domain;

public enum AdmissionKind
{
    Pending,
    Waitlisted
}

public static class TournamentStatusPolicy
{
    public static bool CanTransition(TournamentStatus from, TournamentStatus to) => (from, to) switch
    {
        (TournamentStatus.Draft, TournamentStatus.RegistrationOpen) => true,
        (TournamentStatus.Draft, TournamentStatus.Cancelled) => true,
        (TournamentStatus.RegistrationOpen, TournamentStatus.RegistrationClosed) => true,
        (TournamentStatus.RegistrationOpen, TournamentStatus.Draft) => true,
        (TournamentStatus.RegistrationOpen, TournamentStatus.Cancelled) => true,
        (TournamentStatus.RegistrationClosed, TournamentStatus.RegistrationOpen) => true,
        (TournamentStatus.RegistrationClosed, TournamentStatus.InProgress) => true,
        (TournamentStatus.RegistrationClosed, TournamentStatus.Cancelled) => true,
        (TournamentStatus.InProgress, TournamentStatus.Completed) => true,
        (TournamentStatus.InProgress, TournamentStatus.RegistrationClosed) => true,
        (TournamentStatus.Completed, TournamentStatus.InProgress) => true,
        _ => false
    };

    public static bool CanEditDescription(TournamentStatus status) =>
        status is not TournamentStatus.Cancelled;

    public static bool CanEditStructure(TournamentStatus status) =>
        status is TournamentStatus.Draft or TournamentStatus.RegistrationOpen;
}

public static class RegistrationPolicy
{
    public static bool OccupiesSlot(RegistrationStatus status) =>
        status is RegistrationStatus.Confirmed or RegistrationStatus.Paid;

    public static bool IsActive(RegistrationStatus status) =>
        status is RegistrationStatus.Pending
            or RegistrationStatus.Confirmed
            or RegistrationStatus.Paid
            or RegistrationStatus.Waitlisted;

    public static bool CanManageRoster(TournamentStatus status) =>
        status is TournamentStatus.RegistrationOpen or TournamentStatus.RegistrationClosed;

    public static AdmissionKind Admit(int occupiedSlots, int maxPlayers)
    {
        if (maxPlayers < 1)
            throw new ArgumentOutOfRangeException(nameof(maxPlayers));
        return occupiedSlots >= maxPlayers ? AdmissionKind.Waitlisted : AdmissionKind.Pending;
    }

    public static bool CanConfirm(RegistrationStatus current, int occupiedSlots, int maxPlayers) =>
        current is RegistrationStatus.Pending or RegistrationStatus.Waitlisted
        && occupiedSlots < maxPlayers;

    public static bool CanReject(RegistrationStatus current) =>
        current is RegistrationStatus.Pending or RegistrationStatus.Waitlisted;

    public static bool CanCancel(RegistrationStatus current) =>
        current is RegistrationStatus.Pending
            or RegistrationStatus.Waitlisted
            or RegistrationStatus.Confirmed
            or RegistrationStatus.Paid;

    public static bool CanMarkPaid(RegistrationStatus current, bool requirePayment) =>
        requirePayment && current is RegistrationStatus.Confirmed or RegistrationStatus.Paid;
}
