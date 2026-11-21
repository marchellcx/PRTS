using LabExtended.API;

using MapGeneration;

using NiveraAPI.IO.Network.Entities.Attributes;

using PRTS.Client.Sitrep.Events;
using PRTS.Client.Sitrep.TeamKills.Objects;

using UnityEngine;

namespace PRTS.Client.Sitrep.TeamKills;

/// <summary>
/// The <c>TeamKillModule</c> class is responsible for handling operations related to team-killing events
/// within the PRTS client system. This class inherits from <see cref="PrtsModule"/> and operates as a module
/// within the client. It ensures the communication and management of team-killing incidents, including sending
/// serialized information to the server for further processing.
/// </summary>
[ServerType("PRTS.ScpSl.Modules.Sitrep.TeamKillModule")]
public class TeamKillModule : PrtsModule
{
    [IndexField] private static ushort cmd_CmdPostTeamKill;

    /// <summary>
    /// Represents the singleton instance of the <see cref="TeamKillModule"/>.
    /// This static field maintains a reference to the module instance after it is
    /// spawned in the client and ensures there is only one active instance at a time.
    /// </summary>
    public static TeamKillModule Singleton;

    /// <summary>
    /// Called when the module is spawned in the client.
    /// </summary>
    public override void OnClientSpawned()
    {
        base.OnClientSpawned();

        Singleton = this;
    }

    /// <summary>Gets called when the entity is destroyed.</summary>
    public override void OnDestroyed()
    {
        base.OnDestroyed();

        Singleton = null!;
    }

    /// <summary>
    /// Sends a command to the server to post information about a team-killing incident.
    /// This method ensures the provided team-kill information is serialized and transmitted
    /// to the server for processing or logging purposes.
    /// </summary>
    /// <param name="teamKillInfo">
    /// An instance of <see cref="TeamKillInfo"/> containing details about the team-killing event,
    /// including attacker, target, damage specifics, and nearby entities.
    /// Must not be null.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when the <paramref name="teamKillInfo"/> argument is null.
    /// </exception>
    public void CallCmdPostTeamKill(TeamKillInfo teamKillInfo)
    {
        if (teamKillInfo == null)
            throw new ArgumentNullException(nameof(teamKillInfo));
        
        SendRemoteCallback(cmd_CmdPostTeamKill, writer => TeamKillInfo.WriteTeamKillInfo(writer, teamKillInfo));
    }

    /// <summary>
    /// Sends a dummy team kill event for the specified player to the associated webhook channel.
    /// </summary>
    /// <param name="player">The player instance representing the attacker in the team kill event.</param>
    /// <returns>
    /// A boolean value indicating whether the dummy team kill event was successfully posted.
    /// </returns>
    public static bool PostDummyTeamKill(ExPlayer player, ExPlayer target)
    {
        if (Singleton == null)
            return false;
        
        if (!SitrepService.TryGetChannel(SitrepEvent.PlayerTeamKill, out var mappedChannel))
            return false;
        
        var tkInfo = new TeamKillInfo();
        
        tkInfo.ChannelAlias = mappedChannel;

        tkInfo.DamageName = "Test Report";
        tkInfo.DamageAmount = UnityEngine.Random.Range(1, 100);
            
        tkInfo.Attacker.Id = player.UserId;
        tkInfo.Attacker.Role = player.Role.Name;
        tkInfo.Attacker.RoleColor = player.Role.Color.ToHex();
        tkInfo.Attacker.Position = player.Position;
            
        tkInfo.Target.Id = target.UserId;
        tkInfo.Target.Role = target.Role.Name;
        tkInfo.Target.RoleColor = target.Role.Color.ToHex();
        tkInfo.Target.Position = target.Position;

        if (target.IsDummy)
            tkInfo.Target.Id = player.UserId;

        foreach (var other in ExPlayer.Players)
        {
            if (other?.ReferenceHub == null)
                continue;
                
            if (!other.IsAlive)
                continue;
                
            if (other == player || other == target)
                continue;

            if (Vector3.Distance(other.Position, player.Position) <= SitrepPlayerEvents.NearbyPlayerDistance
                || Vector3.Distance(other.Position, target.Position) <= SitrepPlayerEvents.NearbyPlayerDistance)
            {
                tkInfo.NearbyPlayers.Add(new TeamKillPlayer()
                {
                    Id = other.UserId,
                        
                    Role = other.Role.Name,
                    RoleColor = other.Role.Color.ToHex(),
                        
                    Position = other.Position
                });
            }
        }

        foreach (var room in RoomIdentifier.AllRoomIdentifiers)
        {
            if (room != null && 
                (Vector3.Distance(room.WorldspaceBounds.ClosestPoint(player.Position), player.Position) <= SitrepPlayerEvents.NearbyRoomDistance
                    || Vector3.Distance(room.WorldspaceBounds.ClosestPoint(target.Position), target.Position) <= SitrepPlayerEvents.NearbyRoomDistance))
            {
                tkInfo.NearbyRooms.Add(TeamKillRoom.ConvertRoom(room));
            }
        }
        
        Singleton?.CallCmdPostTeamKill(tkInfo);
        return true;
    }
}