// Mamodo Battles Recompiled Launcher - configuracoes, textos e inicio do jogo (mesmas variaveis e argumentos do Jogar-v0.0.4.cmd)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Mamodo {

public class Settings {
    public string Lang, Profile = "4k", Buttons = "dualsense", Screen = "full", Aspect = "16x9", VSync = "auto", Res = "auto";
    public string Path;
    public static readonly Dictionary<string, string[]> Allowed = new Dictionary<string, string[]> {
        { "idioma", new[] { "ptbr", "en", "jp" } }, { "perfil", new[] { "original", "hd", "4k" } },
        { "botoes", new[] { "dualsense", "xbox", "ps2" } }, { "tela", new[] { "full", "window" } },
        { "proporcao", new[] { "16x9", "4x3" } }, { "vsync", new[] { "auto", "on", "off" } },
        { "resolucao", new[] { "auto", "2", "3", "4", "6" } } };

    public string Get(string k) {
        switch (k) { case "idioma": return Lang; case "perfil": return Profile; case "botoes": return Buttons; case "tela": return Screen;
            case "proporcao": return Aspect; case "vsync": return VSync; default: return Res; }
    }
    public void Set(string k, string v) {
        if (!Allowed.ContainsKey(k) || !Allowed[k].Contains(v)) return;
        switch (k) { case "idioma": Lang = v; break; case "perfil": Profile = v; break; case "botoes": Buttons = v; break; case "tela": Screen = v; break;
            case "proporcao": Aspect = v; break; case "vsync": VSync = v; break; default: Res = v; break; }
    }
    public static Settings Load(string path) {
        var s = new Settings { Path = path };
        string c = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        s.Lang = c == "pt" ? "ptbr" : c == "ja" ? "jp" : "en";
        try {
            if (File.Exists(path))
                foreach (var line in File.ReadAllLines(path, Encoding.UTF8)) {
                    int i = line.IndexOf('=');
                    if (i > 0) s.Set(line.Substring(0, i).Trim(), line.Substring(i + 1).Trim());
                }
        } catch (IOException) { } catch (UnauthorizedAccessException) { }
        return s;
    }
    public bool Save() {
        try {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
            var text = string.Join("\r\n", Allowed.Keys.Select(k => k + "=" + Get(k)).ToArray()) + "\r\n";
            File.WriteAllText(Path + ".tmp", text, new UTF8Encoding(false));
            if (File.Exists(Path)) File.Replace(Path + ".tmp", Path, null); else File.Move(Path + ".tmp", Path);
            return true;
        } catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; }
    }
}

public class Game {
    public readonly string Root;
    public Game(string root) { Root = root; }
    string P(string rel) { return Path.Combine(Root, rel); }
    public string BuildDir { get { return P(@"builds\v0.0.4"); } }
    public bool HasTextures(Settings s) {
        return File.Exists(P(@"remaster\pacote\hd\instalado.json")) && (s.Profile != "4k" || File.Exists(P(@"remaster\pacote\ultimate\instalado.json")));
    }
    public bool HasIcons(string b) { return b == "ps2" || Directory.Exists(P(@"remaster\pacote\" + b)); }

    // as traducoes nao sao distribuidas: sem elas o jogo roda em japones (o launcher continua no idioma escolhido)
    public string GameLang(Settings s) {
        if (s.Lang == "jp") return "jp";
        string f = s.Lang == "ptbr" ? "pt-BR" : "en-US";
        return File.Exists(P(@"localizacao\" + f + ".bin")) && File.Exists(P(@"localizacao\" + f + ".patches")) ? s.Lang : "jp";
    }

    public List<string> Missing(Settings s) {
        var need = new List<string> { @"builds\v0.0.4\ps2run.exe", @"builds\v0.0.4\SLPS_254.79", @"builds\v0.0.4\patches.txt",
            @"builds\v0.0.4\SDL2.dll", @"tools\ps2-native-recomp\games\gash2\disc.iso" };
        if (s.Aspect == "16x9") need.Add(@"localizacao\largo.patches");
        var miss = need.Where(n => !File.Exists(P(n))).ToList();
        if (s.Profile != "original" && !HasTextures(s)) miss.Add(@"remaster\pacote\" + Resources.PackOf(s.Profile) + @"\instalado.json");
        return miss;
    }

    const string DiscSha1 = "4e67651da723fbfd0cd06f8933093f11025a4c12";   // SLPS-25479
    // So a copia original suportada abre. O resultado fica guardado ate o arquivo mudar.
    public bool DiscOk() {
        var disc = new FileInfo(P(@"tools\ps2-native-recomp\games\gash2\disc.iso"));
        if (!disc.Exists) return false;
        string stamp = disc.Length + "|" + disc.LastWriteTimeUtc.Ticks + "|" + DiscSha1, mark = P(@"saves\disco.ok");
        try {
            if (File.Exists(mark) && File.ReadAllText(mark) == stamp) return true;
            using (var sha = System.Security.Cryptography.SHA1.Create())
            using (var f = new FileStream(disc.FullName, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20))
                if (BitConverter.ToString(sha.ComputeHash(f)).Replace("-", "").ToLowerInvariant() != DiscSha1) return false;
        } catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; }
        try { Directory.CreateDirectory(P("saves")); File.WriteAllText(mark, stamp); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        return true;
    }

    static string Q(string a) { return "\"" + a + "\""; }

    public ProcessStartInfo Prepare(Settings s) {
        string exe = P(@"builds\v0.0.4\ps2run.exe");
        string lang = GameLang(s);
        string loc = lang == "ptbr" ? P(@"localizacao\pt-BR") : lang == "en" ? P(@"localizacao\en-US") : P(@"localizacao\jp");
        string patches = lang == "jp" ? P(@"builds\v0.0.4\patches.txt") : loc + ".patches";
        var a = new List<string> { Q(P(@"builds\v0.0.4\SLPS_254.79")), "--disc", "games/gash2/disc.iso", "--game-dir", "games/gash2",
            "--patches", Q(patches), "--quick-dir", Q(P("saves")), "--memcard", Q(P(@"saves\gash2.ps2")), "--window" };
        if (s.Screen == "full") a.Add("--fullscreen");
        if (s.Aspect == "16x9") { a.Add("--widescreen"); a.Add("--widescreen-patches"); a.Add(Q(P(@"localizacao\largo.patches"))); }
        string extra = Environment.GetEnvironmentVariable("GASH_EXTRA");
        if (!string.IsNullOrEmpty(extra)) a.Add(extra);

        var psi = new ProcessStartInfo(exe, string.Join(" ", a.ToArray())) { UseShellExecute = false, CreateNoWindow = true,
            WorkingDirectory = P(@"tools\ps2-native-recomp") };
        var e = psi.EnvironmentVariables;
        foreach (var k in new[] { "PS2_TEX_PACK", "PS2_TEX_PACK_TOP", "PS2_GS_QUALITY", "PS2_PRESENT_MODE", "PS2_SCALE", "PS2_NO_LIMIT", "PS2_GS_DUMP" }) e.Remove(k);
        e["PS2_GS"] = "pcsx2";
        e["PS2_PAD_SWAP_XO"] = "1";
        e.Remove("PS2_DISC_PATCH");
        if (File.Exists(loc + ".bin")) e["PS2_DISC_PATCH"] = loc + ".bin";
        string pack = P(@"remaster\pacote\");
        if (s.Profile != "original") {
            e["PS2_TEX_PACK"] = pack + "hd";
            e["PS2_GS_QUALITY"] = "aniso=16,trilinear=2" + (s.Profile == "4k" ? ",output=7" : "");
        }
        var top = new List<string>();   // os primeiros valem mais
        if (s.Buttons != "ps2" && HasIcons(s.Buttons)) top.Add(pack + s.Buttons);
        if (s.Profile == "4k") top.Add(pack + "ultimate");
        if (s.Profile == "original") { if (top.Count > 0) e["PS2_TEX_PACK"] = top[0]; }
        else if (top.Count > 0) e["PS2_TEX_PACK_TOP"] = string.Join(";", top.ToArray());
        e["PS2_SCALE"] = Scale(s);
        if (s.VSync != "auto") e["PS2_PRESENT_MODE"] = s.VSync == "on" ? "fifo" : "immediate";
        return psi;
    }
    public static string Scale(Settings s) { return s.Res != "auto" ? s.Res : s.Profile == "4k" ? "6" : "3"; }

    // o jogo ja aberto por este diretorio (tambem quando foi aberto pelo .cmd)
    public bool Running() {
        foreach (var p in Process.GetProcessesByName("ps2run")) {
            try { if (p.MainModule.FileName.StartsWith(Root, StringComparison.OrdinalIgnoreCase)) return true; }
            catch (Exception) { return true; }
        }
        return false;
    }
}

public static class Text {
    public static string Lang = "ptbr";
    static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>();
    static void A(string k, string pt, string en, string jp) { T[k] = new[] { pt, en, jp }; }
    public static string Of(string k) { string[] v; return T.TryGetValue(k, out v) ? v[Lang == "en" ? 1 : Lang == "jp" ? 2 : 0] : k; }
    static Text() {
        A("play", "JOGAR", "PLAY", "ゲーム開始");
        A("settings", "Configurações", "Settings", "設定");
        A("language", "Idioma", "Language", "言語");
        A("controls", "Controles", "Controls", "操作");
        A("credits", "Créditos", "Credits", "クレジット");
        A("exit", "Sair", "Exit", "終了");
        A("back", "Voltar", "Back", "戻る");
        A("confirm", "Confirmar", "Confirm", "決定");
        A("change", "Mudar", "Change", "変更");
        A("select", "Escolher", "Select", "選択");
        A("tagline", "Batalhas de mamodos, recompiladas para PC", "Mamodo battles, recompiled for PC", "魔物の戦い、PC向けに再コンパイル");

        A("perfil", "Gráficos", "Graphics", "グラフィック");
        A("resolucao", "Resolução interna", "Internal resolution", "内部解像度");
        A("tela", "Exibição", "Display", "画面モード");
        A("proporcao", "Proporção", "Aspect ratio", "画面比率");
        A("vsync", "VSync", "VSync", "垂直同期");
        A("idioma", "Idioma do launcher e do jogo", "Launcher and game language", "ランチャーとゲームの言語");
        A("botoes", "Desenho dos botões", "Button prompts", "ボタン表示");

        A("v.perfil.original", "Original", "Original", "オリジナル");
        A("v.perfil.hd", "Remastered HD", "Remastered HD", "リマスターHD");
        A("v.perfil.4k", "Ultimate 4K", "Ultimate 4K", "アルティメット4K");
        A("v.resolucao.auto", "Automática", "Automatic", "自動");
        A("v.resolucao.2", "1280×896", "1280×896", "1280×896");
        A("v.resolucao.3", "1920×1344", "1920×1344", "1920×1344");
        A("v.resolucao.4", "2560×1792", "2560×1792", "2560×1792");
        A("v.resolucao.6", "3840×2688", "3840×2688", "3840×2688");
        A("v.tela.full", "Tela cheia", "Fullscreen", "フルスクリーン");
        A("v.tela.window", "Janela", "Window", "ウィンドウ");
        A("v.proporcao.16x9", "16:9", "16:9", "16:9");
        A("v.proporcao.4x3", "4:3", "4:3", "4:3");
        A("v.vsync.auto", "Padrão", "Default", "標準");
        A("v.vsync.on", "Ligado", "On", "オン");
        A("v.vsync.off", "Desligado", "Off", "オフ");
        A("v.idioma.ptbr", "Português (Brasil)", "Português (Brasil)", "Português (Brasil)");
        A("v.idioma.en", "English", "English", "English");
        A("v.idioma.jp", "日本語", "日本語", "日本語");
        A("v.botoes.dualsense", "DualSense", "DualSense", "DualSense");
        A("v.botoes.xbox", "Xbox", "Xbox", "Xbox");
        A("v.botoes.ps2", "PS2 clássico", "Classic PS2", "PS2クラシック");

        A("h.perfil.original", "Texturas do PS2, sem alterações.", "PS2 textures, unchanged.", "PS2のテクスチャそのまま。");
        A("h.perfil.hd", "Texturas em alta e cartas em 1536×1536.", "High resolution textures, 1536×1536 cards.", "高解像度テクスチャ、カード1536×1536。");
        A("h.perfil.4k", "Qualidade máxima: cartas em 3072×3072 e imagem interna em 4K.", "Highest quality: 3072×3072 cards and 4K internal image.", "最高画質：カード3072×3072、内部4K描画。");
        A("h.resolucao", "Automática: 1920×1344, ou 3840×2688 no Ultimate 4K.", "Automatic: 1920×1344, or 3840×2688 on Ultimate 4K.", "自動：1920×1344、4Kでは3840×2688。");
        A("h.tela", "F11 alterna durante o jogo.", "F11 toggles it in game.", "ゲーム中はF11で切替。");
        A("h.proporcao", "16:9 usa a adaptação do projeto. 4:3 é o formato do PS2.", "16:9 uses the project's adaptation. 4:3 is the PS2 format.", "16:9は本作の対応版、4:3はPS2の比率。");
        A("h.vsync", "Padrão: sem cortes na imagem e sem esperar o monitor.", "Default: no tearing, without waiting for the screen.", "標準：ティアリングなし、画面を待たない。");
        A("h.idioma", "A dublagem é sempre a japonesa original.", "Voices are always the original Japanese.", "音声は常にオリジナル日本語です。");
        A("h.notrans", "O pacote desta tradução não está instalado: o jogo vai rodar em japonês.", "This translation pack is not installed: the game will run in Japanese.", "この翻訳パックは未導入のため、ゲームは日本語で動作します。");
        A("h.botoes", "Só muda os desenhos. Os comandos do jogo continuam os mesmos.", "Only the drawings change. Game commands stay the same.", "表示だけが変わります。操作は同じです。");

        A("confirmkeys", "Confirmar: × / A      Voltar: ○ / B", "Confirm: × / A      Back: ○ / B", "決定：× / A　　戻る：○ / B");
        A("keyboard", "Teclado no jogo: setas (menus), WASD (andar), Espaço/Enter = ×, E = ○, mouse = □ e △, Esc = Start. F1 abre o menu para trocar teclas.",
            "In-game keyboard: arrows (menus), WASD (move), Space/Enter = ×, E = ○, mouse = □ and △, Esc = Start. F1 opens the menu to rebind.",
            "ゲーム中のキー：矢印（メニュー）、WASD（移動）、Space/Enter=×、E=○、マウス=□と△、Esc=Start。F1でキー設定。");
        A("pad.none", "Nenhum controle detectado", "No controller detected", "コントローラー未接続");
        A("pad.one", "Controle detectado: ", "Controller detected: ", "接続中：");

        A("running", "Jogo em execução…", "Game running…", "ゲーム実行中…");
        A("already", "O jogo já está aberto.", "The game is already running.", "ゲームはすでに起動しています。");
        A("missing", "Não dá para iniciar: faltam estes arquivos. Veja o LEIAME e prepare o jogo com a sua própria cópia.",
            "Cannot start: these files are missing. See the README and set the game up with your own copy.",
            "起動できません。次のファイルがありません。READMEを確認し、ご自身のコピーで準備してください。");
        A("checking", "Conferindo a sua cópia do jogo…", "Checking your copy of the game…", "ゲームのコピーを確認中…");
        A("baddisc", "O disc.iso não é a cópia original suportada (SLPS-25479). O jogo só abre com ela.",
            "disc.iso is not the supported original copy (SLPS-25479). The game only opens with it.",
            "disc.isoは対応するオリジナル版（SLPS-25479）ではありません。起動できません。");
        A("notex", "As texturas em alta ainda não foram geradas neste computador. Escolha Original ou gere o pacote.",
            "High resolution textures have not been generated on this computer yet. Choose Original or generate the pack.",
            "このPCでは高解像度テクスチャが未生成です。オリジナルを選ぶか生成してください。");
        A("startfail", "O Windows não conseguiu iniciar o jogo:", "Windows could not start the game:", "ゲームを起動できませんでした：");
        A("crash", "O jogo fechou com erro. O registro fica em saves\\logs. Código:", "The game closed with an error. The log is in saves\\logs. Code:", "エラーで終了しました。ログは saves\\logs。コード：");
        A("nosave", "Não foi possível salvar as preferências (pasta sem permissão de escrita).", "Could not save preferences (folder is not writable).", "設定を保存できません（書き込み不可）。");

        A("resources", "Gerenciar remaster", "Manage remaster", "リマスター管理");
        A("r.title", "Remaster", "Remaster", "リマスター");
        A("r.quality", "Qualidade escolhida", "Chosen quality", "選択した画質");
        A("r.download", "Download de ferramentas e modelos", "Tools and models to download", "ツールとモデルのダウンロード");
        A("r.need", "Espaço durante a preparação", "Space during preparation", "準備中に必要な容量");
        A("r.after", "Texturas depois de prontas", "Textures once ready", "完成後のテクスチャ");
        A("r.free", "Espaço livre no computador", "Free space on this computer", "空き容量");
        A("r.time", "Tempo estimado (RTX 4050)", "Estimated time (RTX 4050)", "所要時間の目安（RTX 4050）");
        A("r.minutes", "cerca de {0} min + download", "about {0} min + download", "約{0}分＋ダウンロード");
        A("r.note", "As texturas saem da sua cópia do jogo, sem traduções. Para imagem em 4K com texturas originais: Original e resolução 3840×2688. O modelo AnimeSharp é de uso não comercial (CC BY-NC-SA 4.0).",
            "Textures come from your own copy of the game, untranslated. For a 4K image with the original textures: Original and 3840×2688. The AnimeSharp model is for non-commercial use (CC BY-NC-SA 4.0).",
            "テクスチャはご自身のコピーから生成されます（翻訳なし）。元のテクスチャのまま4K表示するには「オリジナル」と3840×2688を選択。AnimeSharpモデルは非商用（CC BY-NC-SA 4.0）です。");
        A("r.p.hd", "Texturas em alta para o jogo todo; cartas em 1536×1536.", "High resolution textures for the whole game; 1536×1536 cards.", "ゲーム全体の高解像度テクスチャ、カードは1536×1536。");
        A("r.p.ultimate", "Tudo do Remastered HD, com as cartas em 3072×3072.", "Everything in Remastered HD, with 3072×3072 cards.", "リマスターHDの全内容に、3072×3072のカードを追加。");
        A("r.pack", "Pacote", "Pack", "パック");
        A("r.update", "Atualizar", "Update", "更新");
        A("r.local", "Pacote completo feito neste computador, com traduções. O launcher não consegue refazê-lo, então não o remove.", "Full pack made on this computer, with translations. The launcher cannot rebuild it, so it does not remove it.", "このPCで作成した翻訳入りの完全パックです。ランチャーでは再作成できないため、削除しません。");
        A("r.left", "faltam {0}", "{0} left", "残り{0}");
        A("r.go", "Baixar e preparar", "Download and prepare", "ダウンロードして準備");
        A("r.resume", "Retomar", "Resume", "再開");
        A("r.cancel", "Cancelar", "Cancel", "キャンセル");
        A("r.pause", "Pausar", "Pause", "一時停止");
        A("r.installed", "Pacote instalado", "Pack installed", "パック導入済み");
        A("r.remove", "Remover", "Remove", "削除");
        A("r.confirm", "Confirmar remoção", "Confirm removal", "削除を確定");
        A("r.clean", "Limpar temporários", "Delete temporary files", "一時ファイルを削除");
        A("r.temp", "Arquivos temporários e cache", "Temporary files and cache", "一時ファイルとキャッシュ");
        A("r.space", "Espaço insuficiente no disco.", "Not enough disk space.", "空き容量が足りません。");
        A("r.gpu", "A geração exige uma placa NVIDIA.", "Generation needs an NVIDIA graphics card.", "生成にはNVIDIA製GPUが必要です。");
        A("r.base", "Primeiro prepare o jogo com a sua cópia (preparar.ps1).", "First set the game up with your copy (preparar.ps1).", "先にご自身のコピーでゲームを準備してください（preparar.ps1）。");
        A("r.kit", "Este computador não tem o gerador (pasta recursos).", "The generator (recursos folder) is missing.", "生成ツール（recursosフォルダー）がありません。");
        A("r.busy", "Preparação em andamento: pause antes de jogar.", "Preparation is running: pause it before playing.", "準備中です。プレイする前に一時停止してください。");
        A("s.baixar", "Baixando e conferindo", "Downloading and verifying", "ダウンロードと検証");
        A("s.instalar", "Instalando o ambiente", "Installing the environment", "環境をインストール中");
        A("s.extrair", "Lendo a sua cópia do jogo", "Reading your copy of the game", "ゲームを読み込み中");
        A("s.ampliar", "Ampliando as texturas", "Upscaling textures", "テクスチャを拡大中");
        A("s.gravar", "Gravando o pacote", "Writing the pack", "パックを書き込み中");
        A("s.compactar", "Compactando no disco", "Compressing on disk", "ディスク上で圧縮中");
        A("s.pronto", "Pronto", "Done", "完了");

        A("credits.body",
            "Port não oficial, feito por fãs. Sem vínculo com os donos da obra.\nKonjiki no Gash Bell!! © Makoto Raiku / Shogakukan, Fuji TV, Toei Animation. Jogo © Bandai.\n\nRecompilação: ps2-native-recomp (GPL-3.0 / MIT)\nImagem: renderizador do PCSX2 (GPL-3.0)\nControle: SDL2 (zlib)\nTexturas: Real-ESRGAN (BSD-3), PBRify (CC0), AnimeSharp (CC BY-NC-SA 4.0, uso não comercial)\n\nVocê precisa da sua própria cópia original do jogo.",
            "Unofficial fan-made port. Not affiliated with the rights holders.\nKonjiki no Gash Bell!! © Makoto Raiku / Shogakukan, Fuji TV, Toei Animation. Game © Bandai.\n\nRecompilation: ps2-native-recomp (GPL-3.0 / MIT)\nGraphics: PCSX2 renderer (GPL-3.0)\nController: SDL2 (zlib)\nTextures: Real-ESRGAN (BSD-3), PBRify (CC0), AnimeSharp (CC BY-NC-SA 4.0, non-commercial)\n\nYou need your own original copy of the game.",
            "ファンによる非公式移植です。権利者とは関係ありません。\n金色のガッシュベル!! © 雷句誠／小学館・フジテレビ・東映アニメーション　ゲーム © バンダイ\n\n再コンパイル：ps2-native-recomp（GPL-3.0 / MIT）\n描画：PCSX2レンダラー（GPL-3.0）\n入力：SDL2（zlib）\nテクスチャ：Real-ESRGAN（BSD-3）、PBRify（CC0）、AnimeSharp（CC BY-NC-SA 4.0、非営利）\n\nゲーム本体はご自身でご用意ください。");
    }
}
}
