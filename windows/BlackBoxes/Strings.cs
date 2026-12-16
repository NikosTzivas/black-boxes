using System.Collections.Generic;
using System.Globalization;

namespace BlackBoxes;

/// <summary>
/// Tiny localization layer: English (default) and Greek, chosen from the Windows display language.
/// To add a language: add a dictionary and extend <see cref="Pick"/>.
/// </summary>
internal static class L
{
    private static readonly bool Greek =
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "el";

    private static Dictionary<string, string> Pick() => Greek ? El : En;

    public static string T(string key, params object[] args)
    {
        string? format;
        if (!Pick().TryGetValue(key, out format) && !En.TryGetValue(key, out format))
            format = key;
        return args.Length == 0 ? format! : string.Format(format!, args);
    }

    private static readonly Dictionary<string, string> En = new()
    {
        ["status.editing"] = "Editing",
        ["status.active"] = "Active",
        ["status.hidden"] = "Hidden",
        ["count.label"] = "boxes now",
        ["now.line"] = "Now: {0} · “{1}”",

        ["btn.edit"] = "Edit boxes",
        ["btn.done"] = "Done editing",
        ["btn.hide"] = "Hide",
        ["btn.show"] = "Show",
        ["btn.clear"] = "Clear boxes",
        ["btn.new"] = "New",
        ["btn.quit"] = "Quit",
        ["btn.recapture"] = "Re-capture app / tab / desktop",

        ["section.templates"] = "Templates",
        ["section.settings"] = "Settings",
        ["empty.templates"] = "No templates yet. Press New to create one for the app you are using.",

        ["field.name"] = "Name",
        ["toggle.app"] = "Only in app: {0}",
        ["label.title"] = "Only when the window title contains:",
        ["toggle.space"] = "Only on this virtual desktop",
        ["label.keywords"] = "Keywords (comma-separated). Hidden from the keyword to the end of the line:",
        ["warn.ocr"] = "Windows OCR is not available. Install an OCR language in Settings > Time & language > Language & region.",

        ["scope.anyapp"] = "any app",
        ["scope.desktop"] = "desktop",
        ["scope.words"] = "{0} keywords",
        ["why.disabled"] = "switched off",
        ["why.app"] = "other app (now: {0})",
        ["why.tab"] = "other window (now: “{0}”)",
        ["why.space"] = "other desktop",

        ["edit.hint"] = "Editing “{0}” · drag to draw · Delete removes · Esc finishes",
        ["template.default"] = "Template {0}",
        ["prompt.title"] = "Template name",
        ["prompt.info"] = "It will apply to the current app, window and desktop.",
        ["prompt.create"] = "Create",
        ["prompt.cancel"] = "Cancel",
        ["tray.show"] = "Show Black Boxes",
        ["tray.quit"] = "Quit"
    };

    private static readonly Dictionary<string, string> El = new()
    {
        ["status.editing"] = "Επεξεργασία",
        ["status.active"] = "Ενεργό",
        ["status.hidden"] = "Κρυφό",
        ["count.label"] = "κουτιά τώρα",
        ["now.line"] = "Τώρα: {0} · «{1}»",

        ["btn.edit"] = "Επεξεργασία κουτιών",
        ["btn.done"] = "Τέλος επεξεργασίας",
        ["btn.hide"] = "Απόκρυψη",
        ["btn.show"] = "Εμφάνιση",
        ["btn.clear"] = "Καθαρισμός",
        ["btn.new"] = "Νέο",
        ["btn.quit"] = "Έξοδος",
        ["btn.recapture"] = "Ξαναπιάσε εφαρμογή / παράθυρο / desktop",

        ["section.templates"] = "Templates",
        ["section.settings"] = "Ρυθμίσεις",
        ["empty.templates"] = "Κανένα template ακόμα. Πάτα Νέο για να φτιάξεις ένα για την εφαρμογή που χρησιμοποιείς.",

        ["field.name"] = "Όνομα",
        ["toggle.app"] = "Μόνο στην εφαρμογή: {0}",
        ["label.title"] = "Μόνο όταν ο τίτλος παραθύρου περιέχει:",
        ["toggle.space"] = "Μόνο σε αυτό το εικονικό desktop",
        ["label.keywords"] = "Λέξεις κλειδιά (με κόμμα). Κρύβονται από τη λέξη μέχρι το τέλος της γραμμής:",
        ["warn.ocr"] = "Το OCR των Windows δεν είναι διαθέσιμο. Εγκατέστησε γλώσσα OCR στις Ρυθμίσεις > Ώρα και γλώσσα > Γλώσσα και περιοχή.",

        ["scope.anyapp"] = "κάθε εφαρμογή",
        ["scope.desktop"] = "desktop",
        ["scope.words"] = "{0} λέξεις",
        ["why.disabled"] = "κλειστό",
        ["why.app"] = "άλλη εφαρμογή (τώρα: {0})",
        ["why.tab"] = "άλλο παράθυρο (τώρα: «{0}»)",
        ["why.space"] = "άλλο desktop",

        ["edit.hint"] = "Επεξεργασία «{0}» · σύρε για νέο κουτί · Delete = διαγραφή · Esc = τέλος",
        ["template.default"] = "Template {0}",
        ["prompt.title"] = "Όνομα template",
        ["prompt.info"] = "Θα ισχύει για την τρέχουσα εφαρμογή / παράθυρο / desktop.",
        ["prompt.create"] = "Δημιουργία",
        ["prompt.cancel"] = "Άκυρο",
        ["tray.show"] = "Εμφάνιση του Black Boxes",
        ["tray.quit"] = "Έξοδος"
    };
}
