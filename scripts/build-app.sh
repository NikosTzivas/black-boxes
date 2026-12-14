#!/usr/bin/env bash
# Builds BlackBoxes.app (release, ad-hoc signed) into ./build
# Requires: macOS 14+, Xcode Command Line Tools (xcode-select --install)
set -euo pipefail

cd "$(dirname "$0")/.."

APP_NAME="BlackBoxes"
BUNDLE_ID="io.github.nikostzivas.blackboxes"
VERSION="$(grep -m1 'static let version' Sources/BlackBoxes/Model.swift | sed -E 's/.*"([^"]+)".*/\1/')"
OUT="build"
APP="$OUT/$APP_NAME.app"

echo "▸ Compiling $APP_NAME $VERSION (release)…"
swift build -c release
BIN="$(swift build -c release --show-bin-path)/$APP_NAME"

echo "▸ Assembling bundle…"
rm -rf "$APP"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp "$BIN" "$APP/Contents/MacOS/$APP_NAME"

# App icon: PNG -> .icns (sips + iconutil ship with macOS)
if [[ -f Resources/AppIcon.png ]] && command -v iconutil >/dev/null; then
  SET="$OUT/AppIcon.iconset"
  rm -rf "$SET"; mkdir -p "$SET"
  for s in 16 32 128 256 512; do
    sips -z $s $s       Resources/AppIcon.png --out "$SET/icon_${s}x${s}.png"    >/dev/null
    sips -z $((s*2)) $((s*2)) Resources/AppIcon.png --out "$SET/icon_${s}x${s}@2x.png" >/dev/null
  done
  iconutil -c icns "$SET" -o "$APP/Contents/Resources/AppIcon.icns"
  rm -rf "$SET"
else
  echo "  (skipping icon: Resources/AppIcon.png or iconutil not found)"
fi

cat > "$APP/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleName</key><string>Black Boxes</string>
  <key>CFBundleDisplayName</key><string>Black Boxes</string>
  <key>CFBundleExecutable</key><string>$APP_NAME</string>
  <key>CFBundleIdentifier</key><string>$BUNDLE_ID</string>
  <key>CFBundleIconFile</key><string>AppIcon</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleShortVersionString</key><string>$VERSION</string>
  <key>CFBundleVersion</key><string>$VERSION</string>
  <key>LSMinimumSystemVersion</key><string>14.0</string>
  <key>NSHighResolutionCapable</key><true/>
  <key>NSPrincipalClass</key><string>NSApplication</string>
  <key>NSHumanReadableCopyright</key><string>Copyright © 2026 Nikos Tzivas. MIT License.</string>
</dict>
</plist>
PLIST

# Ad-hoc signature with a stable designated requirement, so macOS keeps the
# Accessibility / Screen Recording grants between rebuilds (best effort).
codesign --force --sign - --identifier "$BUNDLE_ID" \
  -r="designated => identifier \"$BUNDLE_ID\"" "$APP"

touch "$APP"
echo "✔ Built $APP"
echo "  Run:  open \"$APP\""
