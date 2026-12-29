namespace SilverbridgeWeb.Modules.Coaching.Domain.Drills;

/// <summary>What a drill works on. A drill can have several.</summary>
[Flags]
public enum DrillFocus
{
    None = 0,
    Speed = 1,
    Agility = 1 << 1,
    Strength = 1 << 2,
    Stamina = 1 << 3,
    Passing = 1 << 4,
    Catching = 1 << 5,
    Carrying = 1 << 6,
    Tackling = 1 << 7,
    Shooting = 1 << 8,
    Attacking = 1 << 9,
    Defending = 1 << 10,
    Restarts = 1 << 11,
    DecisionMaking = 1 << 12,
    All = (1 << 13) - 1
}
