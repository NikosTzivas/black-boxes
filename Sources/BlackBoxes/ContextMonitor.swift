import AppKit
import ApplicationServices

// MARK: - Which app / tab / desktop am I in?

/// Title of the focused window of an app (for browsers = the active tab title).
/// Needs the Accessibility permission.
func focusedWindowTitle(pid: pid_t) -> String? {
    let app = AXUIElementCreateApplication(pid)
    AXUIElementSetMessagingTimeout(app, 0.25)       // never hang on a frozen app
    var win: CFTypeRef?
    guard AXUIElementCopyAttributeValue(app, kAXFocusedWindowAttribute as CFString, &win) == .success,
          let w = win else { return nil }
    var title: CFTypeRef?
    guard AXUIElementCopyAttributeValue(w as! AXUIElement, kAXTitleAttribute as CFString, &title) == .success
    else { return nil }
    return title as? String
}

/// Polls the frontmost app, its window title and the current desktops ~8x per second
/// and publishes changes into the AppState.
final class ContextMonitor {
    private let state: AppState
    private var timer: Timer?
    private let titleQueue = DispatchQueue(label: "blackboxes.title", qos: .userInteractive)
    private var titleBusy = false
    private var tickCount = 0

    init(state: AppState) {
        self.state = state
        // ask for Accessibility once at launch (needed to read the window / tab title)
        _ = AXIsProcessTrustedWithOptions(["AXTrustedCheckOptionPrompt": true] as CFDictionary)

        let t = Timer(timeInterval: 0.12, repeats: true) { [weak self] _ in self?.tick() }
        RunLoop.main.add(t, forMode: .common)     // keeps firing while menus / swipes are active
        timer = t

        let nc = NSWorkspace.shared.notificationCenter
        nc.addObserver(forName: NSWorkspace.didActivateApplicationNotification, object: nil, queue: .main) { [weak self] _ in self?.tick() }
        nc.addObserver(forName: NSWorkspace.activeSpaceDidChangeNotification, object: nil, queue: .main) { [weak self] _ in self?.tick() }
        tick()
    }

    private func tick() {
        tickCount += 1

        let trusted = AXIsProcessTrusted()
        if state.axTrusted != trusted { state.axTrusted = trusted }
        if tickCount % 16 == 1 {                     // cheap, but no need to ask 8x per second
            let screen = CGPreflightScreenCaptureAccess()
            if state.screenTrusted != screen { state.screenTrusted = screen }
        }

        var changed = false
        var fetchPID: pid_t? = nil
        // when WE are frontmost (edit mode, dialogs) keep the last real context
        if let app = NSWorkspace.shared.frontmostApplication, app.processIdentifier != getpid() {
            let bid = app.bundleIdentifier ?? ""
            let sameApp = (bid == state.context.bundleID)
            let ctx = AppContext(bundleID: bid,
                                 appName: app.localizedName ?? "",
                                 title: (trusted && sameApp) ? state.context.title : nil)
            if ctx != state.context { state.context = ctx; changed = true }
            if trusted { fetchPID = app.processIdentifier }
        }
        let spaces = NSScreen.screens.map { currentSpaceID(for: $0) }
        if spaces != state.spaceIDs { state.spaceIDs = spaces; changed = true }

        // stale keyword hits must not follow the user to another tab / desktop
        if changed && !state.detected.isEmpty { state.detected = [:] }

        if let pid = fetchPID { fetchTitle(pid: pid, bundleID: state.context.bundleID) }
    }

    /// Reading the tab title can be slow -> do it off the main thread.
    private func fetchTitle(pid: pid_t, bundleID: String) {
        guard !titleBusy else { return }
        titleBusy = true
        titleQueue.async { [weak self] in
            let title = focusedWindowTitle(pid: pid)
            DispatchQueue.main.async {
                guard let self = self else { return }
                self.titleBusy = false
                // a failed read (modal dialog open, app busy) keeps the last known title
                if let title = title, self.state.context.bundleID == bundleID,
                   self.state.context.title != title {
                    self.state.context.title = title
                    if !self.state.detected.isEmpty { self.state.detected = [:] }
                }
            }
        }
    }
}
