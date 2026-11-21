using Interactables.Interobjects.DoorUtils;
using LabExtended.Extensions;
using MapGeneration;

using NiveraAPI.IO.Serialization;

using UnityEngine;

namespace PRTS.Client.Sitrep.TeamKills.Objects;

/// <summary>
/// Represents a room object in a team kill scenario. This class contains properties
/// to define the room's dimensions, position, and name, as well as methods for
/// serializing and deserializing room data.
/// </summary>
public class TeamKillRoom
{
    /// <summary>
    /// Represents the width of the room.
    /// </summary>
    public volatile float Width = 0f;

    /// <summary>
    /// Represents the height of the room.
    /// </summary>
    public volatile float Height = 0f;

    /// <summary>
    /// Represents the top left X coordinate of the room.
    /// </summary>
    public volatile float TopLeftX = 0f;
    
    /// <summary>
    /// Represents the top left Z coordinate of the room.
    /// </summary>
    public volatile float TopLeftZ = 0f;

    /// <summary>
    /// Represents the name of the room.
    /// </summary>
    public volatile string Name = string.Empty;

    /// <summary>
    /// Represents the position of the room as a 3D vector.
    /// </summary>
    public Vector3 Position;

    public volatile List<TeamKillDoor> Doors = new();

    /// <summary>
    /// Serializes the components of a Vector3 instance into a ByteWriter object.
    /// </summary>
    /// <param name="writer">
    /// The ByteWriter instance used to write serialized data.
    /// </param>
    /// <param name="vector">
    /// The Vector3 instance containing the x, y, and z components to be serialized.
    /// </param>
    public static void WriteVector3(ByteWriter writer, Vector3 vector)
    {
        writer.WriteFloat(vector.x);
        writer.WriteFloat(vector.y);
        writer.WriteFloat(vector.z);
    }

    /// <summary>
    /// Serializes the properties of a TeamKillRoom instance into a ByteWriter object.
    /// </summary>
    /// <param name="writer">
    /// The ByteWriter instance used to write serialized data.
    /// </param>
    /// <param name="teamKillRoom">
    /// The TeamKillRoom instance containing the properties to be serialized.
    /// </param>
    public static void WriteTeamKillRoom(ByteWriter writer, TeamKillRoom teamKillRoom)
    {
        writer.WriteFloat(teamKillRoom.Width);
        writer.WriteFloat(teamKillRoom.Height);
        
        writer.WriteFloat(teamKillRoom.TopLeftX);
        writer.WriteFloat(teamKillRoom.TopLeftZ);
        
        writer.WriteString(teamKillRoom.Name);
        
        WriteVector3(writer, teamKillRoom.Position);
        
        writer.WriteInt32(teamKillRoom.Doors.Count);
        
        foreach (var door in teamKillRoom.Doors)
            TeamKillDoor.WriteTeamKillDoor(writer, door);
    }

    /// <summary>
    /// Converts a RoomIdentifier instance into a TeamKillRoom instance, mapping room properties such as
    /// name, dimensions, position, and bounds to the TeamKillRoom data structure.
    /// </summary>
    /// <param name="room">
    /// The RoomIdentifier instance containing the source room data to be converted.
    /// </param>
    /// <returns>
    /// A TeamKillRoom instance populated with the corresponding data from the RoomIdentifier.
    /// </returns>
    public static TeamKillRoom ConvertRoom(RoomIdentifier room)
    {
        var tkRoom = new TeamKillRoom();

        if (room.Name != RoomName.Unnamed)
            tkRoom.Name = $"{room.Name} ({room.Shape})";
        else
            tkRoom.Name = $"{room.name.RemoveBracketsOnEndOfName()} ({room.Shape})";
        
        tkRoom.Width = room.WorldspaceBounds.size.x;
        tkRoom.Height = room.WorldspaceBounds.size.z;
        
        tkRoom.TopLeftX = room.WorldspaceBounds.min.x;
        tkRoom.TopLeftZ = room.WorldspaceBounds.min.z;

        tkRoom.Position = room.WorldspaceBounds.center;

        foreach (var door in DoorVariant.AllDoors)
        {
            if (door != null 
                && door.Rooms?.Length > 0
                && door.Rooms.Contains(room)
                && !tkRoom.Doors.Any(d => d.Position == door.transform.position))
            {
                tkRoom.Doors.Add(TeamKillDoor.ConvertDoor(door));
            }    
        }
        
        return tkRoom;
    }
}