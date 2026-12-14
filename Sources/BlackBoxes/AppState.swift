import AppKit
import Combine

/// Single source of truth. The SwiftUI panel and the overlay windows both observe it.
final class AppState: ObservableObject {
    // persisted
    @Published var templates: [Template] = []
    @Published var selectedID: UUID? = nil

    // UI state
    @Published var editing = false
    @Published var boxesVisible = true
    @Published var collapsed = false

    // live environment
    @Published var context = AppContext()
    @Published var spaceIDs: [Int] = []
    @Published var detected: [String: [CGRect]] = [:]   // keyword hits (normalized, top-left origin)
    @Published var axTrusted = true
    @Published var screenTrusted = true

    private let fileURL: URL

    init() {
        let base = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
        let dir = base.appendingPathComponent("BlackBoxes", isDirectory: true)
        try? FileManager.default.createDirectory(at: dir, withIntermediateDirectories: true)
        fileURL = dir.appendingPathComponent("data-v2.json")

        if let data = try? Data(contentsOf: fileURL),
           let saved = try? JSONDecoder().decode(Saved.self, from: data) {
            templates = saved.templates
            selectedID = saved.selectedID
        }
    }

    // MARK: lookups

    var selected: Template? { templates.first(where: { $0.id == selectedID }) }
    private var selectedIndex: Int? { templates.firstIndex(where: { $0.id == selectedID }) }

    /// True when at least one enabled template uses keywords (then Screen Recording is needed).
    var usesKeywords: Bool { templates.contains { $0.enabled && !$0.keywords.isEmpty } }

    /// A template is shown only when ALL its conditions match the current context.
    func isActive(_ t: Template) -> Bool {
        guard t.enabled else { return false }
        let s = t.scope
        if let b = s.bundleID, b != context.bundleID { return false }
        // unknown title (no Accessibility permission) -> fail open = show the boxes
        if let f = s.titleContains, !f.isEmpty, let title = context.title,
           !Self.titleMatches(filter: f, title: title) { return false }
        if let sp = s.spaceID, s.spaceScreen < spaceIDs.count {
            let cur = spaceIDs[s.spaceScreen]
            if cur != 0 && cur != sp { return false }
        }
        return true
    }

    // MARK: title matching (ignores unread counters like "(183)")

    /// Removes volatile parts of a tab title: "(183)", "[5]", leading bullets, extra spaces.
    static func cleanTitle(_ s: String) -> String {
        var t = s.replacingOccurrences(of: "\\(\\d+\\+?\\)|\\[\\d+\\+?\\]", with: " ", options: .regularExpression)
        t = t.replacingOccurrences(of: "^[\\s•●·*]+", with: "", options: .regularExpression)
        t = t.replacingOccurrences(of: "\\s+", with: " ", options: .regularExpression)
        return t.trimmingCharacters(in: .whitespaces)
    }

    /// Every segment of the filter ("Chat | #channel | Server") must appear in the title.
    static func titleMatches(filter: String, title: String) -> Bool {
        let f = cleanTitle(filter).lowercased().replacingOccurrences(of: " - ", with: "|")
        let t = cleanTitle(title).lowercased()
        let segments = f.split(whereSeparator: { "|—•".contains($0) })
            .map { $0.trimmingCharacters(in: .whitespaces) }
            .filter { !$0.isEmpty }
        return segments.allSatisfy { t.contains($0) }
    }

    /// Why a template is NOT shown right now (nil = it is shown).
    func mismatchReason(_ t: Template) -> String? {
        guard t.enabled else { return L.t("why.disabled") }
        let s = t.scope
        if let b = s.bundleID, b != context.bundleID {
            return L.t("why.app", context.appName)
        }
        if let f = s.titleContains, !f.isEmpty, let title = context.title,
           !Self.titleMatches(filter: f, title: title) {
            return L.t("why.tab", title)
        }
        if let sp = s.spaceID, s.spaceScreen < spaceIDs.count {
            let cur = spaceIDs[s.spaceScreen]
            if cur != 0 && cur != sp { return L.t("why.space") }
        }
        return nil
    }

    // MARK: boxes

    /// Boxes the user is editing right now (selected template).
    func editableBoxes(for screen: Int) -> [Box] { selected?.layout[String(screen)] ?? [] }

    func setEditableBoxes(_ boxes: [Box], for screen: Int) {
        guard let i = selectedIndex else { return }
        templates[i].layout[String(screen)] = boxes
    }

    /// Boxes that must be shown now (all templates whose scope matches).
    func visibleBoxes(for screen: Int) -> [Box] {
        templates.filter { isActive($0) }.flatMap { $0.layout[String(screen)] ?? [] }
    }

    func activeKeywords() -> [String] {
        guard boxesVisible else { return [] }
        var seen = Set<String>()
        var out: [String] = []
        for t in templates where isActive(t) {
            for k in t.keywords where seen.insert(k.lowercased()).inserted { out.append(k) }
        }
        return out
    }

    var shownCount: Int {
        let b = (0..<max(NSScreen.screens.count, 1)).reduce(0) { $0 + visibleBoxes(for: $1).count }
        return b + detected.values.reduce(0) { $0 + $1.count }
    }

    // MARK: mutations

    func persist() {
        let saved = Saved(templates: templates, selectedID: selectedID)
        let encoder = JSONEncoder()
        encoder.outputFormatting = [.prettyPrinted]
        if let data = try? encoder.encode(saved) {
            try? data.write(to: fileURL, options: .atomic)
        }
    }

    func mutate(_ id: UUID, _ change: (inout Template) -> Void) {
        guard let i = templates.firstIndex(where: { $0.id == id }) else { return }
        change(&templates[i])
        persist()
    }

    func captureScope() -> Scope {
        var s = Scope()
        if !context.bundleID.isEmpty {
            s.bundleID = context.bundleID
            s.appName = context.appName
        }
        if let title = context.title {
            let clean = Self.cleanTitle(title)
            if !clean.isEmpty { s.titleContains = clean }
        }
        let idx = screenIndexUnderMouse()
        if idx < spaceIDs.count, spaceIDs[idx] != 0 {
            s.spaceID = spaceIDs[idx]
            s.spaceScreen = idx
        }
        return s
    }

    func newTemplate(name: String) {
        var t = Template(name: name)
        t.scope = captureScope()
        templates.append(t)
        selectedID = t.id
        persist()
    }

    func recapture(_ id: UUID) {
        let s = captureScope()
        mutate(id) { $0.scope = s }
    }

    func startEditing() {
        if selected == nil { newTemplate(name: L.t("template.default", templates.count + 1)) }
        editing = true
    }

    func clearSelectedBoxes() {
        guard let i = selectedIndex else { return }
        templates[i].layout = [:]
        persist()
    }

    func delete(_ t: Template) {
        templates.removeAll { $0.id == t.id }
        if selectedID == t.id { selectedID = nil; editing = false }
        persist()
    }

    func setDetected(_ rects: [CGRect], for screen: Int) {
        let key = String(screen)
        if (detected[key] ?? []) == rects { return }
        detected[key] = rects.isEmpty ? nil : rects
    }
}
