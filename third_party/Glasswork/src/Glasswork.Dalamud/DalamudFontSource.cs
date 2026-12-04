using System;
using System.IO;
using System.Threading;
using Dalamud;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.GameFonts;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Utility;
using Glasswork.Backend;

namespace Glasswork.Dalamud;

/// <summary>
/// Glasswork's fonts on a plugin's private Dalamud atlas. Text roles draw with the game's own face, the mono role with
/// Dalamud's Inconsolata (the game's face filling every codepoint it lacks, Cyrillic and CJK among them) and the icon
/// role with its FontAwesome glyphs, each rasterized at the pixel size it is drawn
/// at, so type stays crisp at every size a Look asks for. A handle is created lazily for every face, weight and whole
/// pixel size text asks for, locked once Dalamud has built it, and kept locked until a rebuild replaces it. Until a
/// font is available the current ImGui font stands in.
/// </summary>
/// <remarks>
/// Every member runs on the draw thread except the handler of <see cref="IFontHandle.ImFontChanged"/>, which Dalamud may
/// raise on a build thread: it only flags that fonts changed, and <see cref="BeginFrame"/> picks the new fonts up.
/// Dispose the source after the plugin unsubscribed from drawing; it disposes every lock and handle and leaves the
/// atlas itself alone.
/// </remarks>
public sealed class DalamudFontSource : IFontSource, IDisposable
{
    private const int MinSizePixels = 8;
    private const int MaxSizePixels = 72;
    private const int SizeCount = MaxSizePixels - MinSizePixels + 1;
    private const int WeightCount = 4;
    private const int TextFace = 0;
    private const int MonoFace = 1;
    private const int IconFace = 2;
    private const int FaceCount = 3;
    private const int SlotsPerFace = WeightCount * SizeCount;
    private const int SlotCount = FaceCount * SlotsPerFace;

    private readonly IFontAtlas atlas;
    private readonly Action<string, Exception?>? log;
    private readonly bool globalScaled;
    private readonly FontSlot[] slots = new FontSlot[SlotCount];
    private readonly RegisteredFace?[] faces = new RegisteredFace?[WeightCount];
    private readonly int[] resolvedWeights = new int[WeightCount];
    private readonly IFontHandle.ImFontChangedDelegate fontChangedHandler;
    private int fontsChanged;
    private int requestedCount;
    private int failedCount;
    private bool textFacesStale;
    private bool rebuildRecommended;
    private bool faulted;
    private bool disposed;

    /// <summary>Creates the source on an atlas, normally the plugin's <c>IUiBuilder.FontAtlas</c>.</summary>
    /// <param name="atlas">The atlas that builds the handles. The source never disposes it.</param>
    /// <param name="log">Receives a message and the exception when a font fails to load or the source turns itself off.</param>
    public DalamudFontSource(IFontAtlas atlas, Action<string, Exception?>? log = null)
    {
        ArgumentNullException.ThrowIfNull(atlas);
        this.atlas = atlas;
        this.log = log;
        globalScaled = atlas.IsGlobalScaled;
        fontChangedHandler = OnFontChanged;
        atlas.RebuildRecommend += OnRebuildRecommend;
    }

    /// <summary>Bumps whenever a role's font changes: a handle became available, a rebuild replaced its font, or a face was registered. Caches keyed on it are discarded.</summary>
    public int Generation { get; private set; }

    /// <summary>True while <see cref="AddFontFile"/> has a face registered, so weights draw with faces of their own instead of the game's one face.</summary>
    public bool HasWeights { get; private set; }

    /// <summary>How many font handles exist: one per face, weight and size that text has asked for.</summary>
    public int HandleCount { get; private set; }

    /// <summary>How many of those handles are built and locked, so their roles draw with their own fonts.</summary>
    public int ReadyCount { get; private set; }

    /// <summary>True after an error turned the source off for the session: every role then draws with the current ImGui font.</summary>
    public bool Faulted => faulted;

    /// <summary>
    /// The font for a role, weight and pixel size: the locked font of the matching handle when Dalamud has built it,
    /// else the current ImGui font. Asking for a font that has no handle yet marks it, and the next
    /// <see cref="BeginFrame"/> creates the handle. Allocates nothing.
    /// </summary>
    /// <param name="role">The text role; mono and icon roles have faces of their own, every other role shares the text face.</param>
    /// <param name="weight">The weight; without registered faces every weight draws with the game's face.</param>
    /// <param name="sizePixels">The size the text is drawn at, in screen pixels.</param>
    public ImFontPtr Font(TextRole role, FontWeight weight, float sizePixels)
    {
        if (disposed || faulted)
        {
            return ImGui.GetFont();
        }

        ref var slot = ref slots[SlotIndex(role, weight, sizePixels)];
        if (slot.Lock != null)
        {
            return slot.Font;
        }

        if (slot.Handle == null && !slot.Requested && !slot.Failed)
        {
            slot.Requested = true;
            requestedCount++;
        }

        return ImGui.GetFont();
    }

    /// <summary>
    /// Registers a TrueType or OpenType file as the text face for a weight. <paramref name="glyphRanges"/> limits the
    /// glyphs taken from the file to pairs of first and last codepoint (with or without ImGui's zero terminator; empty
    /// takes every glyph the file has). With <paramref name="mergeIntoDefault"/> the game's face supplies every
    /// codepoint the file does not cover, read from the file's cmap table, so a Latin face leaves the other scripts
    /// readable; the game's symbols and the glyphs Dalamud's language needs are merged either way. Text roles at that
    /// weight draw with the face from the next frame on, a weight without a file borrows the nearest registered one,
    /// and <see cref="RemoveFontFile"/> takes a face away again. Safe from draw code: the fonts it replaces are
    /// released at the start of the next frame, never mid-frame.
    /// </summary>
    /// <param name="weight">The weight the file provides.</param>
    /// <param name="path">The font file.</param>
    /// <param name="glyphRanges">The codepoints to take from the file, as ImGui range pairs; empty for all of them.</param>
    /// <param name="mergeIntoDefault">Whether the game's face fills in the codepoints the file lacks.</param>
    /// <exception cref="FormatException">The file's cmap table cannot be read and no ranges say what it covers, so the merge cannot know what it lacks.</exception>
    public void AddFontFile(FontWeight weight, string path, ReadOnlySpan<ushort> glyphRanges = default, bool mergeIntoDefault = true)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var weightIndex = WeightIndex(weight);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("The font file was not found.", path);
        }

        var ranges = glyphRanges.IsEmpty ? null : GlyphRanges.Normalize(glyphRanges);
        var fallback = mergeIntoDefault ? FallbackRanges(path, ranges) : null;
        faces[weightIndex] = new RegisteredFace(path, ranges, fallback);
        HasWeights = true;
        ResolveWeights();
        textFacesStale = true;
        Generation++;
    }

    /// <summary>
    /// Takes the face registered for a weight away: text roles at that weight draw with the nearest remaining face, or
    /// the game's face when none is left, from the next frame on. Nothing happens for a weight without a face.
    /// </summary>
    /// <param name="weight">The weight to clear.</param>
    public void RemoveFontFile(FontWeight weight)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        var weightIndex = WeightIndex(weight);
        if (faces[weightIndex] == null)
        {
            return;
        }

        faces[weightIndex] = null;
        HasWeights = AnyFace();
        ResolveWeights();
        textFacesStale = true;
        Generation++;
    }

    /// <summary>
    /// Call once per frame before any text draws: releases replaced faces, creates the handles text asked for since the
    /// previous frame under one rebuild, picks up the fonts Dalamud finished building and bumps <see cref="Generation"/>
    /// when any font changed.
    /// </summary>
    public void BeginFrame()
    {
        if (disposed || faulted)
        {
            return;
        }

        try
        {
            if (textFacesStale)
            {
                textFacesStale = false;
                ReleaseFace(TextFace);
            }

            if (requestedCount > 0)
            {
                CreateRequestedHandles();
            }

            if (Interlocked.Exchange(ref fontsChanged, 0) != 0)
            {
                RefreshLocks(relockBuilt: true);
            }
            else if (HandleCount > ReadyCount + failedCount)
            {
                RefreshLocks(relockBuilt: false);
            }

            if (rebuildRecommended)
            {
                rebuildRecommended = false;
                _ = atlas.BuildFontsAsync();
            }
        }
        catch (Exception exception)
        {
            Fault(exception);
        }
    }

    /// <summary>Unsubscribes from the atlas, then disposes every lock and every handle. The atlas itself is left alone.</summary>
    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        atlas.RebuildRecommend -= OnRebuildRecommend;
        for (var slotIndex = 0; slotIndex < SlotCount; slotIndex++)
        {
            ReleaseSlot(ref slots[slotIndex]);
        }
    }

    private static int FaceOf(TextRole role) => role switch
    {
        TextRole.Mono => MonoFace,
        TextRole.Icon => IconFace,
        _ => TextFace,
    };

    private static int WeightIndex(FontWeight weight)
    {
        var weightIndex = (int)weight;
        if (weightIndex < 0 || weightIndex >= WeightCount)
        {
            throw new ArgumentOutOfRangeException(nameof(weight));
        }

        return weightIndex;
    }

    private static ushort[]? FallbackRanges(string path, ushort[]? ranges)
    {
        ushort[] covered;
        try
        {
            covered = GlyphRanges.Coverage(File.ReadAllBytes(path));
        }
        catch (FormatException) when (ranges != null)
        {
            covered = ranges;
        }

        if (ranges != null)
        {
            covered = GlyphRanges.Intersect(ranges, covered);
        }

        return FontFallback.Missing(covered);
    }

    private bool AnyFace()
    {
        for (var weightIndex = 0; weightIndex < WeightCount; weightIndex++)
        {
            if (faces[weightIndex] != null)
            {
                return true;
            }
        }

        return false;
    }

    private int SlotIndex(TextRole role, FontWeight weight, float sizePixels)
    {
        var face = FaceOf(role);
        var weightIndex = face == TextFace ? resolvedWeights[Math.Clamp((int)weight, 0, WeightCount - 1)] : 0;
        return face * SlotsPerFace + weightIndex * SizeCount + AtlasSize(sizePixels) - MinSizePixels;
    }

    private int AtlasSize(float sizePixels)
    {
        var scale = globalScaled ? ImGuiHelpers.GlobalScale : 1f;
        if (scale <= 0f)
        {
            scale = 1f;
        }

        var size = (int)MathF.Round(sizePixels / scale, MidpointRounding.AwayFromZero);
        return Math.Clamp(size, MinSizePixels, MaxSizePixels);
    }

    private void ResolveWeights()
    {
        for (var weightIndex = 0; weightIndex < WeightCount; weightIndex++)
        {
            resolvedWeights[weightIndex] = NearestRegisteredWeight(weightIndex);
        }
    }

    private int NearestRegisteredWeight(int weightIndex)
    {
        if (faces[weightIndex] != null)
        {
            return weightIndex;
        }

        for (var distance = 1; distance < WeightCount; distance++)
        {
            var heavier = weightIndex + distance;
            if (heavier < WeightCount && faces[heavier] != null)
            {
                return heavier;
            }

            var lighter = weightIndex - distance;
            if (lighter >= 0 && faces[lighter] != null)
            {
                return lighter;
            }
        }

        return 0;
    }

    private void CreateRequestedHandles()
    {
        using var suppression = atlas.SuppressAutoRebuild();
        for (var slotIndex = 0; slotIndex < SlotCount && requestedCount > 0; slotIndex++)
        {
            ref var slot = ref slots[slotIndex];
            if (!slot.Requested)
            {
                continue;
            }

            slot.Requested = false;
            requestedCount--;
            var handle = CreateHandle(slotIndex);
            handle.ImFontChanged += fontChangedHandler;
            slot.Handle = handle;
            HandleCount++;
        }
    }

    private IFontHandle CreateHandle(int slotIndex)
    {
        var face = slotIndex / SlotsPerFace;
        var weightIndex = slotIndex % SlotsPerFace / SizeCount;
        var sizePixels = MinSizePixels + slotIndex % SizeCount;
        return face switch
        {
            MonoFace => atlas.NewDelegateFontHandle(toolkit => toolkit.OnPreBuild(preBuild => AddMonoFace(preBuild, sizePixels))),
            IconFace => atlas.NewDelegateFontHandle(toolkit => toolkit.OnPreBuild(preBuild => preBuild.AddFontAwesomeIconFont(new SafeFontConfig { SizePx = sizePixels }))),
            _ => CreateTextHandle(faces[weightIndex], sizePixels),
        };
    }

    private IFontHandle CreateTextHandle(RegisteredFace? face, int sizePixels)
    {
        if (face == null)
        {
            return atlas.NewGameFontHandle(new GameFontStyle(GameFontFamily.Axis, sizePixels));
        }

        var registered = face.Value;
        return atlas.NewDelegateFontHandle(toolkit => toolkit.OnPreBuild(preBuild => AddTextFace(preBuild, registered, sizePixels)));
    }

    private static void AddTextFace(IFontAtlasBuildToolkitPreBuild preBuild, RegisteredFace face, int sizePixels)
    {
        var config = new SafeFontConfig { SizePx = sizePixels, GlyphRanges = face.GlyphRanges };
        var font = preBuild.AddFontFromFile(face.Path, config);
        AttachGameFallbacks(preBuild, font, face.FallbackRanges, sizePixels);
        preBuild.Font = font;
    }

    // The coverage is read from the asset the atlas just loaded rather than assumed, so the game face fills exactly
    // what this Dalamud's copy of Inconsolata lacks (on 15.0.3.9: Cyrillic, Greek letters and every CJK script).
    // FindConfigPtr is not used: it returns the address of a copy on its own stack frame, and reading the file through
    // it once it returned crashed the game.
    private static void AddMonoFace(IFontAtlasBuildToolkitPreBuild preBuild, int sizePixels)
    {
        var font = preBuild.AddDalamudAssetFont(DalamudAsset.InconsolataRegular, new SafeFontConfig { SizePx = sizePixels });
        AttachGameFallbacks(preBuild, font, FontFallback.MissingFrom(preBuild.NewImAtlas, font), sizePixels);
        preBuild.Font = font;
    }

    // The game glyphs are copied into the font after the build and replace what it already has, so they are attached
    // only for the codepoints the file was found to lack; the symbols and the language extras merge the ImGui way.
    private static void AttachGameFallbacks(IFontAtlasBuildToolkitPreBuild preBuild, ImFontPtr font, ushort[]? fallbackRanges, int sizePixels)
    {
        if (fallbackRanges != null)
        {
            preBuild.AddGameGlyphs(new GameFontStyle(GameFontFamily.Axis, sizePixels), fallbackRanges, font);
        }

        var merge = new SafeFontConfig { SizePx = sizePixels, MergeFont = font };
        preBuild.AddGameSymbol(merge);
        preBuild.AttachExtraGlyphsForDalamudLanguage(merge);
    }

    private void RefreshLocks(bool relockBuilt)
    {
        var changed = false;
        for (var slotIndex = 0; slotIndex < SlotCount; slotIndex++)
        {
            ref var slot = ref slots[slotIndex];
            if (slot.Handle == null || slot.Failed || (slot.Lock != null && !relockBuilt))
            {
                continue;
            }

            changed |= RefreshLock(ref slot, slot.Handle);
        }

        if (changed)
        {
            Generation++;
        }
    }

    private bool RefreshLock(ref FontSlot slot, IFontHandle handle)
    {
        if (!handle.Available)
        {
            if (slot.Lock == null && handle.LoadException != null)
            {
                slot.Failed = true;
                failedCount++;
                log?.Invoke("A Glasswork font failed to load; its role draws with the current ImGui font.", handle.LoadException);
            }

            return false;
        }

        var locked = handle.TryLock(out _);
        if (locked == null)
        {
            return false;
        }

        if (locked.ImFont.IsNull)
        {
            locked.Dispose();
            return false;
        }

        if (slot.Lock != null)
        {
            if (locked.ImFont == slot.Font)
            {
                locked.Dispose();
                return false;
            }

            slot.Lock.Dispose();
        }
        else
        {
            ReadyCount++;
        }

        slot.Lock = locked;
        slot.Font = locked.ImFont;
        return true;
    }

    private void ReleaseFace(int face)
    {
        var changed = false;
        var first = face * SlotsPerFace;
        for (var slotIndex = first; slotIndex < first + SlotsPerFace; slotIndex++)
        {
            changed |= ReleaseSlot(ref slots[slotIndex]);
        }

        if (changed)
        {
            Generation++;
        }
    }

    private bool ReleaseSlot(ref FontSlot slot)
    {
        var hadFont = slot.Lock != null;
        if (slot.Requested)
        {
            requestedCount--;
        }

        if (slot.Failed)
        {
            failedCount--;
        }

        if (slot.Handle != null)
        {
            slot.Handle.ImFontChanged -= fontChangedHandler;
            HandleCount--;
        }

        if (slot.Lock != null)
        {
            slot.Lock.Dispose();
            ReadyCount--;
        }

        slot.Handle?.Dispose();
        slot = default;
        return hadFont;
    }

    private void Fault(Exception exception)
    {
        faulted = true;
        log?.Invoke("Glasswork fonts are off for this session; every role draws with the current ImGui font.", exception);
    }

    private void OnFontChanged(IFontHandle fontHandle, ILockedImFont lockedFont) => Volatile.Write(ref fontsChanged, 1);

    private void OnRebuildRecommend()
    {
        if (atlas.AutoRebuildMode == FontAtlasAutoRebuildMode.Disable)
        {
            rebuildRecommended = true;
        }
    }

    private struct FontSlot
    {
        public IFontHandle? Handle;
        public ILockedImFont? Lock;
        public ImFontPtr Font;
        public bool Requested;
        public bool Failed;
    }

    private readonly record struct RegisteredFace(string Path, ushort[]? GlyphRanges, ushort[]? FallbackRanges);
}
