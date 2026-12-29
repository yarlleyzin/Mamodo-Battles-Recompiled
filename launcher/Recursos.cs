// Gerenciador dos recursos remasterizados: baixa (com retomada e SHA-256), instala o ambiente e gera as texturas no computador do usuario.
// Nada e baixado sem o usuario pedir. Nada do jogo e baixado: as texturas saem da copia dele.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Threading;

namespace Mamodo {

public class Item3 { public string Name, Sha, Url; public long Size; }

public class Resources {
    public readonly string Root;
    public volatile string Stage = "", Error;     // etapa: baixar, instalar, extrair, ampliar, gravar, compactar, pronto
    public long Done, Total;                        // da etapa atual
    public volatile bool Busy;
    volatile bool stop; Process child; Thread worker;
    public Resources(string root) { Root = root; }

    string P(string rel) { return Path.Combine(Root, rel); }
    // dois pacotes: "hd" (cartas em 1536) e "ultimate" (so a camada de 3072 das cartas; o resto e lido do hd, sem repetir nada)
    public string Target = "hd";
    public static string PackOf(string profile) { return profile == "4k" ? "ultimate" : "hd"; }
    public string Pack { get { return P(@"remaster\pacote\" + Target); } }
    static string Stamp(string pack) { return Path.Combine(pack, "instalado.json"); }
    bool Has(string t) { return File.Exists(Stamp(P(@"remaster\pacote\" + t))); }
    public bool Installed { get { return Has(Target) && Has("hd"); } }
    public bool HdInstalled { get { return Has("hd"); } }
    string Note { get { try { return Has(Target) ? File.ReadAllText(Stamp(Pack)) : ""; } catch (IOException) { return ""; } } }
    // so um pacote gerado por aqui pode ser apagado por aqui (ele pode ser refeito)
    public bool Removable { get { return Installed && Note.Contains("gerado localmente"); } }
    public bool Outdated { get {
        long now; Sizes().TryGetValue("versao", out now);
        var m = System.Text.RegularExpressions.Regex.Match(Note, "\"versao\": *(\\d+)");
        return Removable && (m.Success ? long.Parse(m.Groups[1].Value) : 0) < now;
    } }
    public bool Available { get { return File.Exists(P(@"recursos\manifesto.tsv")) && File.Exists(P(@"recursos\gerar_hd.py")) && File.Exists(P(@"recursos\bc7.dll")); } }
    public static bool HasNvidia { get { return File.Exists(Path.Combine(Environment.SystemDirectory, "nvcuda.dll")); } }
    public bool Started { get { return Directory.Exists(P(@"recursos\cache")) || Directory.Exists(P(@"recursos\orig")); } }

    public List<Item3> Manifest() {
        var l = new List<Item3>();
        if (!File.Exists(P(@"recursos\manifesto.tsv"))) return l;
        foreach (var line in File.ReadAllLines(P(@"recursos\manifesto.tsv"))) {
            var c = line.Split('\t');
            // com o HD pronto, o Ultimate so usa o modelo das cartas
            if (c.Length == 4 && HdInstalled && Target == "ultimate" && c[0].StartsWith("modelos/") && !c[0].Contains("anime_6B")) continue;
            if (c.Length == 4) l.Add(new Item3 { Name = c[0], Size = long.Parse(c[1]), Sha = c[2], Url = c[3] });
        }
        return l;
    }
    string Local(Item3 i) {
        string file = i.Name.Substring(i.Name.IndexOf('/') + 1);
        return i.Name.StartsWith("modelos/") ? P(@"recursos\modelos\" + file) : P(@"recursos\cache\pacotes\" + file);
    }
    bool Ready(Item3 i) { var f = new FileInfo(Local(i)); return f.Exists && f.Length == i.Size; }
    public long ToDownload() {
        long n = 0;
        foreach (var i in Manifest()) if (!Ready(i)) { var part = new FileInfo(Local(i) + ".part"); n += i.Size - (part.Exists ? Math.Min(part.Length, i.Size) : 0); }
        return n;
    }
    public Dictionary<string, long> Sizes() {
        var d = new Dictionary<string, long>();
        if (File.Exists(P(@"recursos\tamanhos.tsv")))
            foreach (var line in File.ReadAllLines(P(@"recursos\tamanhos.tsv"))) { var c = line.Split('\t'); long v; if (c.Length >= 2 && long.TryParse(c[1], out v)) d[c[0]] = v; }
        return d;
    }
    public long Free() { try { return new DriveInfo(Path.GetPathRoot(Path.GetFullPath(Root))).AvailableFreeSpace; } catch (Exception) { return -1; } }

    static long DirSize(string d) { return Directory.Exists(d) ? new DirectoryInfo(d).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length) : 0; }
    string[] TempDirs { get { return new[] { P(@"recursos\orig"), P(@"recursos\up"), P(@"recursos\cache"), P(@"recursos\venv") }; } }
    public long TempSize() { return TempDirs.Sum(d => DirSize(d)); }
    public long PackSize() { return DirSize(Pack); }
    // apaga somente as pastas que o proprio gerenciador cria
    public void CleanTemp() {
        if (Busy) return;
        foreach (var d in TempDirs) if (Directory.Exists(d)) Directory.Delete(d, true);
        if (File.Exists(P(@"recursos\lista.pkl"))) File.Delete(P(@"recursos\lista.pkl"));
    }
    // o Ultimate depende do HD: remover o HD leva a camada extra junto. Saves e preferencias ficam em outra pasta.
    public void Remove() {
        if (Busy || !Removable) return;
        string extra = P(@"remaster\pacote\ultimate");
        if (Target == "hd" && Directory.Exists(extra)) Directory.Delete(extra, true);
        Directory.Delete(Pack, true);
    }
    // ritmo da etapa atual (unidades por segundo nos ultimos ~10 s); 0 = ainda nao da para medir
    readonly Queue<KeyValuePair<DateTime, long>> marks = new Queue<KeyValuePair<DateTime, long>>(); string markStage;
    public double Rate() {
        var now = DateTime.UtcNow;
        if (markStage != Stage) { marks.Clear(); markStage = Stage; }
        marks.Enqueue(new KeyValuePair<DateTime, long>(now, Done));
        double span = Stage == "baixar" ? 10 : 90;
        while (marks.Count > 2 && (now - marks.Peek().Key).TotalSeconds > span) marks.Dequeue();
        var first = marks.Peek(); double s = (now - first.Key).TotalSeconds;
        return s < 3 || Done <= first.Value ? 0 : (Done - first.Value) / s;
    }

    public void Start() {
        if (Busy) return;
        Busy = true; stop = false; Error = null; Stage = "baixar"; Done = 0; Total = 1;
        worker = new Thread(Work) { IsBackground = true }; worker.Start();
    }
    // pausar: para e guarda o que ja foi feito. cancelar: tambem descarta o download pela metade.
    public void Stop(bool discard) {
        stop = true;
        var p = child;
        try { if (p != null && !p.HasExited) Process.Start(new ProcessStartInfo("taskkill", "/T /F /PID " + p.Id) { UseShellExecute = false, CreateNoWindow = true }).WaitForExit(); }
        catch (Exception) { }
        if (worker != null) worker.Join(8000);
        if (discard && Directory.Exists(P("recursos")))
            foreach (var f in Directory.GetFiles(P("recursos"), "*.part", SearchOption.AllDirectories)) try { File.Delete(f); } catch (IOException) { }
    }

    void Work() {
        try {
            Download();
            if (!stop) Install();
            if (!stop) Generate();
        } catch (Exception e) { if (!stop) Error = e.Message; }
        Busy = false;
    }

    static string Sha(string path) {
        using (var h = SHA256.Create())
        using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20))
            return BitConverter.ToString(h.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
    }

    public void Download() {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        var all = Manifest();
        if (all.Count == 0) throw new IOException("recursos\\manifesto.tsv");
        Stage = "baixar"; Total = all.Sum(i => i.Size); Done = 0;
        long before = 0;
        foreach (var i in all) {
            if (stop) return;
            string file = Local(i), part = file + ".part";
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            if (!Ready(i) || !File.Exists(file + ".ok")) {
                if (!Ready(i)) {
                    long have = File.Exists(part) ? new FileInfo(part).Length : 0;
                    if (have > i.Size) { File.Delete(part); have = 0; }
                    if (have < i.Size) {
                        var q = (HttpWebRequest)WebRequest.Create(i.Url);
                        q.UserAgent = "Mozilla/5.0"; q.ReadWriteTimeout = 60000;
                        if (have > 0) q.AddRange(have);
                        using (var r = (HttpWebResponse)q.GetResponse()) {
                            if (have > 0 && r.StatusCode != HttpStatusCode.PartialContent) have = 0;   // o servidor nao retoma: recomeca
                            using (var s = r.GetResponseStream())
                            using (var o = new FileStream(part, have > 0 ? FileMode.Append : FileMode.Create)) {
                                var buf = new byte[1 << 17]; int n;
                                while (!stop && (n = s.Read(buf, 0, buf.Length)) > 0) { o.Write(buf, 0, n); have += n; Done = before + have; }
                                if (stop) { q.Abort(); return; }
                            }
                        }
                    }
                    if (new FileInfo(part).Length != i.Size) throw new IOException("Download incompleto: " + i.Name);
                    if (File.Exists(file)) File.Delete(file);
                    File.Move(part, file);
                }
                if (Sha(file) != i.Sha) { File.Delete(file); throw new IOException("SHA-256 nao confere: " + i.Name); }
                File.WriteAllText(file + ".ok", i.Sha);
            }
            before += i.Size; Done = before;
        }
    }

    static string Q(string a) { return "\"" + a + "\""; }
    int Run(string exe, string args, Action<string> line) {
        var psi = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = P("recursos") };
        psi.EnvironmentVariables["PYTHONUTF8"] = "1";
        var last = new Queue<string>();
        DataReceivedEventHandler h = (o, e) => {
            if (e.Data == null) return;
            if (line != null) line(e.Data);
            lock (last) { last.Enqueue(e.Data); if (last.Count > 12) last.Dequeue(); }
        };
        var p = new Process { StartInfo = psi };
        p.OutputDataReceived += h; p.ErrorDataReceived += h;
        p.Start(); child = p; p.BeginOutputReadLine(); p.BeginErrorReadLine();
        p.WaitForExit(); child = null;
        if (p.ExitCode != 0 && !stop) {
            File.WriteAllLines(P(@"recursos\erro.log"), last.ToArray());
            throw new IOException("Codigo " + p.ExitCode + " (recursos\\erro.log)");
        }
        return p.ExitCode;
    }

    public static string FindPython() {
        foreach (var c in new[] { new[] { "py", "-3.12" }, new[] { "python", "" } }) {
            try {
                var p = Process.Start(new ProcessStartInfo(c[0], c[1] + " -c \"import sys;print(sys.executable if sys.version_info[:2]==(3,12) else '')\"")
                    { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true });
                string s = p.StandardOutput.ReadToEnd().Trim(); p.WaitForExit();
                if (File.Exists(s)) return s;
            } catch (Exception) { }
        }
        return null;
    }

    void Install() {
        string py = P(@"recursos\venv\Scripts\python.exe"), mark = P(@"recursos\venv\pronto.ok"), sha = Sha(P(@"recursos\manifesto.tsv"));
        if (File.Exists(mark) && File.ReadAllText(mark) == sha) return;
        Stage = "instalar"; Done = 0; Total = 0;
        string host = FindPython();
        if (host == null) throw new IOException("Python 3.12: winget install -e --id Python.Python.3.12");
        Run(host, "-m venv " + Q(P(@"recursos\venv")), null);
        if (stop) return;
        var wheels = Manifest().Where(i => i.Name.StartsWith("pacotes/")).Select(i => Q(Local(i))).ToArray();
        Run(py, "-m pip install --no-index --no-deps --disable-pip-version-check " + string.Join(" ", wheels), null);
        if (!stop) File.WriteAllText(mark, sha);
    }

    void Generate() {
        Stage = "extrair"; Done = 0; Total = 0;
        Run(P(@"recursos\venv\Scripts\python.exe"), "-u " + Q(P(@"recursos\gerar_hd.py")) + " --pacote " + Target, line => {
            var c = line.Split(' '); long a, b;
            if (c.Length == 4 && c[0] == "@@" && long.TryParse(c[2], out a) && long.TryParse(c[3], out b)) { Stage = c[1]; Done = a; Total = b; }
        });
        if (!stop && !Installed) throw new IOException("recursos\\erro.log");
    }
}
}
