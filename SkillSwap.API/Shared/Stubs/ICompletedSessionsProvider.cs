namespace SkillSwap.Shared.Stubs;

// STUB: owned by Member 3 (Sessions). Replace this interface + implementation when merging.
// MatchService depends on this for TrustFactor calculation.
public interface ICompletedSessionsProvider
{
    /// <summary>Returns the number of completed sessions the user has as a mentor.</summary>
    int GetCompletedCount(int userId);
}

/// <summary>
/// STUB implementation — always returns 0 (treats every user as "New").
/// Member 3: replace with real query against the Sessions table.
/// </summary>
public class StubCompletedSessionsProvider : ICompletedSessionsProvider
{
    public int GetCompletedCount(int userId) => 0;
}
