using System.Collections.Concurrent;

using Discord;

using NiveraAPI.IO.Configs;
using NiveraAPI.IO.Serialization;

using PRTS.Core.Attributes;

using PRTS.Database;

using PRTS.Profiles;
using PRTS.Profiles.Objects;

namespace PRTS.CommandLog;

/// <summary>
/// Represents a property that manages and tracks command log entries within the system.
/// This property is responsible for storing, searching, and maintaining a collection of command logs.
/// </summary>
public class CommandLogProperty : ProfileProperty
{
    /// <summary>
    /// An event triggered when a new command log entry is added to the system.
    /// Subscribing to this event allows listening to the addition of log entries,
    /// enabling actions like monitoring, auditing, or real-time processing of new logs.
    /// The event provides context about the profile and the specific command log instance
    /// that was added.
    /// </summary>
    public static event Action<ProfileInfo, CommandLogInstance>? LogAdded;

    /// <summary>
    /// Represents the unique identifier for the command log property in the system.
    /// This property name is used as a key to register, retrieve, and manage the
    /// command log property within the profile management system.
    /// It enables consistent access and integration of command log functionality
    /// across various components.
    /// </summary>
    public const string PropertyName = "CommandLog";
    
    /// <summary>
    /// Defines the maximum number of command log entries to retain in the system.
    /// This value determines the upper limit of stored command logs,
    /// assisting in resource management and preventing excessive memory usage.
    /// </summary>
    [Config("command-log", "max-count", "Maximum amount of command logs to keep.")]
    public static volatile int MaxLogCount = 100;
    
    /// <summary>
    /// Represents a thread-safe collection of command log instances. Each entry in the collection
    /// corresponds to a logged command execution with details like source, timestamp, and response data.
    /// </summary>
    public volatile ConcurrentBag<CommandLogInstance> Logs = new();

    /// <summary>
    /// Searches the command logs based on the provided filters and returns a list of matching logs.
    /// Allows filtering by source, date range, and server alias.
    /// </summary>
    /// <param name="source">
    /// The source of the command log, such as Discord or Server.
    /// If null, logs from all sources are included in the results.
    /// </param>
    /// <param name="fromDate">
    /// The start of the date range for the search.
    /// If null, no lower limit is applied to the log search.
    /// </param>
    /// <param name="toDate">
    /// The end of the date range for the search.
    /// If null, no upper limit is applied to the log search.
    /// </param>
    /// <param name="serverAlias">
    /// The alias of the server to filter by.
    /// If null or empty, logs for all server aliases are included in the results.
    /// </param>
    /// <returns>
    /// A list of <see cref="CommandLogInstance"/> objects that match the specified search criteria.
    /// </returns>
    public List<CommandLogInstance> SearchLogs(CommandLogSource? source, DateTime? fromDate, DateTime? toDate, string? serverAlias)
    {
        var hasAlias = !string.IsNullOrWhiteSpace(serverAlias);

        return Logs
            .Where(l => (!source.HasValue || source.Value == l.Source)
                || (!hasAlias || (l.ServerAlias != null && l.ServerAlias == serverAlias))
                || (fromDate.HasValue && l.UtcTime >= fromDate.Value)
                || (toDate.HasValue && l.UtcTime <= toDate.Value))
            .ToList();
    }

    /// <summary>
    /// Adds a new command log entry to the collection.
    /// If the number of stored log entries exceeds the defined maximum count,
    /// the collection is cleared before adding the new entry. Marks the property
    /// as dirty to indicate that a modification has occurred.
    /// </summary>
    /// <param name="commandLogInstance">
    /// The command log instance to be added to the collection.
    /// This instance represents a logged command with its associated metadata.
    /// </param>
    public void AddLog(CommandLogInstance commandLogInstance)
    {
        if (MaxLogCount > 0 && Logs.Count >= MaxLogCount)
            Logs.Clear();
        
        IsDirty = true;
        
        Logs.Add(commandLogInstance);
        LogAdded?.Invoke(Profile.Value, commandLogInstance);
    }

    /// <summary>
    /// Clears all entries from the command log collection.
    /// This method ensures that all logged command instances are removed, and marks
    /// the property as dirty to indicate that changes have occurred.
    /// </summary>
    public void ClearLogs()
    {
        if (Logs.Count > 0)
        {
            Logs.Clear();

            IsDirty = true;
        }
    }
    
    /// <summary>
    /// Reads the data for the profile property from the specified byte reader.
    /// </summary>
    /// <param name="reader">The byte reader from which the property data will be read.</param>
    public override void Read(ByteReader reader)
    {
        Logs.Clear();

        var count = reader.ReadInt32();

        for (var x = 0; x < count; x++)
        {
            var discordGuildId = reader.ReadUInt64();
            var discordChannelId = reader.ReadUInt64();

            var logId = reader.ReadString();
            var serverAlias = reader.ReadString();
            
            var command = reader.ReadString();
            var response = reader.ReadString();

            var time = reader.ReadDate();
            var source = (CommandLogSource)reader.ReadByte();
            
            Logs.Add(new(source, logId, serverAlias, command, response, time, discordGuildId, discordChannelId));
        }
    }

    /// <summary>
    /// Writes the data for the profile property to the specified byte writer.
    /// </summary>
    /// <param name="writer">The byte writer to which the property data will be written.</param>
    public override void Write(ByteWriter writer)
    {
        writer.WriteInt32(Logs.Count);

        foreach (var log in Logs)
        {
            writer.WriteUInt64(log.DiscordGuildId);
            writer.WriteUInt64(log.DiscordChannelId);
            
            writer.WriteString(log.Id);
            writer.WriteString(log.ServerAlias);
            writer.WriteString(log.Command);
            writer.WriteString(log.Response);
            
            writer.WriteDate(log.UtcTime);
            writer.WriteByte((byte)log.Source);
        }
    }

    /// <summary>
    /// Logs a command executed on a server along with its response and metadata.
    /// The log entry is added to the corresponding user's profile property if available.
    /// </summary>
    /// <param name="userId">
    /// The unique identifier of the user who executed the command.
    /// </param>
    /// <param name="server">
    /// The alias of the server where the command was executed.
    /// </param>
    /// <param name="command">
    /// The command that was executed on the server.
    /// </param>
    /// <param name="response">
    /// The response returned by the server after executing the command.
    /// </param>
    public static void LogServerCommand(string userId, string server, string command, string response)
    {
        if (!ProfileManager.TryGetProfileByUserId(userId, out var profile))
            return;
        
        if (!profile.Value.TryGetProperty<CommandLogProperty>(PropertyName, out var commandLogProperty))
            return;

        if (commandLogProperty.Profile == null)
            commandLogProperty.Profile = profile;
        
        commandLogProperty.AddLog(new(CommandLogSource.Server, DbManager.NewId, server, command, response,  DateTime.UtcNow, 0, 0));
    }

    /// <summary>
    /// Logs a command issued by a Discord user into the command log system.
    /// This method records the command along with associated metadata such as the user's profile and the channel where the command was executed.
    /// </summary>
    /// <param name="userId">
    /// The unique identifier of the Discord user who issued the command.
    /// </param>
    /// <param name="channel">
    /// The Discord channel where the command was executed.
    /// Includes information about the guild and channel identifiers.
    /// </param>
    /// <param name="command">
    /// The string representation of the command issued by the user.
    /// </param>
    public static void LogDiscordCommand(ulong userId, IGuildChannel channel, string command)
    {
        if (!ProfileManager.TryGetProfileByDiscordId(userId, out var profile))
            return;

        if (!profile.Value.TryGetProperty<CommandLogProperty>(PropertyName, out var commandLogProperty))
            return;
        
        if (commandLogProperty.Profile == null)
            commandLogProperty.Profile = profile;
        
        commandLogProperty.AddLog(new(CommandLogSource.Discord, DbManager.NewId, string.Empty, command, string.Empty, DateTime.UtcNow, channel.GuildId, channel.Id));
    }

    [Init]
    private static void Init()
    {
        ProfileManager.Properties.Add(PropertyName, typeof(CommandLogProperty));
        ProfileManager.EnsureProperty(PropertyName, () => new CommandLogProperty());
    }
}