namespace SkillSwap.Features.Matching.Models;

/// <summary>Stored as tinyint (byte) in the database.</summary>
public enum SkillDirection : byte
{
    Offer = 1,
    Need  = 2
}

/// <summary>Stored as tinyint (byte) in the database.</summary>
public enum SkillLevel : byte
{
    Beginner     = 1,
    Intermediate = 2,
    Advanced     = 3
}
