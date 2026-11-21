using System.Collections.Concurrent;

using NiveraAPI.IO.Serialization;

namespace PRTS.ScpSl.Modules.Sitrep.Objects;

/// <summary>
/// Stores detailed information about a team-killing incident in the game,
/// including the attacker, target, damage details, and surrounding context.
/// </summary>
public class TeamKillInfo
{
    /// <summary>
    /// Represents the unique identifier of the communication channel associated with a team-killing incident.
    /// This may be used to track or reference the context or medium in which information regarding the incident
    /// is communicated or logged.
    /// </summary>
    public volatile string ChannelAlias = string.Empty;

    /// <summary>
    /// Represents the name or identifier of the type of damage associated with a team-killing incident.
    /// </summary>
    public volatile string DamageName = string.Empty;

    /// <summary>
    /// Represents the amount of damage dealt during a team-killing incident.
    /// </summary>
    public volatile float DamageAmount = 0f;

    /// <summary>
    /// Represents the player who was the target of a team-killing incident, including details
    /// such as their position, unique identifier, role, and associated profile information.
    /// </summary>
    public volatile TeamKillPlayer Target = new();

    /// <summary>
    /// Represents the player responsible for initiating a team-killing incident, including details
    /// such as their position, unique identifier, role, and associated profile information.
    /// </summary>
    public volatile TeamKillPlayer Attacker = new();

    /// <summary>
    /// Represents a collection of nearby rooms associated with a team-killing incident.
    /// Each room provides spatial and contextual information relevant to the event,
    /// such as its dimensions and location.
    /// </summary>
    public volatile ConcurrentBag<TeamKillRoom> NearbyRooms = new();

    /// <summary>
    /// Represents a collection of players in proximity to the team-killing incident,
    /// including details about their position, identifier, role, and profile information.
    /// </summary>
    public volatile ConcurrentBag<TeamKillPlayer> NearbyPlayers = new();

    /// <summary>
    /// Reads and initializes a TeamKillInfo instance from serialized data using the provided ByteReader.
    /// </summary>
    /// <param name="reader">The ByteReader instance used to read serialized data for initializing a TeamKillInfo object.</param>
    /// <returns>A fully initialized TeamKillInfo object based on the serialized data read from the ByteReader.</returns>
    public static TeamKillInfo ReadTeamKillInfo(ByteReader reader)
    {
        var info = new TeamKillInfo();

        info.ChannelAlias = reader.ReadString();
        
        info.DamageName = reader.ReadString();
        info.DamageAmount = reader.ReadFloat();

        info.Target = TeamKillPlayer.ReadTeamKillPlayer(reader);
        info.Attacker = TeamKillPlayer.ReadTeamKillPlayer(reader);

        var roomCount = reader.ReadInt32();
        var playerCount = reader.ReadInt32();
        
        for (var x = 0; x < roomCount; x++)
            info.NearbyRooms.Add(TeamKillRoom.ReadTeamKillRoom(reader));

        for (var x = 0; x < playerCount; x++)
            info.NearbyPlayers.Add(TeamKillPlayer.ReadTeamKillPlayer(reader));

        return info;
    }
}