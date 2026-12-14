import AppKit
import ScreenCaptureKit
import Vision

// MARK: - Keyword hiding: screenshot -> OCR -> boxes
//
// Every ~1.2 s (only while some active template has keywords):
//   1. take a screenshot of each display, EXCLUDING our own windows
//   2. run Apple's Vision text recognition on it
//   3. for each recognized line that contains a keyword, hide from the keyword to the end of the line

/// 1.0 = point resolution (fast). 2.0 = sharper OCR, slower and more CPU.
let captureScale: CGFloat = 1.0

func captureScreen(displayID: CGDirectDisplayID, size: CGSize) async -> CGImage? {
    do {
        let content = try await SCShareableContent.excludingDesktopWindows(false, onScreenWindowsOnly: true)
        guard let display = content.displays.first(where: { $0.displayID == displayID }) else { return nil }
        let mine = getpid()
        // exclude our own overlay + panel, otherwise the black boxes would hide the text we look for
        let ours = content.windows.filter { $0.owningApplication?.processID == mine }
        let filter = SCContentFilter(display: display, excludingWindows: ours)
        let cfg = SCStreamConfiguration()
        cfg.width = Int(size.width * captureScale)
        cfg.height = Int(size.height * captureScale)
        cfg.showsCursor = false
        return try await SCScreenshotManager.captureImage(contentFilter: filter, configuration: cfg)
    } catch {
        return nil
    }
}

/// For every text line containing a keyword: the rect from the keyword to the END of the line.
/// Returned in normalized coordinates with a top-left origin.
func findKeywordRects(in image: CGImage, keywords: [String]) -> [CGRect] {
    let request = VNRecognizeTextRequest()
    request.recognitionLevel = .accurate
    request.usesLanguageCorrection = false
    let handler = VNImageRequestHandler(cgImage: image, options: [:])
    do { try handler.perform([request]) } catch { return [] }

    var out: [CGRect] = []
    for obs in request.results ?? [] {
        guard let cand = obs.topCandidates(1).first else { continue }
        let text = cand.string
        var hit: Range<String.Index>?
        for k in keywords {
            if let r = text.range(of: k, options: .caseInsensitive) {
                if hit == nil || r.lowerBound < hit!.lowerBound { hit = r }
            }
        }
        guard let h = hit,
              let box = try? cand.boundingBox(for: h.lowerBound..<text.endIndex) else { continue }
        let b = box.boundingBox                      // normalized, origin bottom-left
        out.append(CGRect(x: b.minX - 0.004, y: 1 - b.maxY - 0.006,
                          width: b.width + 0.008, height: b.height + 0.012))
    }
    return out
}

final class KeywordScanner {
    private let state: AppState
    private var timer: Timer?
    private var busy = false
    private var requestedAccess = false

    init(state: AppState) {
        self.state = state
        timer = Timer.scheduledTimer(withTimeInterval: 1.2, repeats: true) { [weak self] _ in self?.scan() }
    }

    private func scan() {
        guard !busy else { return }
        let keywords = state.activeKeywords()
        if keywords.isEmpty {
            if !state.detected.isEmpty { state.detected = [:] }
            return
        }
        guard CGPreflightScreenCaptureAccess() else {
            if !requestedAccess { requestedAccess = true; _ = CGRequestScreenCaptureAccess() }
            return
        }

        let jobs = NSScreen.screens.enumerated().map { ($0, $1.displayID, $1.frame.size) }
        busy = true
        Task.detached { [weak self] in
            var results: [(Int, [CGRect])] = []
            for (index, displayID, size) in jobs {
                if let img = await captureScreen(displayID: displayID, size: size) {
                    results.append((index, findKeywordRects(in: img, keywords: keywords)))
                }
            }
            let finished = results
            DispatchQueue.main.async {
                for (index, rects) in finished { self?.state.setDetected(rects, for: index) }
                self?.busy = false
            }
        }
    }
}
