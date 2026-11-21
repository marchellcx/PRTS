using System.Collections.Concurrent;
using System.Numerics;

using NiveraAPI.IO.Serialization;

namespace PRTS.ScpSl.Modules.Sitrep.Objects;

/// <summary>
/// Represents a designated room in the game used for tracking team kill events and related information.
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

    /// <summary>
    /// Represents a collection of doors associated with the room,
    /// where each door is defined by its position, rotation, and dimensions.
    /// </summary>
    public volatile ConcurrentBag<TeamKillDoor> Doors = new();
    
    /// <summary>
    /// Reads a Vector3 from the provided ByteReader.
    /// </summary>
    /// <param name="reader">The ByteReader instance used to read the Vector3 components.</param>
    /// <returns>A Vector3 constructed from three float values read from the ByteReader.</returns>
    public static Vector3 ReadVector3(ByteReader reader)
    {
        return new(reader.ReadFloat(), reader.ReadFloat(), reader.ReadFloat());
    }

    /// <summary>
    /// Reads a TeamKillRoom instance from the provided ByteReader.
    /// </summary>
    /// <param name="reader">The ByteReader instance used to read the TeamKillRoom properties.</param>
    /// <returns>A TeamKillRoom instance populated with data read from the ByteReader.</returns>
    public static TeamKillRoom ReadTeamKillRoom(ByteReader reader)
    {
        var room = new TeamKillRoom();

        room.Width = reader.ReadFloat();
        room.Height = reader.ReadFloat();
        
        room.TopLeftX = reader.ReadFloat();
        room.TopLeftZ = reader.ReadFloat();
        
        room.Name = reader.ReadString();
        room.Position = ReadVector3(reader);

        var doors = reader.ReadInt32();
        
        for (var x = 0; x < doors; x++)
            room.Doors.Add(TeamKillDoor.ReadTeamKillDoor(reader));
        
        return room;
    }
}