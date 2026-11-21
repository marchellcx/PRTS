using System.Numerics;

using NiveraAPI.IO.Serialization;

namespace PRTS.ScpSl.Modules.Sitrep.Objects;

/// <summary>
/// Represents a door object within the system, providing properties to define its
/// position, rotational orientation, and dimensions in a 3D environment.
/// </summary>
public class TeamKillDoor
{
    /// <summary>
    /// Defines the position of the TeamKillDoor object in 3D space.
    /// Represented as a vector, it indicates the door's location
    /// within the environment and can be adjusted dynamically.
    /// </summary>
    public Vector3 Position;

    /// <summary>
    /// Represents the rotational orientation of the TeamKillDoor object in 3D space.
    /// Defined as a quaternion, it encapsulates the door's rotation without suffering from gimbal lock.
    /// This value can be dynamically modified to change the door's orientation.
    /// </summary>
    public Vector3 EulerRotation;

    /// <summary>
    /// Indicates whether the TeamKillDoor is open. This state reflects the door's
    /// current operational status and can be updated as door interactions occur.
    /// </summary>
    public volatile bool Open;

    /// <summary>
    /// Indicates whether the TeamKillDoor object has been destroyed.
    /// This property is a boolean value and can dynamically change to reflect
    /// the current state of the door within the simulation or system environment.
    /// </summary>
    public volatile bool Destroyed;

    /// <summary>
    /// Represents the width of the door in the TeamKillDoor object.
    /// This value is a floating-point number and can be modified dynamically.
    /// </summary>
    public volatile float Width = 0f;

    /// <summary>
    /// Reads a <see cref="TeamKillDoor"/> object from the provided <see cref="ByteReader"/> instance.
    /// The method deserializes the door's height, width, position, and rotation from the input stream.
    /// </summary>
    /// <param name="reader">An instance of <see cref="ByteReader"/> used to read the serialized data.</param>
    /// <returns>A new instance of <see cref="TeamKillDoor"/> populated with the deserialized values.</returns>
    public static TeamKillDoor ReadTeamKillDoor(ByteReader reader)
    {
        var door = new TeamKillDoor();
        
        door.Width = reader.ReadFloat();
        
        door.Open = reader.ReadBool();
        door.Destroyed = reader.ReadBool();
        
        door.Position = TeamKillRoom.ReadVector3(reader);
        door.EulerRotation = TeamKillRoom.ReadVector3(reader);

        return door;
    }
}