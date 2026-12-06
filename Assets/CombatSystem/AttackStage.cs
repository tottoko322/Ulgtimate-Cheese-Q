public enum AttackStage
{
    Normal = 0,
    First = 1,
    Second = 2,
    Third = 3
}

[System.Flags]
public enum AttackStageMask
{
    None = 0,
    Normal = 1 << 0,
    First = 1 << 1,
    Second = 1 << 2,
    Third = 1 << 3,
    All = Normal | First | Second | Third
}

public static class AttackStageMaskExtensions
{
    public static bool Allows(this AttackStageMask acceptedStages, AttackStage stage)
    {
        AttackStageMask flag;
        switch (stage)
        {
            case AttackStage.Normal: flag = AttackStageMask.Normal; break;
            case AttackStage.First: flag = AttackStageMask.First; break;
            case AttackStage.Second: flag = AttackStageMask.Second; break;
            case AttackStage.Third: flag = AttackStageMask.Third; break;
            default: return false;
        }

        return (acceptedStages & flag) != 0;
    }
}
