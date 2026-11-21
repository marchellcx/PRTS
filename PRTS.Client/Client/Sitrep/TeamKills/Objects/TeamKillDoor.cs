using Interactables.Interobjects;
using Interactables.Interobjects.DoorUtils;

using NiveraAPI.IO.Serialization;

using UnityEngine;

namespace PRTS.Client.Sitrep.TeamKills.Objects;

/// <summary>
/// Represents a TeamKillDoor object within the game environment.
/// This class encapsulates the door's spatial properties and provides
/// methods for serialization and deserialization of the object.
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
    /// Represents the width of the door in the TeamKillDoor object.
    /// This value is a floating-point number and can be modified dynamically.
    /// </summary>
    public volatile float Width = 0f;

    /// <summary>
    /// Indicates whether the TeamKillDoor object is currently open.
    /// This boolean value can be dynamically updated to reflect the door's
    /// open or closed state within the environment.
    /// </summary>
    public volatile bool Open;

    /// <summary>
    /// Indicates whether the TeamKillDoor object has been destroyed.
    /// This boolean value is used to track the state of the door within the game environment.
    /// A destroyed state signifies that the door is no longer active or functional.
    /// </summary>
    public volatile bool Destroyed;

    /// <summary>
    /// Writes a <see cref="TeamKillDoor"/> object to the specified <see cref="ByteWriter"/> instance.
    /// The method serializes the door's width, position, and rotation into the output stream.
    /// </summary>
    /// <param name="writer">An instance of <see cref="ByteWriter"/> used for writing serialized data.</param>
    /// <param name="door">The <see cref="TeamKillDoor"/> instance containing the data to be serialized.</param>
    public static void WriteTeamKillDoor(ByteWriter writer, TeamKillDoor door)
    {
        writer.WriteFloat(door.Width);
        
        writer.WriteBool(door.Open);
        writer.WriteBool(door.Destroyed);
        
        TeamKillRoom.WriteVector3(writer, door.Position);
        TeamKillRoom.WriteVector3(writer, door.EulerRotation);
    }

    /// <summary>
    /// Converts a <see cref="DoorVariant"/> instance to a <see cref="TeamKillDoor"/> object.
    /// This method extracts spatial properties and calculates the width from the associated colliders.
    /// </summary>
    /// <param name="door">The <see cref="DoorVariant"/> instance to be converted into a <see cref="TeamKillDoor"/> object.</param>
    /// <returns>A <see cref="TeamKillDoor"/> object containing the converted spatial and dimensional properties.</returns>
    public static TeamKillDoor ConvertDoor(DoorVariant door)
    {
        var tkDoor = new TeamKillDoor();

        tkDoor.Position = door.transform.position;
        tkDoor.EulerRotation = door.transform.rotation.eulerAngles;

        tkDoor.Open = door.IsConsideredOpen();
        tkDoor.Destroyed = door is BreakableDoor breakableDoor && breakableDoor.Network_destroyed;
        
        for (var x = 0; x < door.AllColliders.Length; x++)
        {
            var collider = door.AllColliders[x];

            if (collider.bounds.size.x > tkDoor.Width)
            {
                tkDoor.Width = collider.bounds.size.x;
            }
        }
        
        return tkDoor;
    }
}