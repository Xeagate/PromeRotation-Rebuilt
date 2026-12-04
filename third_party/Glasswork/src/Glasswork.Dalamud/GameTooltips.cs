using System;
using System.Collections.Generic;
using Dalamud.Plugin.Services;
using Glasswork.Backend;
using Glasswork.Game;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using LuminaAction = Lumina.Excel.Sheets.Action;
using LuminaItem = Lumina.Excel.Sheets.Item;

namespace Glasswork.Dalamud;

/// <summary>
/// Game tooltips for items and actions, built from the game's sheets in the client's language once per id and kept
/// for the host's lifetime: <see cref="GlassworkHost.Tooltips"/>. Each call refreshes only the icon's texture handle and
/// the title's rarity colour for the frame's Look, so asking every frame allocates nothing after the first. An id the
/// sheets lack reads as empty content, which shows no tooltip. Call it on the draw thread.
/// </summary>
public sealed class GameTooltips
{
    private const ulong ActionKind = 1UL << 40;
    private const ulong HighQualityKey = 1UL << 32;

    private readonly IDataManager data;
    private readonly GameIcons icons;
    private readonly Dictionary<ulong, Entry> entries = new();
    private readonly ParameterNames parameterNames;

    internal GameTooltips(IDataManager data, GameIcons icons)
    {
        this.data = data;
        this.icons = icons;
        parameterNames = ParameterName;
    }

    /// <summary>
    /// The tooltip of item <paramref name="itemId"/>, with the high quality mark and bonuses when
    /// <paramref name="highQuality"/> is asked for and the item can be high quality: its icon, its name in its rarity
    /// colour, its category, its item level as the badge, who wears it from which level, its damage, delay, defense and
    /// block, its base parameters and its description. Pass it to <see cref="Gw.GameTooltip"/>.
    /// </summary>
    public ref readonly GameTooltipContent Item(uint itemId, bool highQuality = false)
    {
        var key = itemId | (highQuality ? HighQualityKey : 0UL);
        if (!entries.TryGetValue(key, out var entry))
        {
            entry = BuildItem(itemId, highQuality);
            entries.Add(key, entry);
        }

        return ref Refresh(entry);
    }

    /// <summary>
    /// The tooltip of action <paramref name="actionId"/>: its icon, its name, its category, the level that learns it as
    /// the badge, its cast and recast times, range, radius and MP cost, and its description. Pass it to
    /// <see cref="Gw.GameTooltip"/>.
    /// </summary>
    public ref readonly GameTooltipContent Action(uint actionId)
    {
        var key = actionId | ActionKind;
        if (!entries.TryGetValue(key, out var entry))
        {
            entry = BuildAction(actionId);
            entries.Add(key, entry);
        }

        return ref Refresh(entry);
    }

    private int Language => (int)data.Language;

    private ref readonly GameTooltipContent Refresh(Entry entry)
    {
        entry.Content.Icon = icons.Get(entry.IconId, entry.HighQuality);
        entry.Content.TitleColor = entry.Rarity == 0 ? null : GameColors.Rarity(Frame.Look, (ItemRarity)entry.Rarity);
        return ref entry.Content;
    }

    private Entry BuildItem(uint itemId, bool highQuality)
    {
        try
        {
            if (!data.GetExcelSheet<LuminaItem>().TryGetRow(itemId, out var row))
            {
                return new Entry();
            }

            var facts = new ItemFacts
            {
                Name = row.Name.ExtractText(),
                Category = row.ItemUICategory.ValueNullable?.Name.ExtractText(),
                Rarity = row.Rarity,
                CanBeHighQuality = row.CanBeHq,
                Equipment = row.EquipSlotCategory.RowId != 0,
                ItemLevel = row.LevelItem.RowId,
                EquipLevel = row.LevelEquip,
                Jobs = row.ClassJobCategory.ValueNullable?.Name.ExtractText(),
                PhysicalDamage = row.DamagePhys,
                MagicDamage = row.DamageMag,
                DelayMilliseconds = row.Delayms,
                Defense = row.DefensePhys,
                MagicDefense = row.DefenseMag,
                BlockStrength = row.Block,
                BlockRate = row.BlockRate,
                Parameters = Parameters(row.BaseParam, row.BaseParamValue),
                HighQualityParameters = Parameters(row.BaseParamSpecial, row.BaseParamValueSpecial),
                Description = row.Description.ExtractText(),
            };
            return new Entry
            {
                Content = GameTooltipBuilder.Item(facts, highQuality, Language, parameterNames),
                IconId = row.Icon,
                HighQuality = highQuality && row.CanBeHq,
                Rarity = row.Rarity,
            };
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return new Entry();
        }
    }

    private Entry BuildAction(uint actionId)
    {
        try
        {
            if (!data.GetExcelSheet<LuminaAction>().TryGetRow(actionId, out var row))
            {
                return new Entry();
            }

            var description = data.GetExcelSheet<ActionTransient>().TryGetRow(actionId, out var transient) ? transient.Description.ExtractText() : null;
            var facts = new ActionFacts
            {
                Name = row.Name.ExtractText(),
                Category = row.ActionCategory.ValueNullable?.Name.ExtractText(),
                Level = row.ClassJobLevel,
                CastTenths = row.Cast100ms,
                RecastTenths = row.Recast100ms,
                Range = row.Range,
                Radius = row.EffectRange,
                CostType = row.PrimaryCostType,
                CostValue = row.PrimaryCostValue,
                Description = description,
            };
            return new Entry { Content = GameTooltipBuilder.Action(facts, Language), IconId = row.Icon };
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return new Entry();
        }
    }

    private string? ParameterName(uint id) =>
        id != 0 && data.GetExcelSheet<BaseParam>().TryGetRow(id, out var row) ? row.Name.ExtractText() : null;

    private static ItemParameter[] Parameters(Collection<RowRef<BaseParam>> parameters, Collection<short> values)
    {
        var count = 0;
        var length = Math.Min(parameters.Count, values.Count);
        for (var index = 0; index < length; index++)
        {
            if (parameters[index].RowId != 0)
            {
                count++;
            }
        }

        var read = new ItemParameter[count];
        var written = 0;
        for (var index = 0; index < length; index++)
        {
            if (parameters[index].RowId != 0)
            {
                read[written++] = new ItemParameter(parameters[index].RowId, values[index]);
            }
        }

        return read;
    }

    private sealed class Entry
    {
        public GameTooltipContent Content;
        public uint IconId;
        public bool HighQuality;
        public byte Rarity;
    }
}
