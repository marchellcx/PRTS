namespace PRTS.CommandLog;

/// <summary>
/// Represents an instance of a command log that tracks information about commands issued
/// in a Discord context or a server context, including relevant metadata such as source,
/// time of execution, and response.
/// </summary>
public struct CommandLogInstance
{
    /// <summary>
    /// Represents the unique identifier of a Discord guild (server) associated with a command log.
    /// </summary>
    public readonly ulong DiscordGuildId;

    /// <summary>
    /// Represents the unique identifier of a Discord channel associated with a command log.
    /// </summary>
    public readonly ulong DiscordChannelId;

    /// <summary>
    /// Represents the alias of a server associated with a command log.
    /// </summary>
    public readonly string ServerAlias;

    /// <summary>
    /// Represents the unique identifier of the command log instance,
    /// typically used to distinguish individual log entries.
    /// </summary>
    public readonly string Id;

    /// <summary>
    /// Represents the command issued in a command log, which can be associated with a Discord guild, channel, or server.
    /// </summary>
    public readonly string Command;

    /// <summary>
    /// Represents the response or output associated with a command log entry.
    /// </summary>
    public readonly string Response;
    
    /// <summary>
    /// Represents the timestamp of the command log in Coordinated Universal Time (UTC).
    /// </summary>
    public readonly DateTime UtcTime;

    /// <summary>
    /// Indicates the origin of a command log, specifying whether it was generated from Discord or a server.
    /// </summary>
    public readonly CommandLogSource Source;
    
    /// <summary>
    /// Creates a new instance of the CommandLogInstance class.
    /// </summary>
    /// <param name="source">The source of the command log, indicating whether it was generated from Discord or a server.</param>
    /// <param name="id">The unique identifier of the command log instance.</param>
    /// <param name="serverAlias">The alias of the server associated with the command log.</param>
    /// <param name="command">The command issued in the command log, which can be associated with a Discord guild, channel, or server.</param>
    /// <param name="response">The response or output associated with the command log entry.</param>
    /// <param name="utcTime">The timestamp of the command log in Coordinated Universal Time (UTC).</param>
    /// <param name="discordGuildId">The ID of the Discord guild associated with the command log.</param>
    /// <param name="discordChannelId">The ID of the Discord channel associated with the command log.</param>
    public CommandLogInstance(CommandLogSource source, string id, string serverAlias, string command, string response, DateTime utcTime, ulong discordGuildId, ulong discordChannelId)
    {
        Source = source;
        Id = id;
        ServerAlias = serverAlias;
        Command = command;
        Response = response;
        UtcTime = utcTime;
        DiscordGuildId = discordGuildId;
        DiscordChannelId = discordChannelId;
    }
}