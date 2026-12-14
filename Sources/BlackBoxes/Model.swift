import Foundation
import CoreGraphics

enum AppInfo {
    static let name = "Black Boxes"
    static let version = "0.1.0"
    static let repository = "https://github.com/NikosTzivas/black-boxes"
}

/// A box in normalized coordinates (0...1), origin = top-left of the screen.
/// Normalized values make a template independent of the screen resolution.
struct Box: Codable, Identifiable, Equatable {
    var id = UUID()
    var x: Double
    var y: Double
    var w: Double
    var h: Double
}

/// Boxes per screen. Key = screen index as string ("0", "1", ...).
typealias Layout = [String: [Box]]

/// Where a template is active. nil / empty = "anywhere".
struct Scope: Codable, Equatable {
    var bundleID: String? = nil
    var appName: String? = nil
    var titleContains: String? = nil     // window / tab title must contain this
    var spaceID: Int? = nil              // macOS desktop (Space) id
    var spaceScreen: Int = 0             // which screen that Space belongs to
}

struct Template: Codable, Identifiable, Equatable {
    var id = UUID()
    var name: String
    var layout: Layout = [:]
    var keywordsText: String = ""
    var scope = Scope()
    var enabled = true

    /// Keywords parsed from the comma / semicolon / newline separated text.
    var keywords: [String] {
        keywordsText
            .split(whereSeparator: { ",;\n".contains($0) })
            .map { $0.trimmingCharacters(in: .whitespaces) }
            .filter { $0.count >= 2 }
    }
}

/// What is written to disk.
struct Saved: Codable {
    var templates: [Template] = []
    var selectedID: UUID? = nil
}

/// The app / tab the user is working in (never our own app).
struct AppContext: Equatable {
    var bundleID = ""
    var appName = ""
    var title: String? = nil
}
