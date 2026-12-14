import AppKit
import SwiftUI
import Combine

// MARK: - The control panel window (hosts the SwiftUI PanelView)

final class FloatingPanel: NSPanel {
    init(rect: NSRect) {
        // a normal (activating) window of THIS app: visible only while the app is active
        super.init(contentRect: rect,
                   styleMask: [.borderless],
                   backing: .buffered, defer: false)
        isFloatingPanel = true
        level = NSWindow.Level(rawValue: NSWindow.Level.screenSaver.rawValue + 1) // above the black boxes
        backgroundColor = .clear
        isOpaque = false
        hasShadow = false                      // SwiftUI draws its own shadow
        isMovableByWindowBackground = true
        hidesOnDeactivate = true               // hides when you click into another app
        isReleasedWhenClosed = false
        collectionBehavior = [.moveToActiveSpace, .fullScreenAuxiliary]   // follows you to the current desktop
    }
    override var canBecomeKey: Bool { true }
}

/// Lets the user drag the panel by clicking its background.
final class DragHostingView<Content: View>: NSHostingView<Content> {
    override var mouseDownCanMoveWindow: Bool { true }
}

final class PanelController {
    static let collapsedSize = NSSize(width: 250, height: 64)
    static var expandedSize: NSSize {
        let h = NSScreen.main?.visibleFrame.height ?? 800
        return NSSize(width: 340, height: min(720, h - 30))
    }

    private let panel: FloatingPanel
    private var bag = Set<AnyCancellable>()

    init(state: AppState) {
        let size = state.collapsed ? Self.collapsedSize : Self.expandedSize
        let vf = NSScreen.main?.visibleFrame ?? NSRect(x: 0, y: 0, width: 1440, height: 900)
        let origin = CGPoint(x: vf.maxX - size.width - 6, y: vf.minY + 6)   // bottom-right
        panel = FloatingPanel(rect: NSRect(origin: origin, size: size))

        let host = DragHostingView(rootView: PanelView(state: state))
        if #available(macOS 13.0, *) { host.sizingOptions = [] }   // we control the size
        host.frame = NSRect(origin: .zero, size: size)
        panel.contentView = host
        panel.orderFrontRegardless()

        state.$collapsed
            .dropFirst()
            .receive(on: DispatchQueue.main)
            .sink { [weak self] c in self?.resize(collapsed: c) }
            .store(in: &bag)
    }

    func bringToFront() {
        NSApp.activate(ignoringOtherApps: true)
        panel.orderFrontRegardless()
    }

    /// Keeps the right edge fixed and the edge nearest to the screen border fixed.
    private func resize(collapsed: Bool) {
        let size = collapsed ? Self.collapsedSize : Self.expandedSize
        let old = panel.frame
        let screen = (panel.screen ?? NSScreen.main)?.visibleFrame ?? old
        var f = NSRect(origin: .zero, size: size)
        f.origin.x = old.maxX - size.width
        f.origin.y = old.midY < screen.midY ? old.minY : old.maxY - size.height
        panel.setFrame(f, display: true, animate: true)
    }
}
