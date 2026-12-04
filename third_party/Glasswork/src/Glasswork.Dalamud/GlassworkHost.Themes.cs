using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;
using Glasswork.Themes;
using TerraFX.Interop.DirectX;

namespace Glasswork.Dalamud;

public sealed partial class GlassworkHost
{
    private const string ThemesFolder = "themes";
    private const string AccentTextureName = "Glasswork accents";
    private const int MaxReadbackSide = 1024;
    private const int BytesPerPixel = 4;
    private const int FileBufferBytes = 4096;
    private const int RgbaFormat = (int)DXGI_FORMAT.DXGI_FORMAT_R8G8B8A8_UNORM;

    private LookLibrary? themes;
    private FileSystemWatcher? themeWatcher;
    private int themesChanged;

    /// <summary>
    /// The themes in the plugin's config folder's <c>themes</c> directory, as a <see cref="LookLibrary"/>. The first
    /// read creates the library and the folder, starts a file watcher and reads every theme in it; from then on the
    /// library is refreshed at <see cref="BeginFrame"/>, on the framework thread, whenever the watcher saw a file
    /// change, so a theme saved from an editor shows up in the next frame. The library and its watcher are created
    /// once: a file that does not load is one of <see cref="LookLibrary.Errors"/>, and a folder that cannot be watched
    /// leaves a library that refreshes only when <see cref="LookLibrary.Refresh"/> is called (with a warning in the log).
    /// A plugin that never reads this property never touches the folder. After <see cref="Dispose"/> it still returns
    /// the library (read once, if this is its first read) but starts no watcher and the host refreshes nothing.
    /// </summary>
    public LookLibrary Themes => themes ?? OpenThemes();

    /// <summary>
    /// Reads accent colours from an image file (any format Dalamud's texture provider decodes: PNG, JPEG, BMP, TEX and
    /// more): decodes it through <c>ITextureProvider</c>, reads the pixels back through <c>ITextureReadbackProvider</c>
    /// (scaled on the GPU so the longer side is at most 1024 pixels), and runs <see cref="AccentPalette.FromPixels"/>
    /// on a pool thread, so no frame waits on it. Start it from the draw thread with an explicit discard or keep the
    /// task and read its result on a later frame; <paramref name="accents"/> is written off the draw thread, so read it
    /// only once the task has completed.
    /// </summary>
    /// <param name="path">The image's full path.</param>
    /// <param name="accents">Where the colours go, the strongest first.</param>
    /// <param name="cancellationToken">Cancels the decode, the readback or the wait for a pool thread.</param>
    /// <returns>How many colours were written: 0 for an image of greys.</returns>
    /// <exception cref="ArgumentException"><paramref name="path"/> is null, empty or white space.</exception>
    /// <exception cref="ObjectDisposedException">The host was disposed.</exception>
    public async Task<int> AccentsFromImageAsync(string path, Memory<Color> accents, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ObjectDisposedException.ThrowIf(disposed, this);
        var services = GameKitServices();
        var textures = services.RequireTextures();
        var readback = services.RequireReadback();
        IDalamudTextureWrap wrap;
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, FileBufferBytes, FileOptions.Asynchronous);
        await using (stream.ConfigureAwait(false))
        {
            wrap = await textures.CreateFromImageAsync(stream, true, AccentTextureName, cancellationToken).ConfigureAwait(false);
        }

        var arguments = ReadbackArguments(wrap.Width, wrap.Height);
        var (specification, pixels) = await readback.GetRawImageAsync(wrap, arguments, false, cancellationToken).ConfigureAwait(false);
        return await Task.Run(() => ReadAccents(specification, pixels, accents), cancellationToken).ConfigureAwait(false);
    }

    private static TextureModificationArgs ReadbackArguments(int width, int height)
    {
        var arguments = new TextureModificationArgs { DxgiFormat = RgbaFormat };
        var longest = Math.Max(width, height);
        if (longest <= MaxReadbackSide)
        {
            return arguments;
        }

        var scale = (float)MaxReadbackSide / longest;
        arguments.NewWidth = Math.Max(1, (int)MathF.Round(width * scale));
        arguments.NewHeight = Math.Max(1, (int)MathF.Round(height * scale));
        return arguments;
    }

    private static int ReadAccents(RawImageSpecification specification, byte[] pixels, Memory<Color> accents)
    {
        if (specification.DxgiFormat != RgbaFormat)
        {
            throw new InvalidOperationException($"The texture was read back in DXGI format {specification.DxgiFormat}, not as RGBA8.");
        }

        var width = specification.Width;
        var height = specification.Height;
        var rowBytes = width * BytesPerPixel;
        var pitch = specification.Pitch;
        if (pitch != rowBytes)
        {
            for (var row = 1; row < height; row++)
            {
                pixels.AsSpan(row * pitch, rowBytes).CopyTo(pixels.AsSpan(row * rowBytes, rowBytes));
            }
        }

        return AccentPalette.FromPixels(pixels.AsSpan(0, rowBytes * height), width, height, accents.Span);
    }

    private LookLibrary OpenThemes()
    {
        var library = new LookLibrary(Path.Combine(pluginInterface.GetPluginConfigDirectory(), ThemesFolder));
        themes = library;
        if (!disposed)
        {
            themeWatcher = WatchThemes(library.Directory);
        }

        library.Refresh();
        return library;
    }

    private FileSystemWatcher? WatchThemes(string folder)
    {
        FileSystemWatcher? watcher = null;
        try
        {
            Directory.CreateDirectory(folder);
            watcher = new FileSystemWatcher(folder)
            {
                IncludeSubdirectories = false,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
            };
            watcher.Created += OnThemeFileChanged;
            watcher.Changed += OnThemeFileChanged;
            watcher.Deleted += OnThemeFileChanged;
            watcher.Renamed += OnThemeFileChanged;
            watcher.Error += OnThemeWatcherFailed;
            watcher.EnableRaisingEvents = true;
            return watcher;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or PlatformNotSupportedException)
        {
            watcher?.Dispose();
            log.Warning(exception, "Glasswork cannot watch {Folder}; its themes refresh only when Themes.Refresh is called.", folder);
            return null;
        }
    }

    private void RefreshThemes()
    {
        if (themes is null || themeWatcher is null || Interlocked.Exchange(ref themesChanged, 0) == 0)
        {
            return;
        }

        themes.Refresh();
    }

    private void CloseThemes()
    {
        themeWatcher?.Dispose();
        themeWatcher = null;
    }

    private void OnThemeFileChanged(object sender, FileSystemEventArgs arguments) => Interlocked.Exchange(ref themesChanged, 1);

    private void OnThemeWatcherFailed(object sender, ErrorEventArgs arguments) => Interlocked.Exchange(ref themesChanged, 1);
}
