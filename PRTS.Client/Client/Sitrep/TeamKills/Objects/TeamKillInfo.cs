using NiveraAPI.IO.Serialization;

namespace PRTS.Client.Sitrep.TeamKills.Objects;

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
    public volatile List<TeamKillRoom> NearbyRooms = new();

    /// <summary>
    /// Represents a collection of players in proximity to the team-killing incident,
    /// including details about their position, identifier, role, and profile information.
    /// </summary>
    public volatile List<TeamKillPlayer> NearbyPlayers = new();

    /// <summary>
    /// Serializes a TeamKillInfo instance into the provided ByteWriter.
    /// </summary>
    /// <param name="writer">The ByteWriter instance used to write the serialized data of the TeamKillInfo object.</param>
    /// <param name="info">The TeamKillInfo instance containing the data to be serialized.</param>
    public static void WriteTeamKillInfo(ByteWriter writer, TeamKillInfo info)
    {
        writer.WriteString(info.ChannelAlias);
        writer.WriteString(info.DamageName);
        
        writer.WriteFloat(info.DamageAmount);
        
        TeamKillPlayer.WriteTeamKillPlayer(writer, info.Attacker);
        TeamKillPlayer.WriteTeamKillPlayer(writer, info.Target);
        
        writer.WriteInt32(info.NearbyRooms.Count);
        writer.WriteInt32(info.NearbyPlayers.Count);
        
        foreach (var room in info.NearbyRooms)
            TeamKillRoom.WriteTeamKillRoom(writer, room);
        
        foreach (var player in info.NearbyPlayers)
            TeamKillPlayer.WriteTeamKillPlayer(writer, player);

    }
}