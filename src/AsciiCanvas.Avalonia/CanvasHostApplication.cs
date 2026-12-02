using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

namespace AsciiCanvas.Avalonia;

/// <summary>The Avalonia application behind <see cref="CanvasApp"/>: one window showing a canvas, and the program running against it.</summary>
internal sealed class CanvasHostApplication(Func<CellCanvas, Task> program, CanvasAppOptions options) : Application
{
    private static readonly TimeSpan _programShutdownTimeout = TimeSpan.FromSeconds(2);

    private const string DefaultIconUri = "avares://AsciiCanvas.Avalonia/Assets/Icons/AsciiCanvas.png";

    private WindowIcon? _defaultIcon;

    private CellCanvas? _canvas;
    private Task? _programTask;
    private ExceptionDispatchInfo? _failure;
    private bool _allowClose;

    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var canvas = new CellCanvas(options.Columns, options.Rows);
            var view = new CanvasView
            {
                Canvas = canvas,
                Sizing = options.Sizing,
                PreserveAspectRatio = options.PreserveAspectRatio,
                FontSize = options.FontSize,
                Palette = options.Palette,
                ShowDiagnostics = options.ShowDiagnostics,
                AllowDiagnosticsToggle = options.AllowDiagnosticsToggle,
                AllowFullScreenToggle = options.AllowFullScreenToggle,
                InterceptPasteShortcut = options.InterceptPasteShortcut,
            };

            if (options.FontFamily is { } family)
            {
                view.FontFamily = family;
            }

            var window = new Window
            {
                Title = options.Title,
                Content = view,
                SizeToContent = SizeToContent.WidthAndHeight,
                WindowDecorations = Decorations(options.CellFrame),
                Background = BackgroundOf(options.Palette),
            };
            window.Closing += (_, e) =>
            {
                // A program that intercepts closing answers the request itself, by calling Exit.
                if (!Volatile.Read(ref _allowClose) && canvas.InterceptClose)
                {
                    e.Cancel = true;
                    canvas.Input.Post(new CloseRequestedEvent());
                }
            };
            window.Closed += (_, _) => canvas.Close();
            canvas.Title = options.Title;
            canvas.ScrollbackLimit = options.ScrollbackLines ?? 0;
            canvas.TitleChanged += title => Dispatcher.UIThread.Post(() =>
            {
                window.Title = title;
                // (the title is drawn in a frame of cells too)
                view.InvalidateVisual();
            });
            var snap = new GridSnap();

            // The size before a change of the font or the frame, and, when all the changes of it are made, the window made
            // as large as its whole cells
            void SnapAfterChange()
            {
                if (!options.SnapToCells || !snap.Begin(window.ClientSize.Width, window.ClientSize.Height))
                {
                    return;
                }

                Dispatcher.UIThread.Post(() => SnapToCells(window, view, snap), DispatcherPriority.Background);
            }

            canvas.Frame = options.CellFrame;
            var applied = options.CellFrame;
            canvas.FrameChanged += _ => Dispatcher.UIThread.Post(() =>
            {
                // (the frame it is now: a later change may have come before this one is applied)
                var frame = canvas.Frame;
                // (other colors alone: the frame takes the same room, and the window is left as it is)
                if (!CellFrame.TakesSameRoom(applied, frame))
                {
                    SnapAfterChange();
                    window.WindowDecorations = Decorations(frame);
                    // (back to the decorations of the system: Windows drops the icon of the title bar when they come back,
                    // so it is set again once they are there, as a new icon, since the same one set again changes nothing)
                    if (frame is null)
                    {
                        Dispatcher.UIThread.Post(() =>
                        {
                            window.Icon = null;
                            ApplyIcon(window, canvas.Icon);
                        }, DispatcherPriority.Background);
                    }
                }

                applied = frame;
                // (a frame of cells: the window keeps its size, and the grid gets the cells inside the frame)
                window.SizeToContent = SizeToContent.Manual;
                view.RefreshFrame();
            });
            canvas.Palette = options.Palette;
            canvas.PaletteChanged += _ => Dispatcher.UIThread.Post(() =>
            {
                // (the palette it is now: a later change may have come before this one is applied. The window behind the
                // cells has the background of the palette too)
                var palette = canvas.Palette;
                view.Palette = palette;
                window.Background = BackgroundOf(palette);
            }, DispatcherPriority.Render);
            canvas.Icon = options.Icon;
            canvas.IconChanged += () => Dispatcher.UIThread.Post(() => ApplyIcon(window, canvas.Icon));
            canvas.GridSizeRequested += (columns, rows) => Dispatcher.UIThread.Post(() =>
            {
                // The window just large enough for the cells: back from maximized or full screen first. (Half a pixel
                // more, so the cells counted from the window are not one fewer by a rounding of the sizes.)
                snap.Forget();
                window.WindowState = WindowState.Normal;
                if (view.Sizing == CanvasSizing.ScaleToFit)
                {
                    canvas.Resize(columns, rows);
                }

                var size = view.MeasureGrid(columns, rows);
                window.SizeToContent = SizeToContent.Manual;
                window.Width = size.Width + GridSnap.Slack;
                window.Height = size.Height + GridSnap.Slack;
            });
            canvas.FontSize = options.FontSize;
            canvas.FontNameChanged += name => Dispatcher.UIThread.Post(() =>
            {
                // (empty: the font of the options; a name of no embedded font is ignored. The window keeps its size)
                if ((name.Length == 0 ? options.FontFamily ?? CanvasFonts.Default : CanvasFonts.FromName(name)) is not { } family)
                {
                    return;
                }

                SnapAfterChange();
                window.SizeToContent = SizeToContent.Manual;
                view.FontFamily = family;
            });
            canvas.FontSizeChanged += size => Dispatcher.UIThread.Post(() =>
            {
                SnapAfterChange();
                // The window keeps its size: the cells change, not the window (it would grow off the screen).
                window.SizeToContent = SizeToContent.Manual;
                view.FontSize = size;
            });
            ApplyIcon(window, canvas.Icon);
            canvas.WindowStateRequested += state => Dispatcher.UIThread.Post(() => window.WindowState = ToWindowState(state));
            window.PropertyChanged += (_, e) =>
            {
                if (e.Property == Window.WindowStateProperty)
                {
                    canvas.ReportWindowState(FromWindowState(window.WindowState));
                    // (a frame of cells is not shown in full screen)
                    view.RefreshFrame();
                }
            };
            canvas.ExitRequested += () => Dispatcher.UIThread.Post(() => CloseWindow(window));
            desktop.MainWindow = window;

            _canvas = canvas;

            // The program is user code that may block, so it must not run on the UI thread.
            _programTask = Task.Run(() => RunProgramAsync(canvas, window));
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Waits briefly for the program to notice that the window closed, releases the canvas and rethrows a failure of the program.</summary>
    public void Shutdown()
    {
        // This is the synchronous end of CanvasApp.Run; the program was already told to stop through the canvas.
        _programTask?.Wait(_programShutdownTimeout);
        _canvas?.Dispose();
        Volatile.Read(ref _failure)?.Throw();
    }

    private async Task RunProgramAsync(CellCanvas canvas, Window window)
    {
        var failed = false;
        try
        {
            await program(canvas).ConfigureAwait(false);
            canvas.Present();
        }
        catch (OperationCanceledException) when (canvas.Closed.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            // Outermost boundary of the program: the failure is rethrown from CanvasApp.Run after the window closes.
            Volatile.Write(ref _failure, ExceptionDispatchInfo.Capture(ex));
            failed = true;
        }

        // Nobody is left to answer a close request, so from here on the window may close freely.
        Volatile.Write(ref _allowClose, true);
        if (failed || options.CloseWindowWhenProgramEnds)
        {
            Dispatcher.UIThread.Post(() => CloseWindow(window));
        }
    }

    private static SolidColorBrush BackgroundOf(ColorPalette palette) =>
        new(Color.FromUInt32(0xFF000000 | palette.DefaultBackground));

    // The window made as large as its whole cells. Not maximized or in full screen, where it fills the screen, nor when the
    // system has placed it in a part of the screen: it would be taken out of its place there
    private static void SnapToCells(Window window, CanvasView view, GridSnap snap)
    {
        // (the window was closed before this was run)
        if (window.TryGetPlatformHandle() is null)
        {
            return;
        }

        if (window.WindowState != WindowState.Normal || view.Sizing != CanvasSizing.FillWithCells || IsArranged(window))
        {
            snap.Cancel();
            return;
        }

        // (one cell: the size of two columns and rows less that of one, so a frame of cells is left out)
        var one = view.MeasureGrid(1, 1);
        var two = view.MeasureGrid(2, 2);
        var size = window.ClientSize;
        if (snap.End(size.Width, size.Height, two.Width - one.Width, two.Height - one.Height) is { } target)
        {
            window.Width = target.Width;
            window.Height = target.Height;
        }
    }

    // A window placed in a half or a quarter of the screen (Windows tells). On other systems, which do not tell: one as high
    // as the screen
    private static bool IsArranged(Window window)
    {
        if (OperatingSystem.IsWindows())
        {
            try
            {
                return window.TryGetPlatformHandle() is { } handle && IsWindowArranged(handle.Handle);
            }
            catch (EntryPointNotFoundException)
            {
                // (a Windows older than the function: Windows 10 1903)
                return false;
            }
        }

        return window.Screens.ScreenFromWindow(window) is { } screen &&
               (window.FrameSize ?? window.ClientSize).Height * screen.Scaling >= screen.WorkingArea.Height - 2;
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowArranged(IntPtr window);

    // The frame of the operating system, unless the program draws its own (CanvasFrame.None) or a frame of cells is drawn
    private WindowDecorations Decorations(CellFrame? frame) =>
        options.Frame == CanvasFrame.None || frame is not null ? WindowDecorations.None : WindowDecorations.Full;

    private static WindowState ToWindowState(CanvasWindowState state) => state switch
    {
        CanvasWindowState.Minimized => WindowState.Minimized,
        CanvasWindowState.Maximized => WindowState.Maximized,
        CanvasWindowState.FullScreen => WindowState.FullScreen,
        _ => WindowState.Normal,
    };

    private static CanvasWindowState FromWindowState(WindowState state) => state switch
    {
        WindowState.Minimized => CanvasWindowState.Minimized,
        WindowState.Maximized => CanvasWindowState.Maximized,
        WindowState.FullScreen => CanvasWindowState.FullScreen,
        _ => CanvasWindowState.Normal,
    };

    private void ApplyIcon(Window window, ReadOnlyMemory<byte> image)
    {
        if (image.IsEmpty)
        {
            window.Icon = options.UseExecutableIcon ? null : _defaultIcon ??= LoadDefaultIcon();
            return;
        }

        try
        {
            using var stream = new MemoryStream(image.ToArray());
            window.Icon = new WindowIcon(stream);
        }
        catch (Exception)
        {
            // An image the platform cannot decode must not take the window down; the current icon stays.
        }
    }

    private static WindowIcon LoadDefaultIcon()
    {
        using var stream = AssetLoader.Open(new Uri(DefaultIconUri));
        return new WindowIcon(stream);
    }

    private void CloseWindow(Window window)
    {
        Volatile.Write(ref _allowClose, true);
        window.Close();
    }
}
