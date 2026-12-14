import AppKit
import ApplicationServices

// MARK: - Desktop (Space) detection
//
// macOS has NO public API that tells which desktop (Space) is showing.
// These two functions are private CoreGraphics symbols that many window managers
// (Amethyst, yabai, ...) rely on. They can break in a future macOS release.
// When they fail, `currentSpaceID` returns 0 and Black Boxes treats the desktop
// as "unknown" (templates are then NOT restricted by desktop).

@_silgen_name("CGSMainConnectionID")
func CGSMainConnectionID() -> Int32

@_silgen_name("CGSManagedDisplayGetCurrentSpace")
func CGSManagedDisplayGetCurrentSpace(_ connection: Int32, _ displayUUID: CFString) -> Int

extension NSScreen {
    var displayID: CGDirectDisplayID {
        (deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")] as? NSNumber)?.uint32Value ?? 0
    }
}

/// Current Space (desktop) id of a screen. 0 = unknown.
func currentSpaceID(for screen: NSScreen) -> Int {
    guard let uuid = CGDisplayCreateUUIDFromDisplayID(screen.displayID)?.takeRetainedValue(),
          let str = CFUUIDCreateString(nil, uuid) else { return 0 }
    return CGSManagedDisplayGetCurrentSpace(CGSMainConnectionID(), str)
}

func screenIndexUnderMouse() -> Int {
    let m = NSEvent.mouseLocation
    return NSScreen.screens.firstIndex(where: { NSMouseInRect(m, $0.frame, false) }) ?? 0
}
