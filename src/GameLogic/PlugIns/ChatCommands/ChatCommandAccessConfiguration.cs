// <copyright file="ChatCommandAccessConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

/// <summary>
/// Configuration for chat command access.
/// </summary>
public class ChatCommandAccessConfiguration
{
    /// <summary>
    /// Gets or sets a value indicating whether all players can execute commands that require game master status.
    /// </summary>
    [Display(Name = "ChatCommandAccessConfiguration_AllowAllPlayers_Name", Description = "ChatCommandAccessConfiguration_AllowAllPlayers_Description", ResourceType = typeof(PlugInResources))]
    public bool AllowAllPlayers { get; set; } = true;
}
