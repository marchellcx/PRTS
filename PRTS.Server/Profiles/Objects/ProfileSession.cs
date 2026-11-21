using System.Collections.Concurrent;

namespace PRTS.Profiles.Objects;

/// <summary>
/// Represents a session for a user's profile.
/// </summary>
public class ProfileSession
{
    private volatile string id = string.Empty;
    private volatile string server = string.Empty;

    /// <summary>
    /// The rewards associated with the session.
    /// </summary>
    public volatile ConcurrentBag<string> Rewards = new();

    /// <summary>
    /// The ID of the session.
    /// </summary>
    public string Id
    {
        get => id;
        set => id = value;
    }

    /// <summary>
    /// The server associated with the profile session.
    /// </summary>
    public string Server
    {
        get => server;
        set => server = value;
    }

    /// <summary>
    /// The date and time the session ended.
    /// </summary>
    public DateTime Ended { get; set; } = DateTime.MinValue;
    
    /// <summary>
    /// The date and time the session started.
    /// </summary>
    public DateTime Started { get; set; } = DateTime.MinValue;
}