using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using Dalamud.Game;
using GameAction = Lumina.Excel.Sheets.Action;

namespace Xaiver.Dalamud;

internal static class XaiverPtlEditor
{
    private static string? localNames;

    private static string ReadLocalNames()
    {
        if (localNames is not null) return localNames;
        var names = new Dictionary<uint, string>();
        foreach (var row in Plugin.DataManager.GetExcelSheet<GameAction>(ClientLanguage.English))
        {
            if (row.RowId == 0 || row.IsPvP) continue;
            var label = row.Name.ToString();
            if (!string.IsNullOrWhiteSpace(label)) names[row.RowId] = UiZhTw.Label(label);
        }
        // Default JSON escaping protects the script element from delimiters in data.
        return localNames = JsonSerializer.Serialize(names);
    }

    private static string Resource(string name)
    {
        using var stream = typeof(XaiverPtlEditor).Assembly.GetManifestResourceStream("Xaiver.Dalamud.Ptl." + name)
            ?? throw new IOException("找不到 PTL 編輯器元件：" + name);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    // The browser receives a fixed self-contained local page. No game state, network URL,
    // or imported timeline is passed to the browser or interpreted as HTML.
    internal static void Open()
    {
        var directory = Path.Combine(Plugin.PluginInterface.GetPluginConfigDirectory(), "TimelineEditor");
        Directory.CreateDirectory(directory);
        var html = Resource("ptl.html")
            .Replace("<link rel=\"stylesheet\" href=\"ptl.css\">", "<style>" + Resource("ptl.css") + "</style>",
                StringComparison.Ordinal)
            .Replace("<script src=\"ptl-model.js\"></script>", "<script type=\"application/json\" id=\"ptl-native-names\">" +
                ReadLocalNames() + "</script><script>" + Resource("ptl-model.js") + "</script>",
                StringComparison.Ordinal)
            .Replace("<script src=\"ptl-editor.js\"></script>", "<script>" + Resource("ptl-editor.js") + "</script>",
                StringComparison.Ordinal)
            .Replace("<head>", "<head><meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'; " +
                "script-src 'unsafe-inline'; style-src 'unsafe-inline'; base-uri 'none'; form-action 'none'\">",
                StringComparison.Ordinal);
        var filename = Path.Combine(directory, "Xaiver-PTL-Editor.html");
        File.WriteAllText(filename, html, new UTF8Encoding(false));
        using var browser = Process.Start(new ProcessStartInfo(filename) { UseShellExecute = true });
    }
}
