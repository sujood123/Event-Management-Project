namespace EventManagement.Domain.Constants;

public static class Roles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string EventOrganiser = "EventOrganiser";
    public const string Participant = "Participant";

    public static readonly string[] All = [SuperAdmin, EventOrganiser, Participant];
}
