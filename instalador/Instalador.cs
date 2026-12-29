// Instalador do Mamodo Battles Recompiled. Leva o kit (so codigo) dentro dele e monta o jogo a partir da copia do usuario.
// So instala ferramentas pelo winget se o usuario marcar a opcao. Uso normal: dois cliques.
// Testes: --dir pasta --iso arquivo --start --close --no-shortcuts --shot f.png   |   --uninstall [--quiet]
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

[assembly: AssemblyTitle("Mamodo Battles Recompiled Setup")]
[assembly: AssemblyVersion("0.0.10.0")]
[assembly: AssemblyFileVersion("0.0.10.0")]

namespace Mamodo {

public class Falha : Exception { public Falha(string m) : base(m) { } }

public static class Instalar {
    public const string Versao = "0.0.10", Marca = "instalado.txt", Sha1 = "4e67651da723fbfd0cd06f8933093f11025a4c12";
    const string Chave = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\MamodoBattlesRecompiled";
    public const string Nome = "Mamodo Battles Recompiled";
    static readonly int lang = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pt" ? 0 : CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja" ? 2 : 1;
    public static string T(string pt, string en, string ja) { return lang == 0 ? pt : lang == 2 ? ja : en; }

    public static volatile bool Parar; static Process filho;
    public static Action<string, double> Etapa = (s, f) => { };   // f < 0: sem medida
    public static StreamWriter Log;
    static void Linha(string s) { lock (Chave) if (Log != null) { Log.WriteLine(s); Log.Flush(); } }

    // ---- ferramentas
    static readonly string[][] Ferramentas = {
        new[] { "git", "Git.Git", "Git" }, new[] { "python", "Python.Python.3.12", "Python 3.12" }, new[] { "cmake", "Kitware.CMake", "CMake" },
        new[] { "ninja", "Ninja-build.Ninja", "Ninja" }, new[] { "clang", "MartinStorsjo.LLVM-MinGW.UCRT", "LLVM-MinGW" } };
    static string caminho;   // PATH usado nesta instalacao
    static void LePath() {   // o PATH do registro ja tem o que o winget acabou de instalar
        var l = new List<string>();
        foreach (var p in new[] { Environment.GetEnvironmentVariable("PATH"), Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.Machine), Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.User) })
            foreach (var d in (p ?? "").Split(';')) { var x = Environment.ExpandEnvironmentVariables(d.Trim().Trim('"')); if (x != "" && !l.Contains(x, StringComparer.OrdinalIgnoreCase)) l.Add(x); }
        // o "python" da pasta WindowsApps pode ser so um atalho para a loja: fica por ultimo
        caminho = string.Join(";", l.OrderBy(x => x.EndsWith(@"\WindowsApps", StringComparison.OrdinalIgnoreCase) ? 1 : 0));
        string py = Saida("py", "-3.12 -c \"import sys;print(sys.executable)\"");
        if (File.Exists(py)) caminho = Path.GetDirectoryName(py) + ";" + caminho;
    }
    static string Acha(string exe) {
        foreach (var d in caminho.Split(';')) try { var f = Path.Combine(d, exe + ".exe"); if (File.Exists(f)) return f; } catch (ArgumentException) { }
        return null;
    }
    static string Saida(string exe, string args) {
        string f = Acha(exe); if (f == null) return "";
        try {
            var psi = new ProcessStartInfo(f, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            psi.EnvironmentVariables["PATH"] = caminho;
            using (var p = Process.Start(psi)) { p.ErrorDataReceived += (o, e) => { }; p.BeginErrorReadLine(); string s = p.StandardOutput.ReadToEnd().Trim(); p.WaitForExit(); return p.ExitCode == 0 ? s : ""; }
        } catch (Exception) { return ""; }
    }
    public static List<string[]> Faltam() {
        LePath();
        return Ferramentas.Where(t => t[0] == "python" ? Saida("python", "-c \"import sys;print(sys.version_info[:2]==(3,12))\"") != "True" : Acha(t[0]) == null).ToList();
    }

    static int Roda(string exe, string args, string dir, Action<string> linha) {
        var psi = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true, WorkingDirectory = dir };
        psi.EnvironmentVariables["PATH"] = caminho; psi.EnvironmentVariables["GIT_TERMINAL_PROMPT"] = "0";
        DataReceivedEventHandler h = (o, e) => { if (e.Data == null) return; Linha(e.Data); if (linha != null) linha(e.Data); };
        using (var p = new Process { StartInfo = psi }) {
            p.OutputDataReceived += h; p.ErrorDataReceived += h; p.Start(); p.StandardInput.Close(); filho = p; p.BeginOutputReadLine(); p.BeginErrorReadLine();
            if (Parar) Cancela();
            p.WaitForExit(); filho = null; Vivo(); return p.ExitCode;
        }
    }
    static void Vivo() { if (Parar) throw new OperationCanceledException(); }
    public static void Cancela() {
        Parar = true; var p = filho;
        try { if (p != null && !p.HasExited) Process.Start(new ProcessStartInfo("taskkill", "/T /F /PID " + p.Id) { UseShellExecute = false, CreateNoWindow = true }).WaitForExit(); } catch (Exception) { }
    }

    // ---- conferencias antes de comecar; null = tudo certo
    public static string Problema(string dir, string iso) {
        if (!Regex.IsMatch(dir, @"^[A-Za-z]:\\[\x21-\x7E]+$") || dir.IndexOfAny("*?\"<>|&%^'()[];,=!`$".ToCharArray()) >= 0)
            return T("Escolha uma pasta sem espaços nem acentos no caminho, por exemplo C:\\Games\\Mamodo.", "Choose a folder without spaces or accents in its path, for example C:\\Games\\Mamodo.", "空白や全角文字を含まないフォルダーを選んでください（例: C:\\Games\\Mamodo）。");
        if (File.Exists(dir) || Directory.Exists(dir) && Directory.EnumerateFileSystemEntries(dir).Any(x => Path.GetFileName(x) != "saves") && !File.Exists(Path.Combine(dir, Marca)))
            return T("Essa pasta já tem outros arquivos. Escolha uma pasta vazia ou nova.", "That folder already has other files. Choose an empty or new one.", "そのフォルダーには他のファイルがあります。空のフォルダーを選んでください。");
        if (!File.Exists(iso)) return T("Escolha a imagem de disco (.iso) da sua cópia do jogo.", "Choose the disc image (.iso) of your own copy of the game.", "お持ちのゲームのディスクイメージ（.iso）を選んでください。");
        try { if (new DriveInfo(Path.GetPathRoot(dir)).AvailableFreeSpace < 5L << 30) return T("São necessários 5 GB livres nesse disco.", "5 GB of free space are needed on that drive.", "そのドライブに5GBの空き容量が必要です。"); }
        catch (Exception) { return T("Esse disco não está disponível.", "That drive is not available.", "そのドライブは使用できません。"); }
        return null;
    }

    public static void Tudo(string dir, string iso, bool winget, bool atalhos) {
        Etapa(T("Conferindo a sua cópia do jogo", "Checking your copy of the game", "ゲームのコピーを確認しています"), 0);
        using (var h = SHA1.Create()) using (var f = new FileStream(iso, FileMode.Open, FileAccess.Read, FileShare.Read)) {
            var b = new byte[1 << 22]; int n; long feito = 0;
            while ((n = f.Read(b, 0, b.Length)) > 0) { Vivo(); h.TransformBlock(b, 0, n, null, 0); feito += n; Etapa(null, feito / (double)f.Length); }
            h.TransformFinalBlock(b, 0, 0);
            if (BitConverter.ToString(h.Hash).Replace("-", "").ToLowerInvariant() != Sha1)
                throw new Falha(T("Esta imagem não é a versão suportada: SLPS-25479 (Japão), sem alterações.", "This image is not the supported version: unmodified SLPS-25479 (Japan).", "対応していないイメージです。未改変のSLPS-25479（日本版）が必要です。"));
        }
        foreach (var t in Faltam()) {
            Vivo();
            if (!winget) throw new Falha(T("Falta instalar: ", "Missing tools: ", "不足しているツール: ") + string.Join(", ", Faltam().Select(x => x[2])));
            string w = Acha("winget"); if (w == null) throw new Falha(T("O winget não foi encontrado. Instale o \"Instalador de Aplicativo\" pela Microsoft Store.", "winget was not found. Install \"App Installer\" from the Microsoft Store.", "wingetが見つかりません。Microsoft Storeから「アプリ インストーラー」を入れてください。"));
            Etapa(T("Instalando ", "Installing ", "インストール中: ") + t[2], -1);
            Roda(w, "install -e --id " + t[1] + " --source winget --silent --accept-package-agreements --accept-source-agreements --disable-interactivity", Path.GetTempPath(), null);
        }
        var resto = Faltam();
        if (resto.Count > 0) throw new Falha(T("Não foi possível instalar: ", "Could not install: ", "インストールできませんでした: ") + string.Join(", ", resto.Select(x => x[2])));

        Etapa(T("Copiando os arquivos", "Copying files", "ファイルをコピーしています"), -1);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, Marca), Nome + " " + Versao + "\r\n");   // antes de tudo: uma instalacao interrompida pode ser retomada ou removida
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("kit.zip")) using (var z = new ZipArchive(s, ZipArchiveMode.Read))
            foreach (var e in z.Entries) {
                string alvo = Path.GetFullPath(Path.Combine(dir, e.FullName)); if (!alvo.StartsWith(dir + "\\", StringComparison.OrdinalIgnoreCase)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(alvo));
                try { e.ExtractToFile(alvo, true); }
                catch (IOException) { throw new Falha(T("Feche o jogo e o launcher e tente de novo.", "Close the game and the launcher, then try again.", "ゲームとランチャーを閉じて、もう一度お試しください。")); }
            }
        string eu = Assembly.GetExecutingAssembly().Location, un = Path.Combine(dir, "Desinstalar.exe");
        if (!string.Equals(eu, un, StringComparison.OrdinalIgnoreCase)) File.Copy(eu, un, true);
        Registra(dir, un);

        string ps = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe");
        int cod = Roda(ps, "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + Path.Combine(dir, "preparar.ps1") + "\" -Iso \"" + iso + "\"", dir, l => {
            if (l.StartsWith("Cloning into")) Etapa(T("Baixando a base de código aberto", "Downloading the open-source base", "オープンソースの基盤をダウンロードしています"), -1);
            else if (l.StartsWith("== fetching")) Etapa(T("Baixando componentes", "Downloading components", "部品をダウンロードしています"), -1);
            else if (l.StartsWith("== [6/6]")) Etapa(T("Montando o jogo (a parte mais demorada)", "Building the game (the longest part)", "ゲームをビルドしています（最も時間がかかります）"), -1);
            else if (l.StartsWith("== [")) Etapa(T("Traduzindo o código do jogo", "Translating the game's code", "ゲームのコードを変換しています"), -1);
            else if (l.StartsWith("Desenhando")) Etapa(T("Finalizando", "Finishing", "仕上げています"), -1);
        });
        if (cod != 0 || !File.Exists(Path.Combine(dir, @"builds\v0.0.4\ps2run.exe")) || !File.Exists(Path.Combine(dir, @"localizacao\jp.bin")))
            throw new Falha(T("A montagem falhou. Confira a internet e tente de novo: o que já foi feito é aproveitado.", "The build failed. Check your internet connection and try again: finished work is reused.", "ビルドに失敗しました。接続を確認してもう一度お試しください。完了した部分は再利用されます。"));
        if (atalhos) foreach (var pasta in Atalhos()) Atalho(pasta, Path.Combine(dir, Nome + ".exe"), dir);
        Etapa(T("Pronto!", "Done!", "完了しました！"), 1);
    }

    // ---- atalhos e registro do Windows (so do usuario atual)
    static string[] Atalhos() { return new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.Programs }.Select(p => Path.Combine(Environment.GetFolderPath(p), Nome + ".lnk")).ToArray(); }
    static void Atalho(string lnk, string alvo, string dir) {
        dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); dynamic a = sh.CreateShortcut(lnk);
        a.TargetPath = alvo; a.WorkingDirectory = dir; a.Save();
    }
    static string AlvoDe(string lnk) { dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); return (string)sh.CreateShortcut(lnk).TargetPath; }
    static void Registra(string dir, string un) {
        using (var k = Registry.CurrentUser.CreateSubKey(Chave)) {
            k.SetValue("DisplayName", Nome); k.SetValue("DisplayVersion", Versao); k.SetValue("Publisher", "Mamodo Battles Recompiled (fan project)"); k.SetValue("InstallLocation", dir);
            k.SetValue("DisplayIcon", Path.Combine(dir, Nome + ".exe")); k.SetValue("UninstallString", "\"" + un + "\" --uninstall"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1);
        }
    }
    public static string Anterior() { using (var k = Registry.CurrentUser.OpenSubKey(Chave)) { var d = k == null ? null : k.GetValue("InstallLocation") as string; return d != null && File.Exists(Path.Combine(d, Marca)) ? d : null; } }

    // ---- remocao: so o que o instalador, o preparo e o launcher criam. A pasta saves e qualquer arquivo estranho ficam.
    public static int Remove(string dir, bool quieto) {
        string eu = Assembly.GetExecutingAssembly().Location;
        if (!File.Exists(Path.Combine(dir, Marca))) { if (!quieto) MessageBox.Show(T("Instalação não encontrada.", "Installation not found.", "インストールが見つかりません。"), Nome); return 2; }
        if (!quieto && MessageBox.Show(T("Remover o jogo de\n", "Remove the game from\n", "次の場所からゲームを削除しますか？\n") + dir + T("?\n\nSeus saves ficam na pasta \"saves\". Git, Python e as outras ferramentas não são removidos.",
            "?\n\nYour saves stay in the \"saves\" folder. Git, Python and the other tools are not removed.", "\n\nセーブデータは「saves」フォルダーに残ります。GitやPythonなどのツールは削除されません。"), Nome, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return 1;
        if (eu.StartsWith(dir + "\\", StringComparison.OrdinalIgnoreCase)) {   // o programa aberto nao pode se apagar: continua de uma copia temporaria
            string tmp = Path.Combine(Path.GetTempPath(), "Mamodo-Desinstalar-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".exe"); File.Copy(eu, tmp);
            Process.Start(new ProcessStartInfo(tmp, "--uninstall --quiet --dir \"" + dir + "\"" + (quieto ? "" : " --avisar")) { UseShellExecute = false, WorkingDirectory = Path.GetTempPath() }); return 0;
        }
        Thread.Sleep(800);
        foreach (var p in Process.GetProcesses()) try { if (p.MainModule.FileName.StartsWith(dir + "\\", StringComparison.OrdinalIgnoreCase)) return 3; } catch (Exception) { }
        foreach (var d in new[] { "builds", "tools", "launcher", "mods", "recursos", "localizacao", "ferramentas", "remaster", "docs", "instalador" })
            if (Directory.Exists(Path.Combine(dir, d))) Process.Start(new ProcessStartInfo("cmd.exe", "/d /c rd /s /q \"" + Path.Combine(dir, d) + "\"") { UseShellExecute = false, CreateNoWindow = true }).WaitForExit();
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("kit.zip")) using (var z = new ZipArchive(s, ZipArchiveMode.Read))
            foreach (var n in z.Entries.Where(e => !e.FullName.Contains("/")).Select(e => e.FullName).Concat(new[] { "Desinstalar.exe", "instalacao.log" })) try { File.Delete(Path.Combine(dir, n)); } catch (Exception) { }
        foreach (var a in Atalhos()) try { if (File.Exists(a) && AlvoDe(a).StartsWith(dir + "\\", StringComparison.OrdinalIgnoreCase)) File.Delete(a); } catch (Exception) { }
        bool sobrou = Directory.Exists(Path.Combine(dir, "tools")) || Directory.Exists(Path.Combine(dir, "builds"));
        if (sobrou) return 4;
        File.Delete(Path.Combine(dir, Marca));
        foreach (var d in new[] { Path.Combine(dir, "saves"), dir }) try { if (!Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d); } catch (Exception) { }
        using (var k = Registry.CurrentUser.OpenSubKey(Chave)) if (k == null || !string.Equals(k.GetValue("InstallLocation") as string, dir, StringComparison.OrdinalIgnoreCase)) return 0;
        Registry.CurrentUser.DeleteSubKeyTree(Chave, false); return 0;
    }
}

public class Janela : Window {
    static SolidColorBrush Br(byte r, byte g, byte b) { return new SolidColorBrush(Color.FromRgb(r, g, b)); }
    static readonly Brush Tinta = Br(16, 8, 32), Ouro = Br(255, 214, 40), Creme = Br(255, 246, 222), Vermelho = Br(232, 36, 66), Campo = Br(38, 24, 66);
    static string T(string a, string b, string c) { return Instalar.T(a, b, c); }
    readonly StackPanel form = new StackPanel(), anda = new StackPanel { Visibility = Visibility.Collapsed };
    readonly TextBox dir, iso; readonly CheckBox winget, atalhos; readonly TextBlock aviso, etapa, tempo; readonly ProgressBar barra; readonly Button ir, fim;
    readonly string[] args; bool rodando, pronto; public int Codigo = 1; DateTime inicio;

    static TextBlock Txt(string s, double t, Brush c) { return new TextBlock { Text = s, FontSize = t, Foreground = c, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 4) }; }
    static Button Bot(string s, bool forte) { return new Button { Content = s, FontSize = 16, FontWeight = FontWeights.Bold, Padding = new Thickness(22, 8, 22, 8), Background = forte ? Ouro : Creme, Foreground = Tinta, BorderBrush = Vermelho, BorderThickness = new Thickness(4, 0, 0, 0), HorizontalAlignment = HorizontalAlignment.Left }; }
    TextBox Linha(string rotulo, string valor, RoutedEventHandler procura) {
        form.Children.Add(Txt(rotulo, 15, Creme));
        var g = new DockPanel(); var b = Bot(T("Procurar…", "Browse…", "参照…"), false); b.FontSize = 14; b.Padding = new Thickness(14, 4, 14, 4); b.Margin = new Thickness(8, 0, 0, 0); b.Click += procura; DockPanel.SetDock(b, Dock.Right); g.Children.Add(b);
        var t = new TextBox { Text = valor, FontSize = 15, Padding = new Thickness(6), Background = Campo, Foreground = Creme, CaretBrush = Creme, BorderBrush = Ouro }; System.Windows.Automation.AutomationProperties.SetName(t, rotulo); g.Children.Add(t); form.Children.Add(g); return t;
    }
    static CheckBox Marca(string s) { return new CheckBox { Content = new TextBlock { Text = s, TextWrapping = TextWrapping.Wrap, Foreground = Creme, FontSize = 14 }, Margin = new Thickness(0, 10, 0, 0), VerticalContentAlignment = VerticalAlignment.Center }; }
    public static string Arg(string[] a, string n) { int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    public Janela(string[] a) {
        args = a; Title = Instalar.Nome + " " + Instalar.Versao + " - " + T("Instalação", "Setup", "セットアップ"); Width = 760; SizeToContent = SizeToContent.Height; ResizeMode = ResizeMode.CanMinimize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen; Background = Tinta; FontFamily = new FontFamily("Segoe UI, Yu Gothic UI");
        var raiz = new StackPanel(); Content = raiz;
        var bmp = new BitmapImage(); bmp.BeginInit(); bmp.StreamSource = Assembly.GetExecutingAssembly().GetManifestResourceStream("banner.jpg"); bmp.CacheOption = BitmapCacheOption.OnLoad; bmp.EndInit();
        raiz.Children.Add(new Border { Height = 186, Background = new ImageBrush(bmp) { Stretch = Stretch.UniformToFill, AlignmentY = AlignmentY.Top }, ClipToBounds = true });
        var corpo = new StackPanel { Margin = new Thickness(28, 12, 28, 24) }; raiz.Children.Add(corpo); corpo.Children.Add(form); corpo.Children.Add(anda);

        iso = Linha(T("Sua cópia do jogo: imagem de disco da SLPS-25479 (Japão)", "Your copy of the game: disc image of SLPS-25479 (Japan)", "お持ちのゲーム: SLPS-25479（日本版）のディスクイメージ"), Arg(a, "--iso") ?? "", (o, e) => {
            var d = new OpenFileDialog { Filter = "ISO (*.iso)|*.iso" }; if (d.ShowDialog(this) == true) iso.Text = d.FileName; });
        dir = Linha(T("Instalar em (5 GB livres)", "Install to (5 GB free)", "インストール先（空き容量5GB）"), Arg(a, "--dir") ?? Instalar.Anterior() ?? Path.GetPathRoot(Environment.SystemDirectory) + @"Games\MamodoBattlesRecompiled", (o, e) => {
            using (var d = new System.Windows.Forms.FolderBrowserDialog()) if (d.ShowDialog() == System.Windows.Forms.DialogResult.OK) dir.Text = Path.Combine(d.SelectedPath, "MamodoBattlesRecompiled"); });
        var falta = Instalar.Faltam();
        winget = Marca(T("Baixar e instalar, pelo winget, as ferramentas que faltam, aceitando as licenças delas: ", "Download and install the missing tools with winget, accepting their licenses: ", "不足しているツールをwingetで入れる（各ライセンスに同意）: ") + string.Join(", ", falta.Select(x => x[2])));
        if (falta.Count > 0) form.Children.Add(winget);
        atalhos = Marca(T("Criar atalhos na área de trabalho e no menu Iniciar", "Create desktop and Start menu shortcuts", "デスクトップとスタートメニューにショートカットを作成")); atalhos.IsChecked = !a.Contains("--no-shortcuts"); form.Children.Add(atalhos);
        form.Children.Add(Txt(T("Nenhum arquivo do jogo vem neste instalador. Ele baixa a base de código aberto e monta o jogo aqui, a partir da sua cópia. O remaster é opcional e fica no launcher.",
            "This installer contains no game files. It downloads the open-source base and builds the game here, from your copy. The remaster is optional and lives in the launcher.",
            "このインストーラーにゲームのファイルは含まれません。オープンソースの基盤をダウンロードし、お持ちのコピーからこのPC上でゲームをビルドします。リマスターは任意で、ランチャーから追加できます。"), 13, Creme));
        aviso = Txt("", 15, Ouro); form.Children.Add(aviso);
        ir = Bot(T("Instalar", "Install", "インストール"), true); ir.IsDefault = true; ir.Click += (o, e) => Comeca(); form.Children.Add(ir);

        etapa = Txt("", 20, Ouro); anda.Children.Add(etapa); System.Windows.Automation.AutomationProperties.SetLiveSetting(etapa, System.Windows.Automation.AutomationLiveSetting.Polite);
        barra = new ProgressBar { Height = 22, Maximum = 1, Background = Campo, Foreground = Ouro, BorderBrush = Creme, Margin = new Thickness(0, 8, 0, 8) }; anda.Children.Add(barra);
        tempo = Txt("", 14, Creme); anda.Children.Add(tempo);
        fim = Bot(T("Cancelar", "Cancel", "キャンセル"), false); anda.Children.Add(fim);
        fim.Click += (o, e) => {
            if (pronto) { Process.Start(new ProcessStartInfo(Path.Combine(dir.Text, Instalar.Nome + ".exe")) { WorkingDirectory = dir.Text }); Close(); }
            else { fim.IsEnabled = false; new Thread(Instalar.Cancela).Start(); } };
        Closing += (o, e) => { if (rodando) { e.Cancel = true; if (MessageBox.Show(this, T("Cancelar a instalação?", "Cancel the installation?", "インストールを中止しますか？"), Title, MessageBoxButton.YesNo) == MessageBoxResult.Yes) new Thread(Instalar.Cancela).Start(); } };
        var rel = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; rel.Tick += (o, e) => { if (rodando) { var s = DateTime.Now - inicio; tempo.Text = T("Tempo: ", "Elapsed: ", "経過時間: ") + (int)s.TotalMinutes + ":" + s.Seconds.ToString("00"); } }; rel.Start();
        Loaded += (o, e) => { if (Arg(a, "--shot") != null) Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => { Foto(Arg(a, "--shot")); if (!a.Contains("--start")) Close(); })); if (a.Contains("--start")) { winget.IsChecked = a.Contains("--winget"); Comeca(); } };
    }
    void Foto(string f) {
        var c = (FrameworkElement)Content; var r = new RenderTargetBitmap((int)c.ActualWidth, (int)c.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        var v = new DrawingVisual(); using (var d = v.RenderOpen()) { d.DrawRectangle(Tinta, null, new Rect(0, 0, c.ActualWidth, c.ActualHeight)); d.DrawRectangle(new VisualBrush(c), null, new Rect(0, 0, c.ActualWidth, c.ActualHeight)); } r.Render(v);
        var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(r)); using (var s = File.Create(f)) p.Save(s);
    }
    void Comeca() {
        string d = dir.Text.Trim().TrimEnd('\\'), i = iso.Text.Trim().Trim('"'); bool w = winget.IsChecked == true, at = atalhos.IsChecked == true; dir.Text = d;
        string p = Instalar.Problema(d, i); if (p != null) { Falhou(p); return; }
        aviso.Text = ""; form.Visibility = Visibility.Collapsed; anda.Visibility = Visibility.Visible; fim.IsEnabled = true; rodando = true; Instalar.Parar = false; inicio = DateTime.Now;
        Instalar.Etapa = (s, f) => Dispatcher.BeginInvoke(new Action(() => { if (s != null) etapa.Text = s; barra.IsIndeterminate = f < 0; if (f >= 0) barra.Value = f; }));
        string log = Path.Combine(Path.GetTempPath(), "mamodo-instalacao.log");
        new Thread(() => {
            string erro = null; bool cancelou = false;
            try { Instalar.Log = new StreamWriter(log, false, new UTF8Encoding(false)); Instalar.Tudo(d, i, w, at); }
            catch (OperationCanceledException) { cancelou = true; }
            catch (Falha e) { erro = e.Message; }
            catch (Exception e) { erro = e.Message; }
            if (Instalar.Parar) { cancelou = true; erro = null; }
            try { Instalar.Log.WriteLine(erro ?? (cancelou ? "cancelado" : "pronto")); Instalar.Log.Close(); Instalar.Log = null; if (File.Exists(Path.Combine(d, Instalar.Marca))) File.Copy(log, Path.Combine(d, "instalacao.log"), true); } catch (Exception) { }
            Dispatcher.BeginInvoke(new Action(() => {
                rodando = false;
                if (erro == null && !cancelou) { pronto = true; Codigo = 0; fim.Content = T("Abrir o jogo", "Open the game", "ゲームを開く"); fim.Background = Ouro; }
                else Falhou(cancelou ? T("Instalação cancelada. Se tentar de novo, o que já foi feito é aproveitado.", "Installation canceled. If you try again, finished work is reused.", "中止しました。再試行すると、完了した部分は再利用されます。") : erro + "\n" + T("Registro: ", "Log: ", "ログ: ") + log);
                if (args.Contains("--close")) Close();
            }));
        }) { IsBackground = true }.Start();
    }
    void Falhou(string s) { aviso.Text = s; form.Visibility = Visibility.Visible; anda.Visibility = Visibility.Collapsed; if (args.Contains("--close")) { Console.WriteLine(s); Close(); } }

    [STAThread] public static int Main(string[] a) {
        if (a.Contains("--uninstall")) {
            string d = (Arg(a, "--dir") ?? Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)).TrimEnd('\\'); int c = Instalar.Remove(d, a.Contains("--quiet"));
            if (a.Contains("--avisar")) MessageBox.Show(c == 0 ? T("O jogo foi removido.", "The game was removed.", "ゲームを削除しました。") : T("Não deu para remover tudo. Feche o jogo e o launcher e tente de novo.", "Not everything could be removed. Close the game and the launcher, then try again.", "すべてを削除できませんでした。ゲームとランチャーを閉じて、もう一度お試しください。"), Instalar.Nome);
            return c;
        }
        var j = new Janela(a); new Application().Run(j); return j.Codigo;
    }
}
}
