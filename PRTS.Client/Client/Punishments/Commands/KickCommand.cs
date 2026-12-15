using LabExtended.API;

using LabExtended.Commands;
using LabExtended.Commands.Attributes;
using LabExtended.Commands.Interfaces;

using System.Text;

namespace PRTS.Client.Punishments.Commands;

/// <summary>
/// Kicks selected players from the server.
/// </summary>
[Command("kick", "Kicks a selected list of players.")]
public class KickCommand : CommandBase, IServerSideCommand
{
    [CommandOverload("Kicks a selected list of players.", null)]
    private void Kick(List<ExPlayer> targets, string reason = "No reason specified.")
    {
        if (targets.Count < 1)
        {
            Fail($"No players were provided.");
        }
        else
        {
            var sb = new StringBuilder();
            var count = targets.Count;

            targets.RemoveAll(p =>
            {
                if (p?.ReferenceHub == null)
                {
                    sb.AppendLine($"Attempted to kick a null or invalid player");
                    return true;
                }

                if (p.UserGroup == null)
                    return false;

                if (Sender.UserGroup != null && Sender.UserGroup.KickPower < p.UserGroup.RequiredKickPower)
                {
                    sb.AppendLine($"Player {p.ToCommandString()} will not be kicked - not enough kick power!");
                    return true;
                }

                return false;
            });

            if (targets.Count != count)
            {
                if (targets.Count < 1)
                {
                    Fail($"No players were provided.{(sb.Length > 0 ? $"\n{sb}" : "")}");
                    return;
                }
                else
                {
                    Write($"\n{sb}", false);
                }
            }

            targets.ForEach(p => p.Kick(Sender, reason));

            Ok($"Kicked &3{targets.Count}&r player(s) for &6{reason}&r!\n{string.Join($"\n- ", targets.Select(p => $"{p.UserId} {p.Nickname}"))}");
        }
    }
}