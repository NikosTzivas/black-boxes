using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BlackBoxes;

/// <summary>
/// Single source of truth. The panel and the overlay windows all listen to <see cref="Changed"/>.
/// Everything runs on the UI thread.
/// </summary>
public sealed class AppState
{
    public List<Template> Templates { get; private set; } = new();
    public Guid? SelectedId { get; private set; }

    public bool Editing { get; private set; }
    public bool BoxesVisible { get; private set; } = true;
    public bool Collapsed { get; private set; }

    public ForegroundContext Context { get; private set; } = new("", "", null);
    public string CurrentDesktop { get; private set; } = "";
    public Dictionary<int, List<NRect>> Detected { get; private set; } = new();
    public bool OcrMissing { get; private set; }

    public event Action? Changed;
    private void Notify() => Changed?.Invoke();

    private readonly string _file;
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public AppState()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlackBoxes");
        Directory.CreateDirectory(dir);
        _file = Path.Combine(dir, "data-v1.json");

        try
        {
            if (File.Exists(_file))
            {
                var saved = JsonSerializer.Deserialize<SavedData>(File.ReadAllText(_file));
                if (saved != null)
                {
                    Templates = saved.Templates;
                    SelectedId = saved.SelectedId;
                }
            }
        }
        catch
        {
            // a damaged file must never stop the app: start empty (the old file is kept as .bak)
            try { File.Copy(_file, _file + ".bak", true); } catch { }
        }
    }

    // MARK: lookups

    public Template? Selected => Templates.FirstOrDefault(t => t.Id == SelectedId);

    /// <summary>True when at least one enabled template uses keywords (then OCR must work).</summary>
    public bool UsesKeywords => Templates.Any(t => t.Enabled && t.Keywords.Count > 0);

    /// <summary>A template is shown only when ALL its conditions match the current context.</summary>
    public bool IsActive(Template t)
    {
        if (!t.Enabled) return false;
        var s = t.Scope;
        if (!string.IsNullOrEmpty(s.ProcessName) &&
            !string.Equals(s.ProcessName, Context.ProcessName, StringComparison.OrdinalIgnoreCase))
            return false;
        // unknown title -> fail open (show the boxes)
        if (!string.IsNullOrEmpty(s.TitleContains) && Context.Title is { } title &&
            !TitleMatches(s.TitleContains, title))
            return false;
        if (!string.IsNullOrEmpty(s.DesktopId) && CurrentDesktop != "" &&
            !string.Equals(s.DesktopId, CurrentDesktop, StringComparison.OrdinalIgnoreCase))
            return false;
        return true;
    }

    /// <summary>Why a template is NOT shown right now (null = it is shown).</summary>
    public string? MismatchReason(Template t)
    {
        if (!t.Enabled) return L.T("why.disabled");
        var s = t.Scope;
        if (!string.IsNullOrEmpty(s.ProcessName) &&
            !string.Equals(s.ProcessName, Context.ProcessName, StringComparison.OrdinalIgnoreCase))
            return L.T("why.app", Context.AppName);
        if (!string.IsNullOrEmpty(s.TitleContains) && Context.Title is { } title &&
            !TitleMatches(s.TitleContains, title))
            return L.T("why.tab", title);
        if (!string.IsNullOrEmpty(s.DesktopId) && CurrentDesktop != "" &&
            !string.Equals(s.DesktopId, CurrentDesktop, StringComparison.OrdinalIgnoreCase))
            return L.T("why.space");
        return null;
    }

    // MARK: title matching (ignores volatile parts such as unread counters "(183)")

    public static string CleanTitle(string s)
    {
        var t = Regex.Replace(s, @"\(\d+\+?\)|\[\d+\+?\]", " ");
        t = Regex.Replace(t, @"^[\s•●·*]+", "");
        t = Regex.Replace(t, @"\s+", " ");
        return t.Trim();
    }

    /// <summary>Every segment of the filter ("Chat | #channel") must appear in the title.</summary>
    public static bool TitleMatches(string filter, string title)
    {
        var f = CleanTitle(filter).ToLowerInvariant().Replace(" - ", "|");
        var t = CleanTitle(title).ToLowerInvariant();
        var segments = f.Split(new[] { '|', '—', '•' },
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return segments.All(seg => t.Contains(seg));
    }

    // MARK: boxes

    public List<Box> EditableBoxes(int screen) =>
        Selected != null && Selected.Layout.TryGetValue(screen.ToString(), out var list)
            ? list.ToList()
            : new List<Box>();

    public void SetEditableBoxes(int screen, List<Box> boxes)
    {
        var t = Selected;
        if (t == null) return;
        t.Layout[screen.ToString()] = boxes;
        Notify();
    }

    public List<Box> VisibleBoxes(int screen)
    {
        var result = new List<Box>();
        if (!BoxesVisible) return result;
        foreach (var t in Templates)
            if (IsActive(t) && t.Layout.TryGetValue(screen.ToString(), out var list))
                result.AddRange(list);
        return result;
    }

    public List<string> ActiveKeywords()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<string>();
        if (!BoxesVisible) return result;
        foreach (var t in Templates)
            if (IsActive(t))
                foreach (var k in t.Keywords)
                    if (seen.Add(k)) result.Add(k);
        return result;
    }

    public int ShownCount
    {
        get
        {
            int n = 0;
            int screens = Math.Max(System.Windows.Forms.Screen.AllScreens.Length, 1);
            for (int i = 0; i < screens; i++) n += VisibleBoxes(i).Count;
            return n + Detected.Values.Sum(l => l.Count);
        }
    }

    // MARK: mutations

    public void Persist()
    {
        try
        {
            var json = JsonSerializer.Serialize(new SavedData { Templates = Templates, SelectedId = SelectedId }, Json);
            var tmp = _file + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, _file, true);
        }
        catch
        {
            // disk full / locked: the app keeps working with the in-memory state
        }
    }

    public void Mutate(Guid id, Action<Template> change)
    {
        var t = Templates.FirstOrDefault(x => x.Id == id);
        if (t == null) return;
        change(t);
        Persist();
        Notify();
    }

    public Scope CaptureScope()
    {
        var s = new Scope();
        if (Context.ProcessName != "")
        {
            s.ProcessName = Context.ProcessName;
            s.AppName = Context.AppName;
        }
        if (Context.Title != null)
        {
            var clean = CleanTitle(Context.Title);
            if (clean != "") s.TitleContains = clean;
        }
        if (CurrentDesktop != "") s.DesktopId = CurrentDesktop;
        return s;
    }

    public void NewTemplate(string name)
    {
        var t = new Template { Name = name, Scope = CaptureScope() };
        Templates.Add(t);
        SelectedId = t.Id;
        Persist();
        Notify();
    }

    public void Select(Guid id)
    {
        if (SelectedId == id) return;
        SelectedId = id;
        Persist();
        Notify();
    }

    public void Recapture(Guid id)
    {
        var s = CaptureScope();
        Mutate(id, t => t.Scope = s);
    }

    public void StartEditing()
    {
        if (Selected == null) NewTemplate(L.T("template.default", Templates.Count + 1));
        Editing = true;
        Notify();
    }

    public void SetEditing(bool on)
    {
        if (Editing == on) return;
        Editing = on;
        if (!on) Persist();
        Notify();
    }

    public void ToggleVisible()
    {
        BoxesVisible = !BoxesVisible;
        if (!BoxesVisible) Detected = new();
        Notify();
    }

    public void SetCollapsed(bool on)
    {
        if (Collapsed == on) return;
        Collapsed = on;
        Notify();
    }

    public void ClearSelectedBoxes()
    {
        var t = Selected;
        if (t == null) return;
        t.Layout = new();
        Persist();
        Notify();
    }

    public void Delete(Guid id)
    {
        Templates.RemoveAll(t => t.Id == id);
        if (SelectedId == id)
        {
            SelectedId = null;
            Editing = false;
        }
        Persist();
        Notify();
    }

    // MARK: facts reported by the monitors

    public void SetContext(ForegroundContext c)
    {
        if (c == Context) return;
        Context = c;
        if (Detected.Count > 0) Detected = new();   // stale keyword hits must not follow the user
        Notify();
    }

    public void SetDesktop(string id)
    {
        if (id == CurrentDesktop) return;
        CurrentDesktop = id;
        if (Detected.Count > 0) Detected = new();
        Notify();
    }

    public void SetDetected(int screen, List<NRect> rects)
    {
        Detected.TryGetValue(screen, out var old);
        bool same = (old == null && rects.Count == 0) ||
                    (old != null && old.SequenceEqual(rects));
        if (same) return;
        var copy = new Dictionary<int, List<NRect>>(Detected);
        if (rects.Count == 0) copy.Remove(screen); else copy[screen] = rects;
        Detected = copy;
        Notify();
    }

    public void SetOcrMissing(bool missing)
    {
        if (OcrMissing == missing) return;
        OcrMissing = missing;
        Notify();
    }
}
