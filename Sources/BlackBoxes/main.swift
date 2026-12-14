import AppKit

// Entry point. Black Boxes is a regular Dock app (so it can be found again),
// whose control panel is a window that only shows while the app is active.

final class AppDelegate: NSObject, NSApplicationDelegate {
    let state = AppState()
    var overlay: OverlayController?
    var panel: PanelController?
    var monitor: ContextMonitor?
    var scanner: KeywordScanner?

    func applicationDidFinishLaunching(_ notification: Notification) {
        installMenu()
        overlay = OverlayController(state: state)
        panel = PanelController(state: state)
        monitor = ContextMonitor(state: state)
        scanner = KeywordScanner(state: state)
    }

    /// Minimal menu so that Cmd+Q works.
    private func installMenu() {
        let mainMenu = NSMenu()
        let appItem = NSMenuItem()
        mainMenu.addItem(appItem)
        let appMenu = NSMenu()
        appMenu.addItem(withTitle: L.t("menu.quit"),
                        action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q")
        appItem.submenu = appMenu
        NSApp.mainMenu = mainMenu
    }

    /// Click on the Dock icon -> bring the panel back.
    func applicationShouldHandleReopen(_ sender: NSApplication, hasVisibleWindows flag: Bool) -> Bool {
        state.collapsed = false
        panel?.bringToFront()
        return true
    }
}

let app = NSApplication.shared
app.setActivationPolicy(.regular)
let delegate = AppDelegate()
app.delegate = delegate
app.run()
