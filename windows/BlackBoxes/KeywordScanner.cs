using System;
using System.Collections.Generic;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using System.Windows.Threading;
using Drawing = System.Drawing;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace BlackBoxes;

/// <summary>
/// Keyword hiding: screenshot -> Windows OCR -> boxes.
/// Every ~1.2 s (only while an active template has keywords):
///   1. copy the screen (our keyword layer is excluded from capture, so the text stays readable)
///   2. run the built-in Windows.Media.Ocr engine
///   3. for each line that contains a keyword, hide from that word to the end of the line
/// </summary>
internal sealed class KeywordScanner
{
    private readonly AppState _state;
    private readonly DispatcherTimer _timer;
    private OcrEngine? _engine;
    private bool _engineTried;
    private bool _busy;

    public KeywordScanner(AppState state)
    {
        _state = state;
        _timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(1200)
        };
        _timer.Tick += async (_, _) => await ScanAsync();
        _timer.Start();
    }

    private OcrEngine? Engine()
    {
        if (_engineTried) return _engine;
        _engineTried = true;
        try
        {
            _engine = OcrEngine.TryCreateFromUserProfileLanguages()
                      ?? OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language("en-US"));
        }
        catch
        {
            _engine = null;
        }
        return _engine;
    }

    private async Task ScanAsync()
    {
        if (_busy) return;

        var keywords = _state.ActiveKeywords();
        if (keywords.Count == 0 || _state.Editing)
        {
            ClearAll();
            return;
        }

        var engine = Engine();
        _state.SetOcrMissing(engine == null);
        if (engine == null) return;

        _busy = true;
        try
        {
            var screens = System.Windows.Forms.Screen.AllScreens;
            for (int i = 0; i < screens.Length; i++)
            {
                var rects = await FindAsync(engine, screens[i], keywords);
                _state.SetDetected(i, rects);
            }
        }
        catch
        {
            // OCR can fail on a locked screen or during a display change: try again next tick
        }
        finally
        {
            _busy = false;
        }
    }

    private void ClearAll()
    {
        var screens = System.Windows.Forms.Screen.AllScreens;
        for (int i = 0; i < screens.Length; i++) _state.SetDetected(i, new List<NRect>());
    }

    private static async Task<List<NRect>> FindAsync(
        OcrEngine engine, System.Windows.Forms.Screen screen, List<string> keywords)
    {
        var result = new List<NRect>();
        var bounds = screen.Bounds;
        int w = bounds.Width, h = bounds.Height;
        if (w <= 0 || h <= 0 || w > OcrEngine.MaxImageDimension || h > OcrEngine.MaxImageDimension)
            return result;

        // 1. copy the screen into a byte array (BGRA)
        byte[] pixels;
        using (var bmp = new Drawing.Bitmap(w, h, Drawing.Imaging.PixelFormat.Format32bppArgb))
        {
            using (var g = Drawing.Graphics.FromImage(bmp))
                g.CopyFromScreen(bounds.Location, Drawing.Point.Empty, bounds.Size);

            var data = bmp.LockBits(new Drawing.Rectangle(0, 0, w, h),
                Drawing.Imaging.ImageLockMode.ReadOnly, Drawing.Imaging.PixelFormat.Format32bppArgb);
            try
            {
                pixels = new byte[data.Stride * h];
                System.Runtime.InteropServices.Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
            }
            finally
            {
                bmp.UnlockBits(data);
            }
        }

        // 2. OCR
        using var soft = SoftwareBitmap.CreateCopyFromBuffer(
            pixels.AsBuffer(), BitmapPixelFormat.Bgra8, w, h, BitmapAlphaMode.Ignore);
        var ocr = await engine.RecognizeAsync(soft);

        // 3. keyword -> end of the line
        foreach (var line in ocr.Lines)
        {
            var words = line.Words;
            if (words.Count == 0) continue;
            string text = line.Text;

            int bestWord = -1;
            foreach (var k in keywords)
            {
                int at = text.IndexOf(k, StringComparison.OrdinalIgnoreCase);
                if (at < 0) continue;

                // which word contains character position `at`? (OCR joins words with one space)
                int pos = 0, idx = words.Count - 1;
                for (int i = 0; i < words.Count; i++)
                {
                    int end = pos + words[i].Text.Length;
                    if (at < end + 1) { idx = i; break; }
                    pos = end + 1;
                }
                if (bestWord < 0 || idx < bestWord) bestWord = idx;
            }
            if (bestWord < 0) continue;

            double left = words[bestWord].BoundingRect.X;
            double top = double.MaxValue, right = 0, bottom = 0;
            for (int i = bestWord; i < words.Count; i++)
            {
                var r = words[i].BoundingRect;
                top = Math.Min(top, r.Y);
                bottom = Math.Max(bottom, r.Y + r.Height);
                right = Math.Max(right, r.X + r.Width);
            }

            const double padX = 0.004, padY = 0.006;
            result.Add(new NRect(
                left / w - padX, top / h - padY,
                (right - left) / w + 2 * padX, (bottom - top) / h + 2 * padY));
        }
        return result;
    }
}
