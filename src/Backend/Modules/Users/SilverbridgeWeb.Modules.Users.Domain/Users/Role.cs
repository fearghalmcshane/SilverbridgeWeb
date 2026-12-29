namespace SilverbridgeWeb.Modules.Users.Domain.Users;

public sealed class Role
{
    public static readonly Role Administrator = new("Administrator");
    public static readonly Role BookingAdministrator = new("Booking Administrator");
    public static readonly Role CommunicationsOfficer = new("Communications Officer");
    public static readonly Role Coach = new("Coach");
    public static readonly Role CoachingOfficer = new("Coaching Officer");
    public static readonly Role Treasurer = new("Treasurer");
    public static readonly Role Member = new("Member");

    private Role(string name)
    {
        Name = name;
    }

    private Role()
    {
    }

    public string Name { get; private set; }
}
