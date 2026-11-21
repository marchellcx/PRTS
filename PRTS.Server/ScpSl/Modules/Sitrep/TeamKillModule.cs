using System.Text;
using System.Numerics;

using Discord;
using Discord.WebSocket;

using NiveraAPI.Extensions;

using NiveraAPI.IO.Configs;
using NiveraAPI.IO.Serialization;

using NiveraAPI.IO.Network.Entities.Attributes;

using PRTS.Main;
using PRTS.ScpSl.Modules.Sitrep.Objects;

using SkiaSharp;

namespace PRTS.ScpSl.Modules.Sitrep;

/// <summary>
/// The <c>TeamKillModule</c> class provides functionality for handling team-kill
/// related features within the game. This includes generating a procedural map
/// to visualize data such as kill locations and managing server commands related
/// to team-kill activities.
/// </summary>
[ClientType("PRTS.Client.Sitrep.TeamKills.TeamKillModule")]
public class TeamKillModule : ScpSlModule
{
    /// <summary>
    /// Represents the width of the team-kill image used in the procedural map generation.
    /// This value determines the horizontal dimension of the generated image in pixels.
    /// </summary>
    [Config("scp-sl", "tk-image-width", "Width of the team-kill image.")]
    public static volatile int Width = 800;

    /// <summary>
    /// Represents the height of the team-kill image used in procedural map generation.
    /// This value determines the vertical dimension of the generated image in pixels.
    /// </summary>
    [Config("scp-sl", "tk-image-height", "Height of the team-kill image.")]
    public static volatile int Height = 800;

    /// <summary>
    /// Represents the scaling factor used to convert in-game distances to pixel distances
    /// on the team-kill procedural map. This value determines the number of pixels
    /// corresponding to one meter in the game world.
    /// </summary>
    [Config("scp-sl", "tk-image-scale", "Pixels per meter in-game.")]
    public static volatile float Scale = 14f; // Pixels per meter in-game

    /// <summary>
    /// Specifies the background color of the team-kill image used within the procedural map generation.
    /// This value defines the color fill rendered behind the image's contents.
    /// </summary>
    [Config("scp-sl", "tk-image-background-color", "Background color of the team-kill image.")]
    public static volatile string BackgroundColor = "#18181b";

    /// <summary>
    /// Represents the color used for the outline of doors in the team-kill image within the procedural map generation.
    /// This color is used to visually differentiate door outlines from other map elements.
    /// </summary>
    [Config("scp-sl", "tk-image-door-outline-color", "Color of the door outline.")]
    public static volatile string DoorOutlineColor = "#0ea5e9";

    /// <summary>
    /// Represents the color used for outlining an opened door on the team-kill image.
    /// This configuration determines the visual appearance of open door outlines during the procedural map generation.
    /// </summary>
    [Config("scp-sl", "tk-image-door-open-outline-color", "Color of an opened door outline.")]
    public static volatile string DoorOpenOutlineColor = Color.Green.ToString();

    /// <summary>
    /// Represents the color used to outline a destroyed door in the team-kill image.
    /// This value defines the visual distinction for destroyed doors in the procedural map generation.
    /// </summary>
    [Config("scp-sl", "tk-image-door-destroyed-outline-color", "Color of a destroyed door outline.")]
    public static volatile string DoorDestroyedOutlineColor = Color.Red.ToString();
    
    /// <summary>
    /// Represents the color of the room outline used in the procedural map generation.
    /// This value determines the visual appearance of room boundaries on the generated image.
    /// </summary>
    [Config("scp-sl", "tk-image-room-outline-color", "Color of the room outline.")]
    public static volatile string RoomOutlineColor = "#3f3f46";

    /// <summary>
    /// Represents the color used for room labels on the team-kill image in the procedural map generation.
    /// This value determines the visual appearance of the text labels identifying rooms within the generated image.
    /// </summary>
    [Config("scp-sl", "tk-image-room-label-color", "Color of the room label.")]
    public static volatile string RoomLabelColor = "#52525b";

    /// <summary>
    /// Specifies the color used to represent bullet trajectories on the team-kill image.
    /// This value determines the visual styling of trajectory lines displayed in the procedural map.
    /// </summary>
    [Config("scp-sl", "tk-image-bullet-trajectory-color", "Color of the bullet trajectory.")]
    public static volatile string BulletTrajectoryColor = "#f97316";

    /// <summary>
    /// Represents the default color used for player dots in the team-kill image visualization.
    /// This color is utilized to identify players' positions on the procedural map image.
    /// </summary>
    [Config("scp-sl", "tk-image-player-dot-color", "Color of the player dot.")]
    public static volatile string DefaultPlayerDotColor = "#71717a";

    /// <summary>
    /// Represents the default color used to render player names on the team-kill image.
    /// This value determines the visual appearance of player names, ensuring clarity and consistency within the image.
    /// </summary>
    [Config("scp-sl", "tk-image-player-name-color", "Color of the player name.")]
    public static volatile string DefaultPlayerNameColor = "#e4e4e7";

    /// <summary>
    /// Represents the color of the distance indicator used in the team-kill image within the procedural map generation process.
    /// This value determines the visual appearance of distance indication elements in the generated image.
    /// </summary>
    [Config("scp-sl", "tk-image-distance-indicator-color", "Color of the distance indicator.")]
    public static volatile string DistanceIndicatorColor = "#e4e4e7";

    /// <summary>
    /// Generates an image visualizing a team kill event, including room structures,
    /// trajectory of the killing shot, and positions of nearby players.
    /// </summary>
    /// <param name="teamKillInfo">
    /// An object containing detailed information about the team kill event,
    /// such as attacker and target positions, nearby rooms, and witnesses.
    /// </param>
    /// <returns>
    /// A byte array representing the generated image encoded in PNG format.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when the <paramref name="teamKillInfo"/> parameter is null.
    /// </exception>
    public static MemoryStream CreateImage(TeamKillInfo teamKillInfo)
    {
        if (teamKillInfo == null)
            throw new ArgumentNullException(nameof(teamKillInfo));
        
        using var surface = SKSurface.Create(new SKImageInfo(Width, Height));
        
        var canvas = surface.Canvas;
        var placedTextRects = new List<SKRect>();

        canvas.Clear(SKColor.Parse(BackgroundColor));
        
        SKPoint WorldToCanvas(Vector3 worldPos)
        {
            var cx = Width / 2f + (worldPos.X - teamKillInfo.Attacker.Position.X) * Scale;
            var cy = Height / 2f - (worldPos.Z - teamKillInfo.Attacker.Position.Z) * Scale;
            
            return new SKPoint(cx, cy);
        }
        
        void DrawNonOverlappingText(string text, float posX, float posY, SKTextAlign align, SKFont font, SKPaint paint, out float fixedX, out float fixedY)
        {
            SKRect bounds = new SKRect();
            
            font.MeasureText(text, out bounds);
            
            var x = posX + 12f;
            var y = posY + (bounds.Height / 2f);
            
            var textRect = new SKRect(
                x, 
                y + bounds.Top, 
                x + bounds.Width, 
                y + bounds.Bottom
            );
            
            var maxTries = 10;
            
            for (var i = 0; i < maxTries; i++)
            {
                var hasCollision = false;
                
                foreach (var existingRect in placedTextRects)
                {
                    if (textRect.IntersectsWith(existingRect))
                    {
                        hasCollision = true;
                        break;
                    }
                }

                if (!hasCollision)
                    break;
                
                var shiftAmount = bounds.Height + 6f;
                
                textRect.Offset(0, shiftAmount);
            }
            
            placedTextRects.Add(textRect);

            fixedX = textRect.Left;
            fixedY = textRect.Top - bounds.Top;
            
            canvas.DrawText(text, fixedX, fixedY, align, font, paint);
        }

        var targetPx = WorldToCanvas(teamKillInfo.Target.Position);
        var shooterPx = WorldToCanvas(teamKillInfo.Attacker.Position);
        
        using var roomPaint = new SKPaint
        {
            Color = SKColor.Parse(RoomOutlineColor),
            StrokeWidth = 2.5f,
            Style = SKPaintStyle.Stroke,
            IsAntialias = true
        };
        
        using var roomTextPaint = new SKPaint
        {
            Color = SKColor.Parse(RoomLabelColor),
            IsAntialias = true
        };

        using var roomFont = new SKFont { Size = 11f };
        
        using var doorPaint = new SKPaint
        {
            Color = SKColor.Parse(DoorOutlineColor),
            StrokeWidth = 3f,
            Style = SKPaintStyle.Stroke,
            IsAntialias = true
        };

        foreach (var room in teamKillInfo.NearbyRooms)
        {
            var topLeft = WorldToCanvas(new Vector3(room.TopLeftX, 0, room.TopLeftZ + room.Height));
            var bottomRight = WorldToCanvas(new Vector3(room.TopLeftX + room.Width, 0, room.TopLeftZ));
    
            var skRect = new SKRect(
                Math.Min(topLeft.X, bottomRight.X),
                Math.Min(topLeft.Y, bottomRight.Y),
                Math.Max(topLeft.X, bottomRight.X),
                Math.Max(topLeft.Y, bottomRight.Y)
            );
            
            canvas.DrawRect(skRect, roomPaint);
            
            if (!string.IsNullOrEmpty(room.Name))
                DrawNonOverlappingText(room.Name, skRect.MidX, skRect.MidY, SKTextAlign.Center, roomFont, roomTextPaint, out _, out _);

            foreach (var door in room.Doors)
            {
                var centerPx = WorldToCanvas(door.Position);
                var yRotRadians = door.EulerRotation.Y * (float)(Math.PI / 180.0);
                
                var halfScaledWidth = (door.Width / 2f) * Scale;
    
                var dx = (float)(Math.Cos(yRotRadians) * halfScaledWidth);
                var dz = (float)(Math.Sin(yRotRadians) * halfScaledWidth);
                
                var p1 = new SKPoint(centerPx.X - dx, centerPx.Y + dz);
                var p2 = new SKPoint(centerPx.X + dx, centerPx.Y - dz);

                if (door.Destroyed)
                {
                    try
                    {
                        doorPaint.Color = SKColor.Parse(DoorDestroyedOutlineColor);
                    }
                    catch
                    {
                        doorPaint.Color = SKColor.Parse(DoorOutlineColor);
                    }
                }
                else if (door.Open)
                {
                    try
                    {
                        doorPaint.Color = SKColor.Parse(DoorOpenOutlineColor);
                    }
                    catch
                    {
                        doorPaint.Color = SKColor.Parse(DoorOutlineColor);
                    }
                }
                else
                {
                    doorPaint.Color = SKColor.Parse(DoorOutlineColor);
                }

                canvas.DrawLine(p1, p2, doorPaint);
            }
        }

        using var linePaint = new SKPaint
        {
            Color = SKColor.Parse(BulletTrajectoryColor),
            StrokeWidth = 4f,
            Style = SKPaintStyle.Stroke,
            PathEffect = SKPathEffect.CreateDash([12f, 8f], 0f),
            IsAntialias = true
        };
        
        canvas.DrawLine(shooterPx, targetPx, linePaint);
        
        var distance = Vector3.Distance(teamKillInfo.Attacker.Position, teamKillInfo.Target.Position);

        using var textFont = new SKFont { Size = 13f };
        
        using var textPaint = new SKPaint
        {
            Color = SKColor.Parse(DefaultPlayerNameColor),
            IsAntialias = true
        };
        
        using var dotPaint = new SKPaint
        {
            Color = SKColor.Parse(DefaultPlayerDotColor),
            Style = SKPaintStyle.Fill,
            IsAntialias = true
        };
        
        foreach (var witness in teamKillInfo.NearbyPlayers)
        {
            var wPx = WorldToCanvas(witness.Position);

            try
            {
                if (!witness.RoleColor.StartsWith("#"))
                    witness.RoleColor = "#" + witness.RoleColor;
                
                dotPaint.Color = SKColor.Parse(witness.RoleColor);
                textPaint.Color = dotPaint.Color;
            }
            catch (Exception ex)
            {
                Utils.Error("TeamKillModule", $"Could not set Witness Role Color:\n{ex}");
                
                dotPaint.Color = SKColor.Parse(DefaultPlayerDotColor);
                textPaint.Color = SKColor.Parse(DefaultPlayerNameColor);
            }

            canvas.DrawCircle(wPx, 5f, dotPaint);
            
            DrawNonOverlappingText(witness.Text, wPx.X + 8, wPx.Y + 4, SKTextAlign.Left, textFont, textPaint, out var dotX, out var dotY);
        }
        
        try
        {
            if (!teamKillInfo.Attacker.RoleColor.StartsWith("#"))
                teamKillInfo.Attacker.RoleColor = "#" + teamKillInfo.Attacker.RoleColor;
                
            dotPaint.Color = SKColor.Parse(teamKillInfo.Attacker.RoleColor);
            textPaint.Color = dotPaint.Color;
        }
        catch (Exception ex)
        {
            Utils.Error("TeamKillModule", $"Could not set Attacker Role Color ({teamKillInfo.Attacker.RoleColor}):\n{ex}");
                
            dotPaint.Color = SKColor.Parse(DefaultPlayerDotColor);
            textPaint.Color = SKColor.Parse(DefaultPlayerNameColor);
        }
        
        canvas.DrawCircle(shooterPx, 5f, dotPaint);
        
        DrawNonOverlappingText($"A: {teamKillInfo.Attacker.Text}", shooterPx.X + 15, shooterPx.Y + 5, SKTextAlign.Left, textFont, textPaint, out var aDotX, out var aDotY);
        
        try
        {
            if (!teamKillInfo.Target.RoleColor.StartsWith("#"))
                teamKillInfo.Target.RoleColor = "#" + teamKillInfo.Target.RoleColor;
                
            dotPaint.Color = SKColor.Parse(teamKillInfo.Target.RoleColor);
            textPaint.Color = dotPaint.Color;
        }
        catch (Exception ex)
        {
            Utils.Error("TeamKillModule", $"Could not set Target Role Color ({teamKillInfo.Attacker.RoleColor}):\n{ex}");
                
            dotPaint.Color = SKColor.Parse(DefaultPlayerDotColor);
            textPaint.Color = SKColor.Parse(DefaultPlayerNameColor);
        }
        
        canvas.DrawCircle(targetPx, 5f, dotPaint);
        
        DrawNonOverlappingText($"T: {teamKillInfo.Target.Text}", targetPx.X + 15, targetPx.Y + 5, SKTextAlign.Left, textFont, textPaint, out var tDotX, out var tDotY);
        
        var midPx = new SKPoint((shooterPx.X + targetPx.X) / 2f, (shooterPx.Y + targetPx.Y) / 2f);
        
        try
        {
            textPaint.Color = SKColor.Parse(DistanceIndicatorColor);
        }
        catch (Exception ex)
        {
            Utils.Error("TeamKillModule", $"Could not set Target Role Color ({teamKillInfo.Attacker.RoleColor}):\n{ex}");

            textPaint.Color = SKColor.Parse(DefaultPlayerNameColor);
        }
        
        DrawNonOverlappingText($"{distance:F1} m", midPx.X + 12, midPx.Y - 12, SKTextAlign.Left, textFont, textPaint, out _, out _);

        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        
        var stream = new MemoryStream();
        
        data.SaveTo(stream);
        
        stream.Position = 0;
        return stream;
    }

    /// <summary>
    /// Processes a team kill event by reading the information from the provided data stream
    /// and forwarding the details to the appropriate Discord channel with a visualization and event summary.
    /// </summary>
    /// <param name="reader">
    /// A <see cref="ByteReader"/> instance containing serialized data about the team kill event,
    /// including player details, nearby rooms, and the Discord channel to notify.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when the <paramref name="reader"/> parameter is null.
    /// </exception>
    [ServerCmd]
    public void CmdPostTeamKill(ByteReader reader)
    {
        var info = TeamKillInfo.ReadTeamKillInfo(reader);

        if (!ScpSlServer.ChannelAliases.TryGetValue(info.ChannelAlias, out var channelId))
        {
            Log.Error($"Could not post team-kill to channel alias &3{info.ChannelAlias}&r: alias not found");
            return;
        }
        
        Log.Debug($"Received TK: {info.Attacker.Text} -> {info.Target.Text} ({info.NearbyRooms.Count} rooms, {info.NearbyPlayers.Count} players) to {channelId}");

        Task.Run(async () =>
        {
            try
            {
                if (MainBotInstance.Instance == null || MainBotInstance.Instance.Client == null || !MainBotInstance.Instance.IsConnected)
                {
                    Log.Error("Failed to post team kill to Discord: MainBotInstance is null or not connected");
                    return;
                }

                var channel = MainBotInstance.Instance.Client.GetChannelAsync(channelId);

                if (!channel.IsCompletedSuccessfully)
                {
                    Log.Error("Failed to post team kill to Discord: Channel retrieval failed");
                    return;
                }

                if (channel.Result is not SocketTextChannel textChannel)
                {
                    Log.Error("Failed to post team kill to Discord: Channel is not a text channel");
                    return;
                }

                Log.Debug($"Posting image to {textChannel.Name}");

                var image = CreateImage(info);
                var imageAttachment = new FileAttachment(image, $"TeamKill_{DateTime.UtcNow.Ticks}.png", "Situace při TK", false, false);

                Log.Debug($"Image size: {image.Length / 1024} kB");

                var embed = new EmbedBuilder();

                embed.WithTitle("⚠️ | Team Kill");
                
                embed.AddField("🔫 | Hráč", info.Attacker.LogText);
                embed.AddField("💀 | Cíl", info.Target.LogText);
                embed.AddField("💣 | Zbraň", $"{info.DamageName} ({info.DamageAmount} HP)");
                embed.AddField("📍 | Vzdálenost", $"{Vector3.Distance(info.Attacker.Position, info.Target.Position)} m");

                if (info.NearbyPlayers.Count > 0)
                {
                    var sb = new StringBuilder();

                    foreach (var kvp in info.NearbyPlayers)
                        sb.AppendLine($"- [{Vector3.Distance(kvp.Position, info.Target.Position)}] {kvp.LogText}");

                    embed.WithDescription($"**👥 | Hráči v blízkosti**\n{sb}");

                    sb.Clear();
                }

                embed.WithAuthor(Server.ServerName.RemoveHtmlTags());
                embed.WithCurrentTimestamp();

                embed.WithColor(Color.Red);

                Log.Debug("Posting embed with attachment");

                await textChannel.SendFileAsync(imageAttachment, embed: embed.Build(), allowedMentions: AllowedMentions.None);
                await image.DisposeAsync();
            }
            catch (Exception ex)
            {
                Log.Error($"Failed to post team kill to Discord:\n{ex}");
            }
        });
    }
}