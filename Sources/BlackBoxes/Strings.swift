import Foundation

/// Tiny localization layer: English (default) and Greek, chosen from the system language.
/// To add a language: add a dictionary below and extend `table`.
enum L {
    private static let language = (Locale.preferredLanguages.first ?? "en").lowercased()

    private static var table: [String: String] {
        language.hasPrefix("el") ? el : en
    }

    static func t(_ key: String, _ args: CVarArg...) -> String {
        let format = table[key] ?? en[key] ?? key
        return args.isEmpty ? format : String(format: format, arguments: args)
    }

    // MARK: English

    private static let en: [String: String] = [
        "status.editing": "Editing",
        "status.active": "Active",
        "status.hidden": "Hidden",
        "count.label": "boxes now",
        "now.line": "Now: %@ · “%@”",

        "btn.edit": "Edit boxes",
        "btn.done": "Done editing",
        "btn.hide": "Hide",
        "btn.show": "Show",
        "btn.clear": "Clear boxes",
        "btn.new": "New",
        "btn.quit": "Quit",
        "btn.recapture": "Re-capture app / tab / desktop",

        "section.templates": "Templates",
        "section.settings": "Settings",
        "section.permissions": "Permissions",
        "empty.templates": "No templates yet. Press New to create one for the app you are using.",

        "field.name": "Name",
        "toggle.app": "Only in app: %@",
        "label.title": "Only when the tab title contains:",
        "ph.title": "(empty = any tab)",
        "toggle.space": "Only on this desktop",
        "label.keywords": "Keywords (comma-separated). Hidden from the keyword to the end of the line:",
        "ph.keywords": "key, password, token",

        "perm.ax": "Accessibility",
        "perm.ax.detail": "Lets Black Boxes read the active app and tab title.",
        "perm.screen": "Screen Recording",
        "perm.screen.detail": "Needed to find keywords on the screen.",
        "perm.grant": "Grant",

        "scope.anyapp": "any app",
        "scope.desktop": "desktop",
        "scope.words": "%d keywords",
        "why.disabled": "switched off",
        "why.app": "other app (now: %@)",
        "why.tab": "other tab (now: “%@”)",
        "why.space": "other desktop",

        "edit.hint": "Editing “%@” · drag to draw · Delete removes · Esc finishes",
        "template.default": "Template %d",
        "alert.title": "Template name",
        "alert.info": "It will apply to the current app, tab and desktop.",
        "alert.create": "Create",
        "alert.cancel": "Cancel",
        "menu.quit": "Quit Black Boxes"
    ]

    // MARK: Ελληνικά

    private static let el: [String: String] = [
        "status.editing": "Επεξεργασία",
        "status.active": "Ενεργό",
        "status.hidden": "Κρυφό",
        "count.label": "κουτιά τώρα",
        "now.line": "Τώρα: %@ · «%@»",

        "btn.edit": "Επεξεργασία κουτιών",
        "btn.done": "Τέλος επεξεργασίας",
        "btn.hide": "Απόκρυψη",
        "btn.show": "Εμφάνιση",
        "btn.clear": "Καθαρισμός",
        "btn.new": "Νέο",
        "btn.quit": "Έξοδος",
        "btn.recapture": "Ξαναπιάσε εφαρμογή / καρτέλα / desktop",

        "section.templates": "Templates",
        "section.settings": "Ρυθμίσεις",
        "section.permissions": "Άδειες",
        "empty.templates": "Κανένα template ακόμα. Πάτα Νέο για να φτιάξεις ένα για την εφαρμογή που χρησιμοποιείς.",

        "field.name": "Όνομα",
        "toggle.app": "Μόνο στην εφαρμογή: %@",
        "label.title": "Μόνο όταν ο τίτλος καρτέλας περιέχει:",
        "ph.title": "(κενό = όλες οι καρτέλες)",
        "toggle.space": "Μόνο σε αυτό το desktop",
        "label.keywords": "Λέξεις κλειδιά (με κόμμα). Κρύβονται από τη λέξη μέχρι το τέλος της γραμμής:",
        "ph.keywords": "key, password, token",

        "perm.ax": "Accessibility",
        "perm.ax.detail": "Επιτρέπει να διαβάζεται η ενεργή εφαρμογή και ο τίτλος καρτέλας.",
        "perm.screen": "Screen Recording",
        "perm.screen.detail": "Χρειάζεται για να βρίσκονται λέξεις κλειδιά στην οθόνη.",
        "perm.grant": "Άδεια",

        "scope.anyapp": "κάθε εφαρμογή",
        "scope.desktop": "desktop",
        "scope.words": "%d λέξεις",
        "why.disabled": "κλειστό",
        "why.app": "άλλη εφαρμογή (τώρα: %@)",
        "why.tab": "άλλη καρτέλα (τώρα: «%@»)",
        "why.space": "άλλο desktop",

        "edit.hint": "Επεξεργασία «%@» · σύρε για νέο κουτί · Delete = διαγραφή · Esc = τέλος",
        "template.default": "Template %d",
        "alert.title": "Όνομα template",
        "alert.info": "Θα ισχύει για την τρέχουσα εφαρμογή / καρτέλα / desktop.",
        "alert.create": "Δημιουργία",
        "alert.cancel": "Άκυρο",
        "menu.quit": "Έξοδος από το Black Boxes"
    ]
}
