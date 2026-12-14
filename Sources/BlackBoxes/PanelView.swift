import SwiftUI
import AppKit

// MARK: - Design tokens

enum Theme {
    static let pink1 = Color(red: 0.95, green: 0.56, blue: 0.73)
    static let pink2 = Color(red: 0.92, green: 0.36, blue: 0.60)
    static let accentText = Color(red: 0.75, green: 0.25, blue: 0.50)
    static let border = Color(red: 0.93, green: 0.80, blue: 0.85)
    static let surface = Color(red: 1.0, green: 0.975, blue: 0.985)
    static let ink = Color(red: 0.17, green: 0.10, blue: 0.14)
    static let muted = Color(red: 0.47, green: 0.40, blue: 0.44)
    static let danger = Color(red: 0.75, green: 0.20, blue: 0.20)
    static let warning = Color(red: 0.85, green: 0.45, blue: 0.05)

    static var gradient: LinearGradient {
        LinearGradient(colors: [pink1, pink2], startPoint: .topLeading, endPoint: .bottomTrailing)
    }
}

// MARK: - Small building blocks

struct PillButtonStyle: ButtonStyle {
    var prominent = false
    var danger = false

    func makeBody(configuration: Configuration) -> some View {
        configuration.label
            .font(.system(size: 13, weight: .semibold))
            .foregroundColor(prominent ? Color.white : (danger ? Theme.danger : Theme.accentText))
            .frame(maxWidth: .infinity)
            .padding(.vertical, 9)
            .background(
                ZStack {
                    if prominent { Theme.gradient } else { Color.white }
                }
                .clipShape(RoundedRectangle(cornerRadius: 12))
            )
            .overlay(RoundedRectangle(cornerRadius: 12).stroke(Theme.border, lineWidth: 1))
            .shadow(color: Color.black.opacity(prominent ? 0.12 : 0.04), radius: 3, x: 0, y: 1)
            .opacity(configuration.isPressed ? 0.7 : 1)
    }
}

/// Text + SF Symbol, used inside buttons.
struct IconLabel: View {
    let text: String
    let symbol: String
    var body: some View {
        HStack(spacing: 6) {
            Image(systemName: symbol).font(.system(size: 12, weight: .semibold))
            Text(text)
        }
    }
}

struct SectionTitle: View {
    let text: String
    var body: some View {
        Text(text.uppercased())
            .font(.system(size: 10, weight: .bold))
            .tracking(0.8)
            .foregroundColor(Theme.muted)
    }
}

struct LogoTitle: View {
    var body: some View {
        HStack(spacing: 6) {
            if let img = NSApp.applicationIconImage {
                Image(nsImage: img).resizable().frame(width: 34, height: 34)
            }
            Text(AppInfo.name)
        }
    }
}

/// Asks for a template name. Raised above the overlay windows so it is never hidden.
func promptForName(default def: String) -> String? {
    NSApp.activate(ignoringOtherApps: true)
    let alert = NSAlert()
    alert.messageText = L.t("alert.title")
    alert.informativeText = L.t("alert.info")
    let field = NSTextField(frame: NSRect(x: 0, y: 0, width: 240, height: 24))
    field.stringValue = def
    alert.accessoryView = field
    alert.addButton(withTitle: L.t("alert.create"))
    alert.addButton(withTitle: L.t("alert.cancel"))
    alert.window.initialFirstResponder = field
    alert.window.level = NSWindow.Level(rawValue: NSWindow.Level.screenSaver.rawValue + 2)
    guard alert.runModal() == .alertFirstButtonReturn else { return nil }
    let name = field.stringValue.trimmingCharacters(in: .whitespaces)
    return name.isEmpty ? nil : name
}

// MARK: - The panel

struct PanelView: View {
    @ObservedObject var state: AppState

    var body: some View {
        Group {
            if state.collapsed { collapsedBar } else { expandedCard }
        }
        .padding(10)
        .environment(\.colorScheme, .light)
    }

    // MARK: bindings

    private func current(_ t: Template) -> Template {
        state.templates.first(where: { $0.id == t.id }) ?? t
    }

    private func binding<V>(_ t: Template, _ kp: WritableKeyPath<Template, V>) -> Binding<V> {
        Binding(
            get: { current(t)[keyPath: kp] },
            set: { v in state.mutate(t.id) { $0[keyPath: kp] = v } }
        )
    }

    private func appToggle(_ t: Template) -> Binding<Bool> {
        Binding(
            get: { current(t).scope.bundleID != nil },
            set: { on in
                let ctx = state.context
                state.mutate(t.id) { tt in
                    if on, !ctx.bundleID.isEmpty {
                        tt.scope.bundleID = ctx.bundleID
                        tt.scope.appName = ctx.appName
                    } else {
                        tt.scope.bundleID = nil
                        tt.scope.appName = nil
                    }
                }
            })
    }

    private func titleBinding(_ t: Template) -> Binding<String> {
        Binding(
            get: { current(t).scope.titleContains ?? "" },
            set: { v in state.mutate(t.id) { $0.scope.titleContains = v.isEmpty ? nil : v } })
    }

    private func spaceToggle(_ t: Template) -> Binding<Bool> {
        Binding(
            get: { current(t).scope.spaceID != nil },
            set: { on in
                let idx = screenIndexUnderMouse()
                let ids = state.spaceIDs
                state.mutate(t.id) { tt in
                    if on, idx < ids.count, ids[idx] != 0 {
                        tt.scope.spaceID = ids[idx]
                        tt.scope.spaceScreen = idx
                    } else {
                        tt.scope.spaceID = nil
                    }
                }
            })
    }

    // MARK: collapsed pill

    private var collapsedBar: some View {
        HStack(spacing: 8) {
            LogoTitle()
                .font(.system(size: 15, weight: .bold))
                .foregroundColor(.white)
            Spacer(minLength: 0)
            Button { state.collapsed = false } label: {
                Image(systemName: "plus")
                    .font(.system(size: 14, weight: .bold))
                    .foregroundColor(.white)
                    .frame(width: 28, height: 28)
                    .background(Color.white.opacity(0.25))
                    .clipShape(RoundedRectangle(cornerRadius: 8))
            }
            .buttonStyle(.plain)
        }
        .padding(.horizontal, 12)
        .frame(maxWidth: .infinity, maxHeight: .infinity)
        .background(Theme.gradient)
        .clipShape(Capsule())
        .overlay(Capsule().stroke(Color.white.opacity(0.4), lineWidth: 1))
        .shadow(color: Color.black.opacity(0.25), radius: 6, x: 0, y: 2)
    }

    // MARK: expanded card

    private var expandedCard: some View {
        VStack(spacing: 0) {
            header

            ScrollView(showsIndicators: false) {
                VStack(spacing: 12) {
                    statusBlock
                    actions
                    permissionsCard
                    templatesSection
                    if let sel = state.selected { detail(sel) }
                    footer
                }
                .padding(14)
            }
        }
        .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .top)
        .background(Theme.surface)
        .clipShape(RoundedRectangle(cornerRadius: 22))
        .overlay(RoundedRectangle(cornerRadius: 22).stroke(Theme.border, lineWidth: 1))
        .shadow(color: Color.black.opacity(0.25), radius: 8, x: 0, y: 3)
    }

    private var header: some View {
        HStack {
            LogoTitle()
                .font(.system(size: 15, weight: .bold))
                .foregroundColor(.white)
            Spacer()
            Button { state.collapsed = true } label: {
                Image(systemName: "minus")
                    .font(.system(size: 14, weight: .bold))
                    .foregroundColor(.white)
                    .frame(width: 28, height: 28)
                    .background(Color.white.opacity(0.25))
                    .clipShape(RoundedRectangle(cornerRadius: 8))
            }
            .buttonStyle(.plain)
        }
        .padding(.horizontal, 12)
        .frame(height: 50)
        .background(Theme.gradient)
    }

    private var statusBlock: some View {
        VStack(alignment: .leading, spacing: 6) {
            HStack(alignment: .firstTextBaseline, spacing: 6) {
                Text("\(state.shownCount)")
                    .font(.system(size: 34, weight: .heavy))
                    .foregroundColor(Theme.pink2)
                Text(L.t("count.label"))
                    .font(.system(size: 13))
                    .foregroundColor(Theme.muted)
                Spacer()
                statusPill
            }
            Text(L.t("now.line",
                     state.context.appName.isEmpty ? "—" : state.context.appName,
                     state.context.title ?? "—"))
                .font(.system(size: 10))
                .foregroundColor(Theme.muted)
                .lineLimit(2)
                .frame(maxWidth: .infinity, alignment: .leading)
        }
    }

    private var statusPill: some View {
        let (label, color): (String, Color) =
            state.editing ? (L.t("status.editing"), Color.orange)
            : (state.boxesVisible ? (L.t("status.active"), Color.green) : (L.t("status.hidden"), Color.gray))
        return HStack(spacing: 5) {
            Circle().fill(color).frame(width: 8, height: 8)
            Text(label).font(.system(size: 12, weight: .bold)).foregroundColor(Theme.ink)
        }
        .padding(.horizontal, 10)
        .padding(.vertical, 6)
        .background(Capsule().fill(Color(red: 1, green: 0.94, blue: 0.96)))
        .overlay(Capsule().stroke(Theme.border, lineWidth: 1))
    }

    private var actions: some View {
        VStack(spacing: 8) {
            Button {
                if state.editing { state.editing = false; state.persist() }
                else { state.startEditing() }
            } label: {
                IconLabel(text: state.editing ? L.t("btn.done") : L.t("btn.edit"),
                          symbol: state.editing ? "checkmark" : "pencil")
            }
            .buttonStyle(PillButtonStyle(prominent: true))

            HStack(spacing: 8) {
                Button { state.boxesVisible.toggle() } label: {
                    IconLabel(text: state.boxesVisible ? L.t("btn.hide") : L.t("btn.show"),
                              symbol: state.boxesVisible ? "eye.slash" : "eye")
                }
                .buttonStyle(PillButtonStyle())

                Button { state.clearSelectedBoxes() } label: {
                    IconLabel(text: L.t("btn.clear"), symbol: "trash")
                }
                .buttonStyle(PillButtonStyle(danger: true))
                .disabled(state.selected == nil)
            }
        }
    }

    // MARK: permissions

    @ViewBuilder
    private var permissionsCard: some View {
        let needScreen = state.usesKeywords && !state.screenTrusted
        if !state.axTrusted || needScreen {
            VStack(alignment: .leading, spacing: 8) {
                SectionTitle(text: L.t("section.permissions"))
                if !state.axTrusted {
                    permissionRow(title: L.t("perm.ax"), detail: L.t("perm.ax.detail"),
                                  pane: "Privacy_Accessibility")
                }
                if needScreen {
                    permissionRow(title: L.t("perm.screen"), detail: L.t("perm.screen.detail"),
                                  pane: "Privacy_ScreenCapture")
                }
            }
            .padding(10)
            .frame(maxWidth: .infinity, alignment: .leading)
            .background(RoundedRectangle(cornerRadius: 12).fill(Color(red: 1, green: 0.95, blue: 0.86)))
            .overlay(RoundedRectangle(cornerRadius: 12).stroke(Color(red: 0.95, green: 0.82, blue: 0.55), lineWidth: 1))
        }
    }

    private func permissionRow(title: String, detail: String, pane: String) -> some View {
        HStack(spacing: 8) {
            Image(systemName: "exclamationmark.triangle.fill")
                .font(.system(size: 13))
                .foregroundColor(Theme.warning)
            VStack(alignment: .leading, spacing: 1) {
                Text(title).font(.system(size: 12, weight: .semibold)).foregroundColor(Theme.ink)
                Text(detail).font(.system(size: 10)).foregroundColor(Theme.muted)
                    .fixedSize(horizontal: false, vertical: true)
            }
            Spacer(minLength: 4)
            Button {
                if let url = URL(string: "x-apple.systempreferences:com.apple.preference.security?\(pane)") {
                    NSWorkspace.shared.open(url)
                }
            } label: {
                Text(L.t("perm.grant"))
                    .font(.system(size: 11, weight: .bold))
                    .foregroundColor(.white)
                    .padding(.horizontal, 10)
                    .padding(.vertical, 5)
                    .background(Capsule().fill(Theme.warning))
            }
            .buttonStyle(.plain)
        }
    }

    // MARK: templates

    private var templatesSection: some View {
        VStack(alignment: .leading, spacing: 8) {
            HStack {
                SectionTitle(text: L.t("section.templates"))
                Spacer()
                Button {
                    if let name = promptForName(default: L.t("template.default", state.templates.count + 1)) {
                        state.newTemplate(name: name)
                    }
                } label: {
                    HStack(spacing: 4) {
                        Image(systemName: "plus").font(.system(size: 10, weight: .bold))
                        Text(L.t("btn.new")).font(.system(size: 12, weight: .semibold))
                    }
                    .foregroundColor(Theme.pink2)
                }
                .buttonStyle(.plain)
            }

            if state.templates.isEmpty {
                Text(L.t("empty.templates"))
                    .font(.system(size: 12))
                    .foregroundColor(Theme.muted)
                    .fixedSize(horizontal: false, vertical: true)
                    .padding(.vertical, 6)
            } else {
                VStack(spacing: 6) {
                    ForEach(state.templates) { t in templateRow(t) }
                }
            }
        }
    }

    private func scopeSummary(_ t: Template) -> String {
        var parts: [String] = [t.scope.appName ?? L.t("scope.anyapp")]
        if let title = t.scope.titleContains, !title.isEmpty { parts.append("“\(title)”") }
        if t.scope.spaceID != nil { parts.append(L.t("scope.desktop")) }
        if !t.keywords.isEmpty { parts.append(L.t("scope.words", t.keywords.count)) }
        return parts.joined(separator: " · ")
    }

    private func templateRow(_ t: Template) -> some View {
        let isSelected = (state.selectedID == t.id)
        let live = state.isActive(t)
        let count = t.layout.values.reduce(0) { $0 + $1.count }
        return HStack(spacing: 8) {
            Circle()
                .fill(live ? Color.green : Color.gray.opacity(0.35))
                .frame(width: 8, height: 8)

            Button { state.selectedID = t.id } label: {
                VStack(alignment: .leading, spacing: 2) {
                    Text("\(t.name)  ·  \(count)")
                        .font(.system(size: 13, weight: .semibold))
                        .foregroundColor(Theme.accentText)
                        .lineLimit(1)
                    Text(scopeSummary(t))
                        .font(.system(size: 10))
                        .foregroundColor(Theme.muted)
                        .lineLimit(1)
                    if let why = state.mismatchReason(t) {
                        Text("✗ " + why)
                            .font(.system(size: 10))
                            .foregroundColor(Theme.warning)
                            .lineLimit(2)
                    }
                }
                .frame(maxWidth: .infinity, alignment: .leading)
                .contentShape(Rectangle())
            }
            .buttonStyle(.plain)

            Toggle("", isOn: binding(t, \.enabled))
                .labelsHidden()
                .toggleStyle(.switch)
                .controlSize(.mini)

            Button { state.delete(t) } label: {
                Image(systemName: "xmark")
                    .font(.system(size: 10, weight: .bold))
                    .foregroundColor(Theme.muted)
            }
            .buttonStyle(.plain)
        }
        .padding(.horizontal, 10)
        .padding(.vertical, 8)
        .background(RoundedRectangle(cornerRadius: 10)
            .fill(isSelected ? Color(red: 1, green: 0.90, blue: 0.94) : Color.white))
        .overlay(RoundedRectangle(cornerRadius: 10)
            .stroke(isSelected ? Theme.pink2 : Theme.border, lineWidth: 1))
    }

    // MARK: settings of the selected template

    private func detail(_ t: Template) -> some View {
        let label = Font.system(size: 12)
        return VStack(alignment: .leading, spacing: 8) {
            SectionTitle(text: L.t("section.settings"))

            TextField(L.t("field.name"), text: binding(t, \.name))
                .textFieldStyle(.roundedBorder)

            Toggle(isOn: appToggle(t)) {
                Text(L.t("toggle.app", current(t).scope.appName ?? "—"))
                    .font(label).foregroundColor(Theme.ink)
            }
            .toggleStyle(.switch).controlSize(.small)

            Text(L.t("label.title"))
                .font(label).foregroundColor(Theme.ink)
            TextField(L.t("ph.title"), text: titleBinding(t))
                .textFieldStyle(.roundedBorder)

            Toggle(isOn: spaceToggle(t)) {
                Text(L.t("toggle.space")).font(label).foregroundColor(Theme.ink)
            }
            .toggleStyle(.switch).controlSize(.small)

            Text(L.t("label.keywords"))
                .font(label).foregroundColor(Theme.ink)
                .fixedSize(horizontal: false, vertical: true)
            TextField(L.t("ph.keywords"), text: binding(t, \.keywordsText))
                .textFieldStyle(.roundedBorder)

            Button { state.recapture(t.id) } label: {
                IconLabel(text: L.t("btn.recapture"), symbol: "scope")
            }
            .buttonStyle(PillButtonStyle())
        }
    }

    // MARK: footer

    private var footer: some View {
        HStack {
            Text("v\(AppInfo.version)")
                .font(.system(size: 10))
                .foregroundColor(Theme.muted)
            Spacer()
            Button { NSApp.terminate(nil) } label: {
                HStack(spacing: 4) {
                    Image(systemName: "power").font(.system(size: 10, weight: .semibold))
                    Text(L.t("btn.quit")).font(.system(size: 12))
                }
                .foregroundColor(Theme.muted)
            }
            .buttonStyle(.plain)
        }
        .padding(.top, 2)
    }
}
