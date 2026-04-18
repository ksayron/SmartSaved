namespace PKB.Domain.Entities;

public class UserSettings
{
    public Guid UserId { get; private set; }
    public int DefaultTtlDays { get; private set; } = 90;
    public bool DigestEnabled { get; private set; } = true;
    public short DigestDay { get; private set; } = 1;
    public short DigestHour { get; private set; } = 10;
    public string Timezone { get; private set; } = "Europe/Kiev";

    public User User { get; private set; } = null!;

    private UserSettings() { }

    public UserSettings(Guid userId)
    {
        UserId = userId;
    }
}
