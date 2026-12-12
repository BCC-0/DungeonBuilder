using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Identifies the local player and the role that was chosen in the main menu.
/// The id is made once and stored, so the game can tell a map the player made
/// from a map that was shared with the player.
/// </summary>
public static class PlayerProfile
{
    private const string ProfileFileName = "profile.txt";

    private static string playerId;
    private static string playerName;
    private static MenuRole role = MenuRole.Farmer;

    /// <summary>
    /// Gets the id of the local player. It is made and stored on first use.
    /// </summary>
    public static string PlayerId
    {
        get
        {
            Load();

            return playerId;
        }
    }

    /// <summary>
    /// Gets the name of the local player.
    /// </summary>
    public static string PlayerName
    {
        get
        {
            Load();

            return playerName;
        }
    }

    /// <summary>
    /// Gets or sets the role the player chose in the main menu.
    /// </summary>
    public static MenuRole Role
    {
        get => role;
        set => role = value;
    }

    /// <summary>
    /// Reads the stored profile, and makes a new one when there is none.
    /// </summary>
    private static void Load()
    {
        if (!string.IsNullOrEmpty(playerId))
        {
            return;
        }

        string path = Application.persistentDataPath + "/" + ProfileFileName;

        if (File.Exists(path))
        {
            string[] lines = File.ReadAllLines(path);

            if (lines.Length >= 2)
            {
                playerId = lines[0];
                playerName = lines[1];
            }
        }

        if (string.IsNullOrEmpty(playerId))
        {
            playerId = Guid.NewGuid().ToString("N");
            playerName = "Player";

            File.WriteAllLines(path, new[] { playerId, playerName });
        }
    }
}
