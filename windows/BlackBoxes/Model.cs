using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace BlackBoxes;

public static class AppInfo
{
    public const string Name = "Black Boxes";
    public const string Version = "0.1.0";
    public const string Repository = "https://github.com/NikosTzivas/black-boxes";
}

/// <summary>A box in normalized coordinates (0..1), origin = top-left of the screen.</summary>
public sealed class Box
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public double X { get; set; }
    public double Y { get; set; }
    public double W { get; set; }
    public double H { get; set; }
}

/// <summary>Where a template is active. Empty fields mean "anywhere".</summary>
public sealed class Scope
{
    public string? ProcessName { get; set; }
    public string? AppName { get; set; }
    public string? TitleContains { get; set; }
    public string? DesktopId { get; set; }
}

public sealed class Template
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    /// <summary>Boxes per screen. Key = screen index as string.</summary>
    public Dictionary<string, List<Box>> Layout { get; set; } = new();
    public string KeywordsText { get; set; } = "";
    public Scope Scope { get; set; } = new();
    public bool Enabled { get; set; } = true;

    [JsonIgnore]
    public IReadOnlyList<string> Keywords =>
        KeywordsText
            .Split(new[] { ',', ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(k => k.Length >= 2)
            .ToList();
}

public sealed class SavedData
{
    public List<Template> Templates { get; set; } = new();
    public Guid? SelectedId { get; set; }
}

/// <summary>The app / window the user is working in (never our own windows).</summary>
public sealed record ForegroundContext(string ProcessName, string AppName, string? Title);

/// <summary>A rectangle in normalized coordinates (0..1, top-left origin).</summary>
public readonly record struct NRect(double X, double Y, double W, double H);
