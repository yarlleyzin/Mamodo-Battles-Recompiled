// Interface: estetica de anime dos anos 2000 desenhada em codigo (nenhuma arte do jogo).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

[assembly: System.Reflection.AssemblyTitle("Mamodo Battles Recompiled Launcher")]
[assembly: System.Reflection.AssemblyProduct("Mamodo Battles Recompiled")]
[assembly: System.Reflection.AssemblyVersion("0.0.10.0")]
[assembly: System.Reflection.AssemblyFileVersion("0.0.10.0")]

namespace Mamodo {

class Pad {   // SDL2 do proprio jogo: DualSense, Xbox e outros
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr LoadLibrary(string p);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] static extern int SDL_Init(uint f);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] static extern void SDL_GameControllerUpdate();
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] static extern void SDL_PumpEvents();
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] static extern int SDL_NumJoysticks();
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] static extern int SDL_IsGameController(int i);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] static extern IntPtr SDL_GameControllerOpen(int i);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] static extern IntPtr SDL_GameControllerName(IntPtr c);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] static extern int SDL_GameControllerGetAttached(IntPtr c);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] static extern byte SDL_GameControllerGetButton(IntPtr c, int b);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] static extern short SDL_GameControllerGetAxis(IntPtr c, int a);
    bool ok; IntPtr pad; bool[] last = new bool[6]; int held;
    public string Name { get; private set; }
    public Pad(string dll) {
        try { ok = File.Exists(dll) && LoadLibrary(dll) != IntPtr.Zero && SDL_Init(0x2000) == 0; }
        catch (DllNotFoundException) { ok = false; } catch (EntryPointNotFoundException) { ok = false; }
    }
    // 0 cima 1 baixo 2 esquerda 3 direita 4 confirmar 5 voltar
    public List<int> Poll() {
        var r = new List<int>();
        if (!ok) return r;
        SDL_PumpEvents(); SDL_GameControllerUpdate();
        if (pad == IntPtr.Zero || SDL_GameControllerGetAttached(pad) == 0) {
            pad = IntPtr.Zero; Name = null;
            for (int i = 0; i < SDL_NumJoysticks(); i++)
                if (SDL_IsGameController(i) != 0) { pad = SDL_GameControllerOpen(i); if (pad != IntPtr.Zero) { Name = Marshal.PtrToStringAnsi(SDL_GameControllerName(pad)); break; } }
            if (pad == IntPtr.Zero) return r;
        }
        int x = SDL_GameControllerGetAxis(pad, 0), y = SDL_GameControllerGetAxis(pad, 1);
        var now = new[] { B(11) || y < -18000, B(12) || y > 18000, B(13) || x < -18000, B(14) || x > 18000, B(0), B(1) };
        bool any = false;
        for (int i = 0; i < 6; i++) {
            if (now[i] && !last[i]) { r.Add(i); held = 0; }
            else if (now[i] && i < 4) { any = true; if (held > 12 && held % 4 == 0) r.Add(i); }
            last[i] = now[i];
        }
        if (any) held++;
        return r;
    }
    bool B(int b) { return SDL_GameControllerGetButton(pad, b) != 0; }
}

class Item {
    public Action Act; public Action<int> Step; public FrameworkElement View; public Action<bool> Mark;
}

class Launcher : Window {
    const double W = 1280, H = 720;
    static readonly Color Ink = Color.FromRgb(16, 8, 32), Gold = Color.FromRgb(255, 214, 40), Orange = Color.FromRgb(255, 112, 24),
        Red = Color.FromRgb(232, 36, 66), Cyan = Color.FromRgb(92, 230, 255), Cream = Color.FromRgb(255, 246, 222);
    static readonly FontFamily Head = new FontFamily("Bahnschrift, Yu Gothic UI, Meiryo, Segoe UI");
    static readonly FontFamily Body = new FontFamily("Segoe UI, Yu Gothic UI, Meiryo");

    readonly Settings cfg; readonly Game game; readonly Pad pad; readonly Resources res; bool confirmRemove;
    readonly DispatcherTimer progress = new DispatcherTimer(DispatcherPriority.Input);
    Rectangle barFill; TextBlock barText;
    readonly Canvas root = new Canvas { Width = W, Height = H, ClipToBounds = true };
    readonly Canvas fx = new Canvas { Width = W, Height = H, IsHitTestVisible = false };
    readonly Canvas page = new Canvas { Width = W, Height = H };
    readonly List<Item> items = new List<Item>();
    readonly DispatcherTimer poll = new DispatcherTimer(DispatcherPriority.Input), watch = new DispatcherTimer(DispatcherPriority.Input);
    readonly Random rnd = new Random(7);
    string screen = "home", notice; int index, homeIndex; Process child; bool animated, checking; TextBlock padText;

    public Launcher(Settings s, Game g) {
        cfg = s; game = g; Text.Lang = s.Lang; res = new Resources(g.Root);
        progress.Interval = TimeSpan.FromMilliseconds(500); progress.Tick += (o, e) => OnProgress();
        Closing += (o, e) => { if (res.Busy) res.Stop(false); };
        pad = new Pad(System.IO.Path.Combine(g.BuildDir, "SDL2.dll"));
        Title = "Mamodo Battles Recompiled";
        WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.CanMinimize; Background = new SolidColorBrush(Ink);
        var wa = SystemParameters.WorkArea;
        double k = Math.Min(Math.Min(wa.Width * .88 / W, wa.Height * .88 / H), 1.5);
        Width = W * k; Height = H * k; WindowStartupLocation = WindowStartupLocation.CenterScreen;
        UseLayoutRounding = true;
        Content = new Viewbox { Child = root };
        Backdrop(); root.Children.Add(fx); root.Children.Add(page);
        MouseLeftButtonDown += (o, e) => { if (e.GetPosition(root).Y < 60) DragMove(); };
        PreviewKeyDown += OnKey;
        poll.Interval = TimeSpan.FromMilliseconds(33); poll.Tick += (o, e) => OnPad();
        watch.Interval = TimeSpan.FromMilliseconds(500); watch.Tick += (o, e) => OnWatch();
        Loaded += (o, e) => { Animate(true); poll.Start(); };
        Activated += (o, e) => { if (child == null) Animate(true); };
        Deactivated += (o, e) => Animate(false);
        Show("home");
    }

    // ---------------------------------------------------------------- desenho
    static SolidColorBrush Br(Color c, double a = 1) { var b = new SolidColorBrush(Color.FromArgb((byte)(a * 255), c.R, c.G, c.B)); b.Freeze(); return b; }
    static void At(Canvas c, UIElement e, double x, double y) { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); c.Children.Add(e); }
    static System.Windows.Shapes.Path Shape(Geometry g, Brush fill, Brush line = null, double w = 0) {
        return new System.Windows.Shapes.Path { Data = g, Fill = fill, Stroke = line, StrokeThickness = w, StrokeLineJoin = PenLineJoin.Round };
    }
    static Geometry Poly(params double[] p) {
        var g = new StreamGeometry();
        using (var c = g.Open()) {
            c.BeginFigure(new Point(p[0], p[1]), true, true);
            for (int i = 2; i < p.Length; i += 2) c.LineTo(new Point(p[i], p[i + 1]), true, true);
        }
        g.Freeze(); return g;
    }
    static TextBlock Label(string t, double size, Brush b, FontFamily f = null, bool bold = true) {
        return new TextBlock { Text = t, FontSize = size, Foreground = b, FontFamily = f ?? Head, FontWeight = bold ? FontWeights.Bold : FontWeights.Normal };
    }
    // letras com contorno grosso de manga
    static FrameworkElement Title3D(string text, double size, Color top, Color bottom, double line) {
        var ft = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(Head, FontStyles.Italic, FontWeights.Bold, FontStretches.Condensed), size, Brushes.White);
        var g = ft.BuildGeometry(new Point(0, 0));
        var c = new Canvas { Width = ft.Width, Height = ft.Height };
        var shadow = Shape(g, Br(Ink), Br(Ink), line * 2.4); At(c, shadow, line * 1.3, line * 1.5);
        At(c, Shape(g, null, Br(Ink), line * 2.4), 0, 0);
        At(c, Shape(g, null, Br(Cream), line), 0, 0);
        At(c, Shape(g, new LinearGradientBrush(top, bottom, 90)), 0, 0);
        return c;
    }

    void Backdrop() {
        var bg = new RadialGradientBrush { Center = new Point(.72, .46), GradientOrigin = new Point(.72, .46), RadiusX = .85, RadiusY = 1.1 };
        bg.GradientStops.Add(new GradientStop(Color.FromRgb(70, 140, 255), 0));
        bg.GradientStops.Add(new GradientStop(Color.FromRgb(88, 40, 170), .38));
        bg.GradientStops.Add(new GradientStop(Color.FromRgb(20, 8, 46), 1));
        root.Children.Add(new Rectangle { Width = W, Height = H, Fill = bg });
        // linhas de impacto
        var rays = new GeometryGroup();
        for (int i = 0; i < 72; i++) {
            double a = i * Math.PI * 2 / 72 + rnd.NextDouble() * .05, d = .006 + rnd.NextDouble() * .016, r0 = 220 + rnd.NextDouble() * 180;
            rays.Children.Add(Poly(r0 * Math.Cos(a), r0 * Math.Sin(a), 1300 * Math.Cos(a - d), 1300 * Math.Sin(a - d), 1300 * Math.Cos(a + d), 1300 * Math.Sin(a + d)));
        }
        rays.Freeze();
        var rp = Shape(rays, Br(Cream, .09)); rp.CacheMode = new BitmapCache(.5); rp.IsHitTestVisible = false;
        At(root, rp, 920, 340);
        // reticula de manga
        var dot = new GeometryDrawing(Br(Ink, .45), null, new EllipseGeometry(new Point(5, 5), 2.4, 2.4));
        var tile = new DrawingBrush(dot) { TileMode = TileMode.Tile, Viewport = new Rect(0, 0, 10, 10), ViewportUnits = BrushMappingMode.Absolute,
            Viewbox = new Rect(0, 0, 10, 10), ViewboxUnits = BrushMappingMode.Absolute };
        var half = new Rectangle { Width = W, Height = H, Fill = tile, OpacityMask = new LinearGradientBrush(Colors.Transparent, Colors.Black, new Point(.6, 0), new Point(0, 1)) };
        half.CacheMode = new BitmapCache(); root.Children.Add(half);
        var side = new Canvas { RenderTransform = band };
        side.Children.Add(Shape(Poly(-400, 0, 500, 0, 390, H, -400, H), Br(Ink, .62)));
        side.Children.Add(Shape(Poly(500, 0, 512, 0, 402, H, 390, H), Br(Gold, .9)));
        root.Children.Add(side);
    }

    readonly TranslateTransform band = new TranslateTransform();
    readonly List<Tuple<RotateTransform, double>> spin = new List<Tuple<RotateTransform, double>>();
    readonly List<Action<bool>> anims = new List<Action<bool>>();

    void Animate(bool on) {   // os efeitos param quando o launcher perde o foco ou o jogo abre
        if (on == animated) return;
        animated = on;
        foreach (var s in spin) s.Item1.BeginAnimation(RotateTransform.AngleProperty, on ? Loop(s.Item1.Angle, s.Item1.Angle + 360 * Math.Sign(s.Item2), Math.Abs(s.Item2), false) : null);
        foreach (var a in anims) a(on);
    }
    static DoubleAnimation Loop(double a, double b, double seconds, bool back, double delay = 0) {
        var d = new DoubleAnimation(a, b, TimeSpan.FromSeconds(seconds)) { RepeatBehavior = RepeatBehavior.Forever, AutoReverse = back, BeginTime = TimeSpan.FromSeconds(-delay) };
        Timeline.SetDesiredFrameRate(d, 20);
        return d;
    }

    // circulo magico, livro de feiticos, raios e faiscas
    void Magic(bool big) {
        fx.Children.Clear(); anims.Clear();
        spin.Clear();
        double cx = big ? 880 : 1090, cy = big ? 350 : 610, k = big ? 1 : .45;
        var ring = new Canvas { RenderTransform = new ScaleTransform(k, k) }; At(fx, ring, cx, cy);
        for (int n = 0; n < 2; n++) {
            var c = new Canvas { CacheMode = new BitmapCache(k) }; var rt = new RotateTransform(); c.RenderTransform = rt; ring.Children.Add(c);
            double r = n == 0 ? 270 : 205;
            c.Children.Add(Shape(new EllipseGeometry(new Point(), r, r), null, Br(Gold, .55), 3));
            c.Children.Add(Shape(new EllipseGeometry(new Point(), r - 34, r - 34), null, Br(Cyan, .45), 2));
            for (int i = 0; i < (n == 0 ? 28 : 20); i++) {   // glifos inventados
                var p = new StreamGeometry();
                using (var s = p.Open()) {
                    s.BeginFigure(new Point(rnd.Next(-8, 9), -11), false, false);
                    for (int j = 0; j < 3; j++) s.LineTo(new Point(rnd.Next(-9, 10), -7 + j * 9), true, false);
                }
                var g = Shape(p, null, Br(Cream, .75), 2.6);
                var t = new TransformGroup(); t.Children.Add(new TranslateTransform(0, -r + 17)); t.Children.Add(new RotateTransform(i * 360.0 / (n == 0 ? 28 : 20)));
                g.RenderTransform = t; c.Children.Add(g);
            }
            if (n == 1) for (int i = 0; i < 2; i++) {
                double o = i * Math.PI / 3, q = 168;
                c.Children.Add(Shape(Poly(q * Math.Sin(o), -q * Math.Cos(o), q * Math.Sin(o + 2.094), -q * Math.Cos(o + 2.094), q * Math.Sin(o + 4.189), -q * Math.Cos(o + 4.189)), null, Br(Gold, .35), 2));
            }
            spin.Add(Tuple.Create(rt, n == 0 ? 70.0 : -50.0));   // negativo: gira ao contrario
        }
        if (big) Book(cx, cy + 40); else Book(cx, cy);
        double[][] bolts = { new double[] { 560, 30, 640, 160, 610, 170, 700, 300, 672, 308, 760, 440 }, new double[] { 1240, 80, 1140, 210, 1172, 222, 1090, 330, 1118, 340, 1050, 450 },
            new double[] { 1200, 640, 1120, 560, 1146, 548, 1070, 480 } };
        for (int b = 0; b < (big ? 3 : 1); b++) {
            var pts = new PointCollection(); var d = bolts[big ? b : 2];
            for (int i = 0; i < d.Length; i += 2) pts.Add(new Point(d[i], d[i + 1]));
            var c = new Canvas { Opacity = .12 };
            c.Children.Add(new Polyline { Points = pts, Stroke = Br(Cyan, .4), StrokeThickness = 16, StrokeLineJoin = PenLineJoin.Miter });
            c.Children.Add(new Polyline { Points = pts, Stroke = Br(Cyan), StrokeThickness = 6 });
            c.Children.Add(new Polyline { Points = pts, Stroke = Brushes.White, StrokeThickness = 2 });
            fx.Children.Add(c);
            int delay = b;
            anims.Add(on => {
                if (!on) { c.BeginAnimation(OpacityProperty, null); return; }
                var f = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever, Duration = TimeSpan.FromSeconds(3.4 + delay * .9) };
                foreach (var kv in new[] { new[] { 0, .12 }, new[] { .08, 1 }, new[] { .14, .2 }, new[] { .2, .9 }, new[] { .42, .12 } })
                    f.KeyFrames.Add(new LinearDoubleKeyFrame(kv[1], KeyTime.FromTimeSpan(TimeSpan.FromSeconds(kv[0]))));
                Timeline.SetDesiredFrameRate(f, 20); c.BeginAnimation(OpacityProperty, f);
            });
        }
        for (int i = 0; i < (big ? 34 : 14); i++) {
            double x = 520 + rnd.NextDouble() * 730, y = 180 + rnd.NextDouble() * 520, z = 4 + rnd.NextDouble() * 9, t = 4 + rnd.NextDouble() * 6, delay = rnd.NextDouble() * 9;
            var star = Shape(Poly(0, -z, z * .25, -z * .25, z, 0, z * .25, z * .25, 0, z, -z * .25, z * .25, -z, 0, -z * .25, -z * .25), Br(i % 3 == 0 ? Cyan : i % 3 == 1 ? Gold : Cream));
            var move = new TranslateTransform(); star.RenderTransform = move; star.Opacity = .5; At(fx, star, x, y);
            anims.Add(on => {
                move.BeginAnimation(TranslateTransform.YProperty, on ? Loop(0, -150, t, false, delay) : null);
                star.BeginAnimation(OpacityProperty, on ? Loop(0, 1, t / 2, true, delay) : null);
            });
        }
        if (animated) { animated = false; Animate(true); }
    }

    void Book(double x, double y) {
        double k = x > 1000 ? .42 : 1;
        var c = new Canvas { RenderTransform = new ScaleTransform(k, k) }; var lift = new TranslateTransform();
        var holder = new Canvas { RenderTransform = lift }; c.CacheMode = new BitmapCache(1); holder.Children.Add(c); At(fx, holder, x, y);
        var glow = new RadialGradientBrush(Color.FromArgb(230, 255, 250, 210), Color.FromArgb(0, 255, 200, 40));
        At(c, new Ellipse { Width = 440, Height = 300, Fill = glow }, -220, -210);
        c.Children.Add(Shape(Geometry.Parse("M-205,-55 Q-100,-95 0,-42 Q100,-95 205,-55 L222,92 Q110,56 0,112 Q-110,56 -222,92 Z"), new LinearGradientBrush(Red, Color.FromRgb(120, 10, 40), 90), Br(Ink), 7));
        c.Children.Add(Shape(Geometry.Parse("M-190,-68 Q-96,-106 0,-52 L0,92 Q-100,40 -200,70 Z"), Br(Cream), Br(Ink), 4));
        c.Children.Add(Shape(Geometry.Parse("M190,-68 Q96,-106 0,-52 L0,92 Q100,40 200,70 Z"), Br(Color.FromRgb(255, 236, 190)), Br(Ink), 4));
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 6; i++) {
                double yy = -48 + i * 18;
                c.Children.Add(Shape(Geometry.Parse(string.Format(CultureInfo.InvariantCulture, "M{0},{1} Q{2},{3} {4},{5}", side * 168, yy - 6, side * 100, yy - 22, side * 24, yy + 2)),
                    null, Br(Color.FromRgb(150, 60, 40), .75), 4));
            }
        var bolt = Shape(Poly(14, -190, -38, -104, -6, -108, -30, -34, 44, -136, 8, -130, 40, -190), Br(Gold), Br(Ink), 5);
        c.Children.Add(bolt);
        anims.Add(on => lift.BeginAnimation(TranslateTransform.YProperty, on ? Loop(-7, 7, 2.6, true) : null));
    }

    // ---------------------------------------------------------------- telas
    Item Button(string text, double x, double y, double w, double h, double size, Action act, bool primary = false) {
        var c = new Canvas { Width = w, Height = h, Cursor = Cursors.Hand };
        var shape = Poly(22, 0, w, 0, w - 22, h, 0, h);
        At(c, Shape(shape, Br(Ink)), 7, 7);
        var face = Shape(shape, Br(Cream), Br(Ink), 4); c.Children.Add(face);
        var stripe = Shape(Poly(22, 0, 46, 0, 24, h, 0, h), Br(Red)); c.Children.Add(stripe);
        var t = Label(text, size, Br(Ink)); t.FontStyle = FontStyles.Italic; t.Width = w - 40; t.TextAlignment = TextAlignment.Center;
        At(c, t, 26, (h - size * 1.25) / 2);
        var move = new TranslateTransform(); c.RenderTransform = move; At(page, c, x, y);
        var it = new Item { Act = act, View = c, Mark = on => {
            face.Fill = on ? (Brush)new LinearGradientBrush(Gold, Orange, 90) : primary ? new LinearGradientBrush(Color.FromRgb(255, 240, 160), Gold, 90) : (Brush)Br(Cream);
            move.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(on ? 18 : 0, TimeSpan.FromMilliseconds(120)));
        } };
        Hook(it);
        return it;
    }
    void Hook(Item it) {
        int n = items.Count; items.Add(it);
        it.View.MouseEnter += (o, e) => { index = n; Mark(); };
        if (it.Act != null) it.View.MouseLeftButtonUp += (o, e) => { index = n; it.Act(); };
    }
    Item Row(string key, double y) {
        const double x = 70, w = 700;
        var c = new Canvas { Width = w, Height = 62, Background = Brushes.Transparent, Cursor = Cursors.Hand };
        var face = Shape(Poly(16, 0, w, 0, w - 16, 62, 0, 62), Br(Ink, .8), Br(Cream, .35), 2); c.Children.Add(face);
        var name = Label(Text.Of(key), 23, Br(Cream)); At(c, name, 36, 17);
        var val = Label(Text.Of("v." + key + "." + cfg.Get(key)), 24, Br(Gold)); val.Width = 260; val.TextAlignment = TextAlignment.Center; At(c, val, 390, 16);
        Action<int> step = d => {
            var all = Settings.Allowed[key]; int i = Array.IndexOf(all, cfg.Get(key));
            cfg.Set(key, all[(i + d + all.Length) % all.Length]);
            Text.Lang = cfg.Lang; notice = cfg.Save() ? null : Text.Of("nosave");
            int keep = index; Show(screen); index = keep; Mark();
            if (key == "perfil" && cfg.Profile != "original" && !game.HasTextures(cfg)) Show("resources");
        };
        for (int d = -1; d <= 1; d += 2) {
            var arrow = new Canvas { Width = 40, Height = 40, Background = Brushes.Transparent };
            arrow.Children.Add(Shape(d < 0 ? Poly(26, 8, 10, 20, 26, 32) : Poly(14, 8, 30, 20, 14, 32), Br(Gold), Br(Ink), 2));
            int dd = d; arrow.MouseLeftButtonUp += (o, e) => { e.Handled = true; step(dd); };
            At(c, arrow, d < 0 ? 350 : 650, 11);
        }
        At(page, c, x, y);
        var it = new Item { Step = step, Act = () => step(1), View = c, Mark = on => {
            face.Fill = on ? Br(Color.FromRgb(90, 34, 150), .96) : Br(Ink, .8); face.Stroke = on ? Br(Gold) : Br(Cream, .35); face.StrokeThickness = on ? 4 : 2;
        } };
        Hook(it);
        return it;
    }

    void Header(string text) { At(page, Title3D(text, 62, Gold, Orange, 4), 70, 44); }
    void Hint(double x, double y, double w, string text, double size = 18) {
        var t = Label(text, size, Br(Cream), Body, false); t.Width = w; t.TextWrapping = TextWrapping.Wrap; t.LineHeight = size * 1.5; At(page, t, x, y);
    }
    void Glyph(double x, double y, string style, bool confirm) {   // o simbolo de confirmar / voltar
        var e = new Grid { Width = 30, Height = 30 };
        e.Children.Add(new Ellipse { Fill = Br(style == "xbox" ? Color.FromRgb(30, 32, 38) : Cream), Stroke = Br(Ink), StrokeThickness = 2 });
        string t = style == "xbox" ? (confirm ? "A" : "B") : (confirm ? "✕" : "○");
        var col = style == "xbox" ? (confirm ? Color.FromRgb(108, 214, 74) : Color.FromRgb(240, 74, 74)) : (confirm ? Color.FromRgb(60, 104, 204) : Color.FromRgb(214, 52, 66));
        var l = Label(t, 18, Br(col)); l.HorizontalAlignment = HorizontalAlignment.Center; l.VerticalAlignment = VerticalAlignment.Center; e.Children.Add(l);
        At(page, e, x, y);
    }

    void Show(string name) {
        bool changed = name != screen || page.Children.Count == 0;
        screen = name; page.Children.Clear(); items.Clear(); index = 0; padText = null;
        if (changed || fx.Children.Count == 0) { Magic(name == "home"); band.X = name == "home" ? 0 : 420; }
        if (name == "home") {
            var logo = new Canvas { RenderTransform = new RotateTransform(-4) };
            logo.Children.Add(Title3D("MAMODO", 96, Color.FromRgb(255, 240, 90), Orange, 5));
            At(logo, Title3D("BATTLES", 96, Color.FromRgb(255, 240, 90), Orange, 5), 26, 90);
            At(logo, Shape(Poly(18, 0, 330, 0, 312, 42, 0, 42), Br(Red), Br(Cream), 3), 74, 202);
            var rc = Label("R E C O M P I L E D", 24, Br(Cream)); rc.FontStyle = FontStyles.Italic; At(logo, rc, 122, 207);
            At(page, logo, 58, 48);
            string[] ids = { "play", "settings", "language", "controls", "credits", "exit" };
            Button(Text.Of("play"), 56, 336, 340, 76, 42, Play, true);
            for (int i = 1; i < ids.Length; i++) {
                string id = ids[i];
                Button(Text.Of(id), 60 - i * 5, 370 + i * 52, 300, 42, 21, () => { homeIndex = index; if (id == "exit") Close(); else Show(id); });
            }
            var tag = Label(Text.Of("tagline"), 22, Br(Cream)); tag.Width = 640; tag.TextAlignment = TextAlignment.Center; tag.FontStyle = FontStyles.Italic; At(page, tag, 560, 590);
            var sum = Label(string.Join("   ◆   ", new[] { Text.Of("v.idioma." + cfg.Lang), Text.Of("v.perfil." + cfg.Profile), Text.Of("v.botoes." + cfg.Buttons) }), 17, Br(Gold));
            sum.Width = 640; sum.TextAlignment = TextAlignment.Center; At(page, sum, 560, 628);
            index = homeIndex;
        } else {
            Header(Text.Of(name == "resources" ? "r.title" : name));
            if (name == "resources") ResourcesPage();
            else if (name == "settings") {
                string[] keys = { "perfil", "resolucao", "tela", "proporcao", "vsync" };
                for (int i = 0; i < keys.Length; i++) Row(keys[i], 146 + i * 72);
                Button(Text.Of("resources"), 420, 590, 350, 50, 22, () => Show("resources"));
            } else if (name == "language") Row("idioma", 150);
            else if (name == "controls") {
                Row("botoes", 146);
                Glyph(96, 300, cfg.Buttons, true); Glyph(132, 300, cfg.Buttons, false);
                Hint(180, 301, 580, Text.Of("confirmkeys"), 19);
                padText = Label(PadLine(), 17, Br(Cyan), Body); At(page, padText, 96, 350);
                Hint(96, 392, 660, Text.Of("keyboard"), 17);
            } else {
                At(page, Shape(Poly(24, 0, 790, 0, 766, 420, 0, 420), Br(Ink, .84), Br(Gold), 3), 60, 140);
                Hint(96, 166, 720, Text.Of("credits.body"), 17);
            }
            if (name != "resources") Button(Text.Of("back"), 70, 590, 250, 50, 24, Back);
        }
        var ver = Label("v0.0.10", 16, Br(Cream, .8)); At(page, ver, 1170, 684);
        var close = new Border { Width = 44, Height = 32, Background = Br(Ink, .7), BorderBrush = Br(Cream, .6), BorderThickness = new Thickness(2), Cursor = Cursors.Hand,
            Child = new TextBlock { Text = "×", FontSize = 20, Foreground = Br(Cream), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
        close.MouseLeftButtonUp += (o, e) => Close(); At(page, close, 1218, 14);   // so mouse
        // rodape com os botoes escolhidos
        double fy = 678;
        Glyph(56, fy, cfg.Buttons, true); At(page, Label(Text.Of("confirm"), 16, Br(Cream)), 92, fy + 5);
        Glyph(210, fy, cfg.Buttons, false); At(page, Label(Text.Of("back"), 16, Br(Cream)), 246, fy + 5);
        if (notice != null) Banner(notice);
        Mark();
        if (changed) { page.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220))); }
    }

    // ---------------------------------------------------------------- remaster
    static string Gb(long b) { return b >= 1L << 30 ? (b / (double)(1L << 30)).ToString("0.0") + " GB" : (b / (double)(1L << 20)).ToString("0") + " MB"; }
    void Line(int i, string name, string value) {
        At(page, Label(name, 19, Br(Cream), Body, false), 96, 160 + i * 40);
        var v = Label(value, 20, Br(Gold)); v.Width = 280; v.TextAlignment = TextAlignment.Right; At(page, v, 500, 159 + i * 40);
    }
    void ResourcesPage() {
        At(page, Shape(Poly(24, 0, 750, 0, 726, 420, 0, 420), Br(Ink, .84), Br(Gold), 3), 60, 146);
        barFill = null; barText = null;
        if (!res.Busy) res.Target = Mamodo.Resources.PackOf(cfg.Profile);
        string packName = Text.Of("v.perfil." + (res.Target == "hd" ? "hd" : "4k"));
        if (res.Busy) {
            At(page, Label(packName, 26, Br(Gold)), 96, 176); Hint(96, 214, 670, Text.Of("r.p." + res.Target), 16);
            barText = Label("", 20, Br(Cream)); At(page, barText, 96, 262);
            At(page, new Rectangle { Width = 680, Height = 34, Fill = Br(Ink), Stroke = Br(Cream), StrokeThickness = 3 }, 96, 300);
            barFill = new Rectangle { Height = 24, Width = 0, Fill = new LinearGradientBrush(Gold, Orange, 0) }; At(page, barFill, 101, 305);
            Button(Text.Of("r.pause"), 70, 590, 270, 50, 24, () => { res.Stop(false); Show("resources"); });
            Button(Text.Of("r.cancel"), 370, 590, 270, 50, 24, () => { res.Stop(true); Show("resources"); });
            OnProgress(); return;
        }
        if (res.Installed) {
            Hint(96, 330, 670, res.Error != null ? res.Error : Text.Of("r.p." + res.Target) + (res.Removable ? "" : " " + Text.Of("r.local")), 16);
            if (res.Outdated) Line(3, Text.Of("r.download"), Gb(res.ToDownload()));   // o tamanho aparece antes de autorizar
            Line(0, Text.Of("r.installed") + ": " + packName, Gb(res.PackSize()));
            long temp = res.TempSize();
            Line(1, Text.Of("r.temp"), Gb(temp));
            Line(2, Text.Of("r.free"), Gb(res.Free()));
            double x = 70;
            if (res.Outdated) { Button(Text.Of("r.update"), x, 530, 300, 50, 21, () => { res.Start(); progress.Start(); Show("resources"); }, true); }
            if (temp > 0) { Button(Text.Of("r.clean"), x, 590, 300, 50, 21, () => { res.CleanTemp(); Show("resources"); }); x += 320; }
            if (res.Removable) { Button(Text.Of(confirmRemove ? "r.confirm" : "r.remove"), x, 590, 290, 50, 21, () => {
                if (confirmRemove) res.Remove();
                confirmRemove = !confirmRemove; Show("resources"); }); x += 310; }
            Button(Text.Of("back"), x, 590, 200, 50, 24, Back);
            return;
        }
        var sizes = res.Sizes(); long down = res.ToDownload(), free = res.Free(), packed, temps, env, raw, minutes;
        sizes.TryGetValue("pacote_compactado", out packed); sizes.TryGetValue("pacote_gravado", out raw); sizes.TryGetValue("temporarios", out temps);
        sizes.TryGetValue("ambiente", out env); sizes.TryGetValue("minutos", out minutes);
        if (File.Exists(System.IO.Path.Combine(game.Root, @"recursos\venv\pronto.ok"))) env = 0;   // ja instalado nao ocupa de novo
        if (res.Target == "ultimate") {   // instalacao incremental: com o HD pronto so faltam as cartas
            long p2, r2, t2, m2; sizes.TryGetValue("ultimate_compactado", out p2); sizes.TryGetValue("ultimate_gravado", out r2);
            sizes.TryGetValue("ultimate_temporarios", out t2); sizes.TryGetValue("ultimate_minutos", out m2);
            if (res.HdInstalled) { packed = p2; raw = r2; temps = t2; minutes = m2; } else { packed += p2; raw += r2; }
        }
        long need = down + env + temps + raw;
        Line(0, Text.Of("r.pack"), packName);
        Line(1, Text.Of("r.download"), Gb(down));
        Line(2, Text.Of("r.need"), Gb(need));
        Line(3, Text.Of("r.after"), Gb(packed));
        Line(4, Text.Of("r.free"), Gb(free));
        Line(5, Text.Of("r.time"), string.Format(Text.Of("r.minutes"), minutes));
        string why = !res.Available ? "r.kit" : !File.Exists(System.IO.Path.Combine(game.Root, @"tools\ps2-native-recomp\games\gash2\disc.iso")) ? "r.base"
            : !Mamodo.Resources.HasNvidia ? "r.gpu" : free >= 0 && free < need ? "r.space" : null;
        Hint(96, 404, 670, res.Error != null ? res.Error : why != null ? Text.Of(why) : Text.Of("r.p." + res.Target) + " " + Text.Of("r.note"), 15);
        if (why == null) Button(Text.Of(res.Started ? "r.resume" : "r.go"), 70, 590, 340, 50, 23, () => { res.Start(); progress.Start(); Show("resources"); }, true);
        Button(Text.Of("r.cancel"), why == null ? 440 : 70, 590, 250, 50, 24, () => {
            if (!res.Installed) { cfg.Set("perfil", res.HdInstalled ? "hd" : "original"); cfg.Save(); }
            Show("home"); });
    }
    void OnProgress() {
        if (!res.Busy) { progress.Stop(); if (screen == "resources") Show("resources"); else if (res.Installed) Warn(Text.Of("r.installed")); return; }
        if (screen != "resources" || barText == null) return;
        double f = res.Total > 0 ? Math.Min(1.0, res.Done / (double)res.Total) : 0;
        barText.Text = Text.Of("s." + res.Stage) + (res.Total > 0 ? "   " + (f * 100).ToString("0") + "%" : "…");
        double rate = res.Rate();   // velocidade e tempo restante so quando dao para medir
        if (rate > 0 && res.Total > 0) {
            var left = TimeSpan.FromSeconds((res.Total - res.Done) / rate);
            barText.Text += "   " + (res.Stage == "baixar" ? (rate / (1 << 20)).ToString("0.0") + " MB/s   " : "")
                + string.Format(Text.Of("r.left"), left.TotalMinutes >= 1 ? Math.Ceiling(left.TotalMinutes) + " min" : Math.Ceiling(left.TotalSeconds) + " s");
        }
        barFill.Width = 670 * f;
    }

    // explicacao da linha marcada
    TextBlock help;
    void Mark() {
        for (int i = 0; i < items.Count; i++) items[i].Mark(i == index);
        if (screen == "home" || screen == "credits" || screen == "resources") return;
        if (help != null) page.Children.Remove(help);
        string key = screen == "settings" ? (index < 5 ? new[] { "perfil", "resolucao", "tela", "proporcao", "vsync" }[index] : "")
            : index == 0 ? (screen == "language" ? "idioma" : "botoes") : "";
        if (key == "") return;
        string h = key == "perfil" ? "h.perfil." + cfg.Profile : "h." + key;
        string text = Text.Of(h);
        if (key == "idioma" && game.GameLang(cfg) != cfg.Lang) text = Text.Of("h.notrans");
        if (key == "perfil" && cfg.Profile != "original" && !game.HasTextures(cfg)) text = Text.Of("notex");
        help = Label(text, 18, Br(Cream), Body, false); help.Width = 680; help.TextWrapping = TextWrapping.Wrap;
        At(page, help, 90, screen == "settings" ? 522 : screen == "language" ? 236 : 226);
    }

    void Banner(string text) {
        var b = new Border { Width = 760, Background = Br(Color.FromRgb(120, 8, 36), .97), BorderBrush = Br(Gold), BorderThickness = new Thickness(3),
            Padding = new Thickness(18, 12, 18, 12), CornerRadius = new CornerRadius(6) };
        var t = Label(text, 17, Br(Cream), Body); t.TextWrapping = TextWrapping.Wrap; b.Child = t;
        At(page, b, 470, 70);
    }
    public void Warn(string text) { notice = text; int keep = index; Show(screen); index = keep; Mark(); }

    // ---------------------------------------------------------------- jogo
    void Play() {
        homeIndex = 0;
        if (child != null || checking || game.Running()) { if (!checking) Warn(Text.Of("already")); return; }
        if (res.Busy) { Warn(Text.Of("r.busy")); return; }
        if (cfg.Profile != "original" && !game.HasTextures(cfg)) { Show("resources"); return; }
        var miss = game.Missing(cfg);
        if (miss.Count > 0) { Warn(Text.Of("missing") + "\n\n" + string.Join("\n", miss.ToArray())); return; }
        checking = true; Warn(Text.Of("checking"));
        ThreadPool.QueueUserWorkItem(_ => {
            bool ok = game.DiscOk();
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => {
                checking = false; notice = null;
                if (ok) Start(); else Warn(Text.Of("baddisc"));
            }));
        });
    }
    void Start() {
        Show("home");
        try {
            Directory.CreateDirectory(System.IO.Path.Combine(game.Root, "saves"));
            child = Process.Start(game.Prepare(cfg));
        } catch (Exception e) { child = null; Warn(Text.Of("startfail") + " " + e.Message); return; }
        Animate(false); poll.Stop(); watch.Start();
        WindowState = WindowState.Minimized;
    }
    void OnWatch() {
        if (child == null || !child.HasExited) return;
        int code = child.ExitCode; child = null; watch.Stop();
        WindowState = WindowState.Normal; Activate(); Animate(true); poll.Start();
        Show("home");
        if (code != 0) Warn(Text.Of("crash") + " " + code);
    }

    // ---------------------------------------------------------------- entrada
    string PadLine() { return pad.Name == null ? Text.Of("pad.none") : Text.Of("pad.one") + pad.Name; }
    void Back() { notice = null; if (screen == "home") { index = 0; Mark(); } else { Show("home"); } }
    void Do(int what) {
        if (child != null || items.Count == 0) return;
        if (notice != null && what >= 4) { notice = null; int keep = index; Show(screen); index = keep; Mark(); return; }
        var it = items[index];
        if (what < 2) { index = (index + (what == 0 ? items.Count - 1 : 1)) % items.Count; Mark(); }
        else if (what < 4) { if (it.Step != null) it.Step(what == 2 ? -1 : 1); }
        else if (what == 4) { if (it.Act != null) it.Act(); }
        else Back();
    }
    void OnKey(object o, KeyEventArgs e) {
        int w = e.Key == Key.Up ? 0 : e.Key == Key.Down || e.Key == Key.Tab ? 1 : e.Key == Key.Left ? 2 : e.Key == Key.Right ? 3 :
            e.Key == Key.Enter || e.Key == Key.Space ? 4 : e.Key == Key.Escape || e.Key == Key.Back ? 5 : -1;
        if (w < 0) return;
        e.Handled = true;
        if (e.IsRepeat && w >= 4) return;
        Do(w);
    }
    void OnPad() {
        var list = pad.Poll();
        if (padText != null) padText.Text = PadLine();
        if (!IsActive) return;
        foreach (var w in list) Do(w);
    }

    // ---------------------------------------------------------------- teste: teclas entregues ao mesmo tratamento do teclado
    public void RunKeys(string list) {
        var q = new Queue<string>(list.Split(','));
        var t = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(400) };
        t.Tick += (o, e) => {
            if (q.Count == 0) { t.Stop(); return; }
            string k = q.Dequeue();
            if (k == "." || child != null) return;
            if (k == "Close") { Close(); return; }
            var src = PresentationSource.FromVisual(this);
            if (src != null) OnKey(this, new KeyEventArgs(Keyboard.PrimaryDevice, src, 0, (Key)Enum.Parse(typeof(Key), k)) { RoutedEvent = Keyboard.PreviewKeyDownEvent });
        };
        Loaded += (o, e) => t.Start();
    }

    // ---------------------------------------------------------------- imagens das telas (para conferencia)
    public void Snapshot(string dir) {
        Directory.CreateDirectory(dir);
        foreach (var lang in Settings.Allowed["idioma"]) {
            cfg.Lang = lang; Text.Lang = lang;
            foreach (var s in new[] { "home", "settings", "language", "controls", "credits", "resources" }) {
                Show(s);
                page.BeginAnimation(OpacityProperty, null);
                root.Measure(new Size(W, H)); root.Arrange(new Rect(0, 0, W, H)); root.UpdateLayout();
                var bmp = new RenderTargetBitmap((int)W, (int)H, 96, 96, PixelFormats.Pbgra32); bmp.Render(root);
                var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bmp));
                using (var f = File.Create(System.IO.Path.Combine(dir, lang + "_" + s + ".png"))) png.Save(f);
                if (s == "home" && lang == "en") {   // arte do README: a mesma tela sem o menu
                    foreach (var it in items) it.View.Visibility = Visibility.Hidden;
                    root.UpdateLayout(); bmp = new RenderTargetBitmap((int)W, (int)H, 96, 96, PixelFormats.Pbgra32); bmp.Render(root);
                    png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bmp));
                    using (var f = File.Create(System.IO.Path.Combine(dir, "banner.png"))) png.Save(f);
                }
            }
        }
    }
}

static class Program {
    static string Arg(string[] a, string name) { int i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    [STAThread]
    static int Main(string[] args) {
        string dir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
        string root = Arg(args, "--root") ?? dir;
        var cfg = Settings.Load(Arg(args, "--config") ?? System.IO.Path.Combine(root, @"saves\launcher.ini"));
        foreach (var k in Settings.Allowed.Keys) if (Arg(args, "--" + k) != null) cfg.Set(k, Arg(args, "--" + k));
        var game = new Game(root);
        string report = Arg(args, "--check");
        if (report != null) {   // o que seria executado, sem abrir nada
            var psi = game.Prepare(cfg);
            var keys = psi.EnvironmentVariables.Keys.Cast<string>().Where(k => k.StartsWith("ps2_", StringComparison.OrdinalIgnoreCase)).OrderBy(k => k);
            File.WriteAllLines(report, new[] { "exe=" + psi.FileName, "args=" + psi.Arguments, "faltam=" + string.Join(";", game.Missing(cfg).ToArray()) }
                .Concat(keys.Select(k => k.ToUpperInvariant() + "=" + psi.EnvironmentVariables[k])).ToArray());
            if (args.Contains("--save")) cfg.Save();
            return 0;
        }
        report = Arg(args, "--prepare");
        if (report != null) {   // o mesmo que o botao "Baixar e preparar", sem janela; --pause-after S para pausar apos S segundos
            var res = new Resources(root) { Target = Mamodo.Resources.PackOf(cfg.Profile) }; int pause = int.Parse(Arg(args, "--pause-after") ?? "0"); var clock = Stopwatch.StartNew(); string last = "";
            res.Start();
            while (res.Busy) {
                Thread.Sleep(1000);
                string line = res.Stage + " " + res.Done + " " + res.Total;
                if (line != last) File.AppendAllText(report, (int)clock.Elapsed.TotalSeconds + "s " + line + "\r\n");
                last = line;
                if (pause > 0 && clock.Elapsed.TotalSeconds >= pause) { res.Stop(false); break; }
            }
            File.AppendAllText(report, (int)clock.Elapsed.TotalSeconds + "s fim instalado=" + res.Installed + " pausado=" + (pause > 0 && !res.Installed) + " erro=" + res.Error + "\r\n");
            return res.Error == null ? 0 : 3;
        }
        if (args.Contains("--play")) {   // abre direto com as preferencias salvas
            if (game.Running() || game.Missing(cfg).Count > 0 || !game.DiscOk()) return 2;
            var p = Process.Start(game.Prepare(cfg)); p.WaitForExit(); return p.ExitCode;
        }
        var app = new Application();
        string shots = Arg(args, "--shots");
        if (shots != null) { cfg.Path = System.IO.Path.Combine(shots, "descartado.ini"); new Launcher(cfg, game).Snapshot(shots); return 0; }
        bool mine;
        using (var mutex = new Mutex(true, "MamodoBattlesRecompiledLauncher", out mine)) {
            if (!mine) {
                foreach (var p in Process.GetProcessesByName(Process.GetCurrentProcess().ProcessName))
                    if (p.Id != Process.GetCurrentProcess().Id && p.MainWindowHandle != IntPtr.Zero) { ShowWindow(p.MainWindowHandle, 9); SetForegroundWindow(p.MainWindowHandle); }
                return 1;
            }
            app.DispatcherUnhandledException += (o, e) => { MessageBox.Show(e.Exception.Message, "Mamodo Battles Recompiled"); e.Handled = true; };
            var win = new Launcher(cfg, game);
            if (Arg(args, "--keys") != null) win.RunKeys(Arg(args, "--keys"));
            return app.Run(win);
        }
    }
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
}
}
