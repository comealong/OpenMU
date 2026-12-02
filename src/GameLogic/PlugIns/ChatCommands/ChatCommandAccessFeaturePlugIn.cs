// <copyright file="ChatCommandAccessFeaturePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Provides shared access configuration for chat commands.
/// </summary>
[PlugIn]
[Display(Name = "ChatCommandAccessFeaturePlugIn_Name", Description = "ChatCommandAccessFeaturePlugIn_Description", ResourceType = typeof(PlugInResources))]
[Guid("28CA6382-216C-46C0-9D7D-031C0532A24A")]
public class ChatCommandAccessFeaturePlugIn : IFeaturePlugIn, ISupportCustomConfiguration<ChatCommandAccessConfiguration>, ISupportDefaultCustomConfiguration
{
    private readonly PlugInManager _plugInManager;
    private ChatCommandAccessConfiguration? _configuration;

    /// <summary>
    /// Initializes a new instance of the <see cref="ChatCommandAccessFeaturePlugIn"/> class.
    /// </summary>
    /// <param name="plugInManager">The plugin manager.</param>
    public ChatCommandAccessFeaturePlugIn(PlugInManager plugInManager)
    {
        this._plugInManager = plugInManager;
    }

    /// <inheritdoc />
    public ChatCommandAccessConfiguration? Configuration
    {
        get => this._configuration;
        set
        {
            this._configuration = value;
            this._plugInManager.SetPlugInActivationOverride(typeof(IChatCommandPlugIn), value?.AllowAllPlayers == false ? null : true);
        }
    }

    /// <inheritdoc />
    public object CreateDefaultConfig() => new ChatCommandAccessConfiguration();
}
