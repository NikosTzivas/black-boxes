// swift-tools-version:5.9
import PackageDescription

let package = Package(
    name: "BlackBoxes",
    platforms: [.macOS(.v14)],
    targets: [
        .executableTarget(
            name: "BlackBoxes",
            path: "Sources/BlackBoxes"
        )
    ],
    swiftLanguageVersions: [.v5]
)
