using System.Collections.Concurrent;

namespace PRTS.Client.Profiles.Sessions;

/// <summary>
/// Represents a session for a user's profile.
/// </summary>
public class ProfileSession
{
    private volatile string id = string.Empty;
    private volatile string server = string.Empty;

    /// <summary>
    /// The ID of the session.
    /// </summary>
    public string Id
    {
        get => id;
        set => id = value;
    }

    /// <summary>
    /// The server associated with the session.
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

    /// <summary>
    /// A collection of rewards associated with a user's profile session.
    /// </summary>
    public ConcurrentBag<string> Rewards { get; set; } = new();
}