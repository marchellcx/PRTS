using NiveraAPI.IO.Serialization;

using UnityEngine;

namespace PRTS.Client.Sitrep.TeamKills.Objects;

/// <summary>
/// Represents a player involved in a team kill event, including position, unique identifier, and role.
/// </summary>
public class TeamKillPlayer
{
    /// <summary>
    /// Represents the position of the player in a 3D space, utilizing a vector with X, Y, and Z components.
    /// </summary>
    public Vector3 Position;

    /// <summary>
    /// Represents the unique identifier associated with the player.
    /// </summary>
    public volatile string Id = string.Empty;

    /// <summary>
    /// Represents the role associated with the player.
    /// </summary>
    public volatile string Role = string.Empty;
    
    /// <summary>
    /// Represents the color associated with the player's role.
    /// </summary>
    public volatile string RoleColor = string.Empty;

    /// <summary>
    /// Serializes the properties of a TeamKillPlayer instance into a ByteWriter object.
    /// </summary>
    /// <param name="writer">
    /// The ByteWriter instance used to write serialized data.
    /// </param>
    /// <param name="player">
    /// The TeamKillPlayer instance containing the player details to be serialized,
    /// including their identifier, role, and position.
    /// </param>
    public static void WriteTeamKillPlayer(ByteWriter writer, TeamKillPlayer player)
    {
        writer.WriteString(player.Id);
        writer.WriteString(player.Role);
        writer.WriteString(player.RoleColor);
        
        TeamKillRoom.WriteVector3(writer, player.Position);
    }
}