import AppKit
import Combine

// MARK: - One transparent view per screen. Draws the boxes and handles editing.

final class BoxesView: NSView {
    let screenIndex: Int
    let state: AppState

    private var selectedBoxID: UUID?
    private var draftRect: CGRect?

    private enum Drag {
        case none
        case draw(start: CGPoint)
        case move(id: UUID, offset: CGSize)
        case resize(id: UUID, anchor: CGPoint)
    }
    private var drag: Drag = .none

    init(frame: NSRect, screenIndex: Int, state: AppState) {
        self.screenIndex = screenIndex
        self.state = state
        super.init(frame: frame)
        autoresizingMask = [.width, .height]
    }

    required init?(coder: NSCoder) { fatalError("not used") }

    override var isFlipped: Bool { true }              // top-left origin
    override var acceptsFirstResponder: Bool { true }
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }

    // MARK: geometry helpers

    private func rect(of b: Box) -> CGRect {
        CGRect(x: b.x * bounds.width, y: b.y * bounds.height,
               width: b.w * bounds.width, height: b.h * bounds.height)
    }

    private func pixelRect(_ n: CGRect) -> CGRect {
        CGRect(x: n.minX * bounds.width, y: n.minY * bounds.height,
               width: n.width * bounds.width, height: n.height * bounds.height)
    }

    private func normalized(_ r: CGRect, id: UUID = UUID()) -> Box {
        Box(id: id,
            x: Double(r.minX / bounds.width), y: Double(r.minY / bounds.height),
            w: Double(r.width / bounds.width), h: Double(r.height / bounds.height))
    }

    private func resizeAnchor(at p: CGPoint, in r: CGRect) -> CGPoint? {
        let corners = [CGPoint(x: r.minX, y: r.minY), CGPoint(x: r.maxX, y: r.minY),
                       CGPoint(x: r.minX, y: r.maxY), CGPoint(x: r.maxX, y: r.maxY)]
        let opposite = [corners[3], corners[2], corners[1], corners[0]]
        for (i, c) in corners.enumerated() where hypot(p.x - c.x, p.y - c.y) <= 14 {
            return opposite[i]
        }
        return nil
    }

    private func replace(_ id: UUID, with r: CGRect) {
        var boxes = state.editableBoxes(for: screenIndex)
        guard let i = boxes.firstIndex(where: { $0.id == id }) else { return }
        boxes[i] = normalized(r, id: id)
        state.setEditableBoxes(boxes, for: screenIndex)
    }

    // MARK: drawing

    override func draw(_ dirtyRect: NSRect) {
        let accent = NSColor(red: 0.92, green: 0.36, blue: 0.60, alpha: 1)

        if state.editing {
            // faint tint: whole screen is clickable + visual "edit mode" cue
            NSColor.black.withAlphaComponent(0.12).setFill()
            bounds.fill()

            for r in state.detected[String(screenIndex)] ?? [] {
                NSColor.black.withAlphaComponent(0.5).setFill()
                NSBezierPath(roundedRect: pixelRect(r), xRadius: 3, yRadius: 3).fill()
            }

            for b in state.editableBoxes(for: screenIndex) {
                let r = rect(of: b)
                let path = NSBezierPath(roundedRect: r, xRadius: 6, yRadius: 6)
                NSColor.black.withAlphaComponent(0.6).setFill()
                path.fill()
                let isSelected = (b.id == selectedBoxID)
                (isSelected ? accent : NSColor.white.withAlphaComponent(0.8)).setStroke()
                path.lineWidth = 2
                path.stroke()

                if isSelected {
                    for c in [CGPoint(x: r.minX, y: r.minY), CGPoint(x: r.maxX, y: r.minY),
                              CGPoint(x: r.minX, y: r.maxY), CGPoint(x: r.maxX, y: r.maxY)] {
                        let h = NSBezierPath(ovalIn: CGRect(x: c.x - 6, y: c.y - 6, width: 12, height: 12))
                        NSColor.white.setFill(); h.fill()
                        accent.setStroke(); h.lineWidth = 2; h.stroke()
                    }
                }
            }

            if let d = draftRect {
                let path = NSBezierPath(roundedRect: d, xRadius: 6, yRadius: 6)
                NSColor.black.withAlphaComponent(0.5).setFill(); path.fill()
                accent.setStroke(); path.lineWidth = 2; path.stroke()
            }

            drawHint()
        } else if state.boxesVisible {
            NSColor.black.setFill()
            for b in state.visibleBoxes(for: screenIndex) {
                NSBezierPath(roundedRect: rect(of: b), xRadius: 4, yRadius: 4).fill()
            }
            for r in state.detected[String(screenIndex)] ?? [] {
                NSBezierPath(roundedRect: pixelRect(r), xRadius: 3, yRadius: 3).fill()
            }
        }
    }

    private func drawHint() {
        let text = L.t("edit.hint", state.selected?.name ?? "")
        let attrs: [NSAttributedString.Key: Any] = [
            .font: NSFont.systemFont(ofSize: 13, weight: .semibold),
            .foregroundColor: NSColor.white
        ]
        let size = (text as NSString).size(withAttributes: attrs)
        let pill = CGRect(x: bounds.midX - size.width / 2 - 16, y: 40,
                          width: size.width + 32, height: size.height + 14)
        NSColor(red: 0.92, green: 0.36, blue: 0.60, alpha: 0.95).setFill()
        NSBezierPath(roundedRect: pill, xRadius: pill.height / 2, yRadius: pill.height / 2).fill()
        (text as NSString).draw(at: CGPoint(x: pill.minX + 16, y: pill.minY + 7), withAttributes: attrs)
    }

    // MARK: mouse + keyboard (only used in edit mode)

    override func mouseDown(with event: NSEvent) {
        guard state.editing else { return }
        window?.makeFirstResponder(self)
        let p = convert(event.locationInWindow, from: nil)
        let boxes = state.editableBoxes(for: screenIndex)

        if let id = selectedBoxID, let b = boxes.first(where: { $0.id == id }),
           let anchor = resizeAnchor(at: p, in: rect(of: b)) {
            drag = .resize(id: id, anchor: anchor)
            return
        }
        if let b = boxes.last(where: { rect(of: $0).contains(p) }) {
            selectedBoxID = b.id
            let r = rect(of: b)
            drag = .move(id: b.id, offset: CGSize(width: p.x - r.minX, height: p.y - r.minY))
            needsDisplay = true
            return
        }
        selectedBoxID = nil
        drag = .draw(start: p)
        draftRect = CGRect(origin: p, size: .zero)
        needsDisplay = true
    }

    override func mouseDragged(with event: NSEvent) {
        guard state.editing else { return }
        let p = convert(event.locationInWindow, from: nil)

        switch drag {
        case .none:
            break
        case .draw(let start):
            draftRect = CGRect(x: min(start.x, p.x), y: min(start.y, p.y),
                               width: abs(p.x - start.x), height: abs(p.y - start.y))
                .intersection(bounds)
            needsDisplay = true
        case .move(let id, let offset):
            guard let b = state.editableBoxes(for: screenIndex).first(where: { $0.id == id }) else { return }
            var r = rect(of: b)
            r.origin.x = max(0, min(bounds.width - r.width, p.x - offset.width))
            r.origin.y = max(0, min(bounds.height - r.height, p.y - offset.height))
            replace(id, with: r)
        case .resize(let id, let anchor):
            let r = CGRect(x: min(anchor.x, p.x), y: min(anchor.y, p.y),
                           width: abs(p.x - anchor.x), height: abs(p.y - anchor.y))
                .intersection(bounds)
            if r.width >= 10 && r.height >= 10 { replace(id, with: r) }
        }
    }

    override func mouseUp(with event: NSEvent) {
        guard state.editing else { return }
        if case .draw = drag, let d = draftRect, d.width >= 10, d.height >= 10 {
            var boxes = state.editableBoxes(for: screenIndex)
            let nb = normalized(d)
            boxes.append(nb)
            state.setEditableBoxes(boxes, for: screenIndex)
            selectedBoxID = nb.id
        }
        draftRect = nil
        drag = .none
        needsDisplay = true
        state.persist()
    }

    override func keyDown(with event: NSEvent) {
        guard state.editing else { super.keyDown(with: event); return }
        switch event.keyCode {
        case 53:            // Esc
            selectedBoxID = nil
            state.editing = false
            state.persist()
        case 51, 117:       // Delete / Forward delete
            if let id = selectedBoxID {
                var boxes = state.editableBoxes(for: screenIndex)
                boxes.removeAll { $0.id == id }
                state.setEditableBoxes(boxes, for: screenIndex)
                selectedBoxID = nil
                state.persist()
            }
        default:
            super.keyDown(with: event)
        }
    }
}

// MARK: - The borderless, click-through window that hosts a BoxesView

final class OverlayWindow: NSWindow {
    let boxesView: BoxesView

    init(screen: NSScreen, index: Int, state: AppState) {
        boxesView = BoxesView(frame: NSRect(origin: .zero, size: screen.frame.size),
                              screenIndex: index, state: state)
        super.init(contentRect: screen.frame, styleMask: .borderless,
                   backing: .buffered, defer: false)
        isOpaque = false
        backgroundColor = .clear
        hasShadow = false
        isReleasedWhenClosed = false
        level = .screenSaver                       // above menu bar + full-screen apps
        collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary, .ignoresCycle]
        ignoresMouseEvents = true                  // locked mode = click-through
        contentView = boxesView
        setFrame(screen.frame, display: true)
    }

    override var canBecomeKey: Bool { true }       // needed for keyboard (Esc / Delete)
    override var canBecomeMain: Bool { false }
}

// MARK: - Keeps one OverlayWindow per screen in sync with the state

final class OverlayController {
    private let state: AppState
    private var windows: [OverlayWindow] = []
    private var bag = Set<AnyCancellable>()
    private var wasEditing = false

    init(state: AppState) {
        self.state = state
        rebuild()

        // objectWillChange fires BEFORE the change -> refresh on the next run-loop tick
        state.objectWillChange
            .sink { [weak self] _ in DispatchQueue.main.async { self?.refresh() } }
            .store(in: &bag)

        NotificationCenter.default.addObserver(
            forName: NSApplication.didChangeScreenParametersNotification,
            object: nil, queue: .main) { [weak self] _ in self?.rebuild() }
    }

    private func rebuild() {
        windows.forEach { $0.orderOut(nil) }
        windows = NSScreen.screens.enumerated().map {
            OverlayWindow(screen: $1, index: $0, state: state)
        }
        windows.forEach { $0.orderFrontRegardless() }
        refresh()
    }

    private func refresh() {
        for w in windows {
            w.ignoresMouseEvents = !state.editing
            w.boxesView.needsDisplay = true
        }
        if state.editing && !wasEditing {
            let mouse = NSEvent.mouseLocation
            let target = windows.first(where: { $0.frame.contains(mouse) }) ?? windows.first
            NSApp.activate(ignoringOtherApps: true)
            target?.makeKeyAndOrderFront(nil)
            target?.makeFirstResponder(target?.boxesView)
        }
        wasEditing = state.editing
    }
}
