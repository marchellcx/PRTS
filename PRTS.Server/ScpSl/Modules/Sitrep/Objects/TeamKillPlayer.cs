using System.Numerics;

using NiveraAPI.IO.Storage;
using NiveraAPI.IO.Serialization;

using PRTS.Profiles;
using PRTS.Profiles.Objects;

namespace PRTS.ScpSl.Modules.Sitrep.Objects;

/// <summary>
/// Represents a player involved in a team-killing incident, containing various properties
/// such as position, unique identifier, role, and profile information.
/// </summary>
public class TeamKillPlayer
{
    private volatile bool profileChecked;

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
    /// Represents the color associated with the player's role in the context of a team-killing incident.
    /// </summary>
    public volatile string RoleColor = string.Empty;

    /// <summary>
    /// Represents the player's associated profile, containing user-specific information and data.
    /// </summary>
    public volatile StorageValue<ProfileInfo>? Profile;

    /// <summary>
    /// Retrieves a descriptive text representation of the player's information,
    /// including their nickname (if available) and role, or their ID and role as fallback.
    /// </summary>
    public string Text
    {
        get
        {
            if (TryGetProfile(out var profile))
                return $"{profile.Value.GetNickname()} ({Role})";
            
            return $"{Id} ({Role})";
        }
    }

    /// <summary>
    /// Provides a descriptive log representation of the player, including role, nickname, user ID,
    /// and Discord ID (if available), formatted for reporting purposes.
    /// </summary>
    public string LogText
    {
        get
        {
            if (TryGetProfile(out var profile))
            {
                if (profile.Value.DiscordId != 0)
                    return $"**[{Role}]** {profile.Value.GetNickname()} ({profile.Value.UserId}) <@{profile.Value.DiscordId}>";
                
                return $"**[{Role}]** {profile.Value.GetNickname()} ({profile.Value.UserId})";
            }
            
            return $"**[{Role}]** {Id}";
        }
    }

    /// <summary>
    /// Gets a value indicating whether the player has an associated profile.
    /// </summary>
    public bool HasProfile
    {
        get
        {
            if (!profileChecked)
            {
                profileChecked = true;
                return ProfileManager.TryGetProfileByUserId(Id, out Profile);
            }
            
            return Profile != null;
        }
    }

    /// <summary>
    /// Attempts to retrieve the profile associated with the current instance of the <see cref="TeamKillPlayer"/> class.
    /// </summary>
    /// <param name="profile">
    /// When this method returns, contains the profile associated with the current instance,
    /// if one exists; otherwise, contains null.
    /// </param>
    /// <returns>
    /// <c>true</c> if a profile is associated with the current instance; otherwise, <c>false</c>.
    /// </returns>
    public bool TryGetProfile(out StorageValue<ProfileInfo> profile)
    {
        if (!HasProfile)
        {
            profile = null!;
            return false;
        }

        profile = Profile!;
        return true;
    }

    /// <summary>
    /// Reads a <see cref="TeamKillPlayer"/> instance from the provided <see cref="ByteReader"/>.
    /// </summary>
    /// <param name="reader">
    /// The <see cref="ByteReader"/> instance used to deserialize the <see cref="TeamKillPlayer"/> data.
    /// </param>
    /// <returns>
    /// A new instance of <see cref="TeamKillPlayer"/> populated with data read from the <see cref="ByteReader"/>.
    /// </returns>
    public static TeamKillPlayer ReadTeamKillPlayer(ByteReader reader)
    {
        var player = new TeamKillPlayer();

        player.Id = reader.ReadString();
        player.Role = reader.ReadString();
        player.RoleColor = reader.ReadString();

        player.Position = TeamKillRoom.ReadVector3(reader);
        return player;
    }
}