// <copyright file="AddLuckyDragonSetItemsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds the Lucky Dragon equipment definitions used by the MuMain client at item number 67.
/// </summary>
[PlugIn]
[Display(Name = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.AddLuckyDragonSetItemsUpdatePlugIn_Name), Description = nameof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources.AddLuckyDragonSetItemsUpdatePlugIn_Description), ResourceType = typeof(MUnique.OpenMU.Persistence.Initialization.Properties.PlugInResources))]
[Guid("C2FD1219-40BC-4E76-9FF3-FE853924FC7A")]
public class AddLuckyDragonSetItemsUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The update name.
    /// </summary>
    internal const string PlugInName = "Add Lucky Dragon equipment items";

    /// <summary>
    /// The update description.
    /// </summary>
    internal const string PlugInDescription = "Adds the missing item definitions for the Lucky Dragon helm, armor, pants, gloves, and boots (group 7-11, number 67), matching the MuMain client.";

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 10, 19, 0, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    /// <remarks>
    /// The new definitions include running movement speed properties and item rule flags.
    /// </remarks>
    public override IEnumerable<UpdateDependency> DependsOn => [typeof(AddMovementSpeedAttributesPlugInSeason6).GUID, typeof(AddItemRuleFlagsPlugIn).GUID];

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var addedItems = new Armors(context, gameConfiguration).AddLuckyDragonSetItems();
        ItemRules.Apply(addedItems);
        return ValueTask.CompletedTask;
    }
}
