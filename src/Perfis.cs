// Perfis "ao jogar": o que fazer com cada programa (nada, segurar, congelar, fechar) e quais servicos parar enquanto um jogo
// esta aberto. Um perfil por jogo; "todos" e o padrao de quem nao tem perfil proprio. Gravado a cada mudanca (sem botao Salvar).
// Predefinicoes escolhem a acao pelo tipo de programa (navegador, conversa, nuvem...).
using System; using System.Collections.Generic; using System.IO; using System.Linq;

static class Perfis {
  public static readonly string Pasta = Path.Combine(Pastas.Dados, "perfis");
  public static int Versao; // muda a cada gravacao: o modo jogo rele os alvos
  public class Programa { public string Grupo, Acao = "nada", Exe = ""; public bool Reabrir; public HashSet<string> Processos = new HashSet<string>(StringComparer.OrdinalIgnoreCase); }
  public class Perfil { public string Id, Predefinicao = "personalizada"; public Dictionary<string, Programa> Programas = new Dictionary<string, Programa>(StringComparer.OrdinalIgnoreCase); public HashSet<string> Servicos = new HashSet<string>(StringComparer.OrdinalIgnoreCase); }
  public static readonly string[] Acoes = { "nada", "segurar", "congelar", "fechar" };
  public static string NomeAcao(string a) { switch (a) { case "segurar": return L.T("Segurar", "Throttle"); case "congelar": return L.T("Congelar", "Freeze"); case "fechar": return L.T("Fechar", "Close"); default: return L.T("Não mexer", "Leave alone"); } }
  public static string AcaoDoNome(string n) { foreach (var a in Acoes) if (NomeAcao(a) == n) return a; return "nada"; }

  static string Arq(string id) { foreach (var c in Path.GetInvalidFileNameChars()) id = id.Replace(c, '_'); return Path.Combine(Pasta, id + ".txt"); }
  public static bool Proprio(string id) { return File.Exists(Arq(id)); }
  public static void Apagar(string id) { if (id == "todos") return; try { File.Delete(Arq(id)); Versao++; } catch { } }
  // O perfil do jogo, ou o padrao se ele nao tiver um proprio.
  public static Perfil DoJogo(string id) { return (id != null && Proprio(id) ? Ler(id) : null) ?? Ler("todos"); }
  public static Perfil Ler(string id) {
    var p = new Perfil { Id = id };
    if (!File.Exists(Arq(id))) { if (id == "todos") { p = Migrar(); Gravar(p); } else return null; }
    else foreach (var l in File.ReadAllLines(Arq(id))) {
      var c = l.Split('|');
      if (l.StartsWith("predefinicao=")) p.Predefinicao = l.Substring(13);
      else if (c[0] == "p" && c.Length >= 6) { var x = new Programa { Grupo = c[1], Acao = c[2], Reabrir = c[3] == "1", Exe = c[4] }; foreach (var n in c[5].Split(';')) if (n != "") x.Processos.Add(n); p.Programas[x.Grupo] = x; }
      else if (c[0] == "s" && c.Length >= 2) p.Servicos.Add(c[1]);
    }
    return p;
  }
  public static void Gravar(Perfil p) {
    Directory.CreateDirectory(Pasta); var l = new List<string> { "predefinicao=" + p.Predefinicao };
    foreach (var x in p.Programas.Values.Where(x => x.Acao != "nada")) l.Add(string.Join("|", "p", x.Grupo, x.Acao, x.Reabrir ? "1" : "0", x.Exe ?? "", string.Join(";", x.Processos.ToArray())));
    foreach (var s in p.Servicos) l.Add("s|" + s);
    File.WriteAllLines(Arq(p.Id), l.ToArray()); Versao++;
  }
  // Primeira vez: o perfil padrao comeca vazio (nada e congelado nem fechado ate voce escolher na tela Otimizar).
  static Perfil Migrar() { Registro.Nota("perfil padrao criado (vazio)"); return new Perfil { Id = "todos" }; }

  // ---------- tipo de programa e predefinicoes ----------
  static readonly string[][] tipos = {
    new[] { "navegador", "chrome", "msedge", "firefox", "opera", "brave", "vivaldi", "browser" },
    new[] { "conversa", "discord", "teamspeak", "ts3client", "mumble", "telegram", "whatsapp", "slack", "zoom", "teams", "skype" },
    new[] { "musica", "spotify", "music", "vlc", "foobar", "aimp", "deezer", "tidal" },
    new[] { "nuvem", "onedrive", "dropbox", "googledrive", "google drive", "icloud", "megasync", "filesync" },
    new[] { "loja", "steam", "epicgames", "epic games", "battle.net", "eadesktop", "origin", "ubisoft", "uplay", "gog", "xbox" },
    new[] { "desenvolvimento", "code", "devenv", "docker", "jetbrains", "idea", "pycharm", "rider", "node", "wsl", "postman" },
    new[] { "documentos", "obsidian", "notion", "winword", "excel", "powerpnt", "onenote", "acrobat", "sunbird", "evernote" },
    new[] { "ia", "claude", "chatgpt", "anythingllm", "copilot", "ollama", "lm studio" },
    new[] { "periferico", "lghub", "logitech", "razer", "corsair", "icue", "steelseries", "nvidia", "amd", "realtek", "armoury", "asus", "msi", "audiorelay", "f.lux", "flux" },
    new[] { "gravacao", "obs", "streamlabs", "xsplit", "shadowplay", "medal" },
  };
  public static string Tipo(string nome) { var n = (nome ?? "").ToLowerInvariant(); foreach (var t in tipos) for (int i = 1; i < t.Length; i++) if (n.Contains(t[i])) return t[0]; return "outro"; }
  public static string NomeTipo(string t) {
    switch (t) { case "navegador": return L.T("Navegador", "Browser"); case "conversa": return L.T("Conversa e voz", "Chat and voice"); case "musica": return L.T("Música e vídeo", "Music and video"); case "nuvem": return L.T("Nuvem e sincronização", "Cloud and sync");
      case "loja": return L.T("Loja de jogos", "Game store"); case "desenvolvimento": return L.T("Desenvolvimento", "Development"); case "documentos": return L.T("Documentos e notas", "Documents and notes"); case "ia": return L.T("Assistente de IA", "AI assistant");
      case "periferico": return L.T("Periférico e hardware", "Peripheral and hardware"); case "gravacao": return L.T("Gravação e transmissão", "Recording and streaming"); default: return L.T("Outro", "Other"); }
  }
  public static readonly string[] Predefinicoes = { "personalizada", "recomendada", "maximo", "leve", "nenhuma" };
  public static string NomePredefinicao(string p) {
    switch (p) { case "recomendada": return L.T("Recomendada (automática)", "Recommended (automatic)"); case "maximo": return L.T("Máximo desempenho", "Maximum performance"); case "leve": return L.T("Leve (só segurar)", "Light (throttle only)"); case "nenhuma": return L.T("Nenhuma ação", "No action"); default: return L.T("Personalizada", "Custom"); }
  }
  // A acao de cada tipo em cada predefinicao. Quem toca som, o Discord, a Riot e a Steam (num jogo da Steam) nunca sao congelados.
  public static string AcaoSugerida(string predef, string tipo, out bool reabrir) {
    reabrir = false;
    if (predef == "nenhuma") return "nada";
    if (tipo == "conversa" || tipo == "periferico" || tipo == "gravacao") return "nada";
    if (predef == "leve") return "segurar";
    if (predef == "maximo") { if (tipo == "nuvem") { reabrir = true; return "fechar"; } if (tipo == "musica" || tipo == "loja" || tipo == "desenvolvimento") return "segurar"; return "congelar"; }
    if (tipo == "navegador" || tipo == "documentos") return "congelar"; // recomendada
    return "segurar";
  }
  // Servicos para parar ao jogar, por predefinicao: indexacao e pre-carregamento do Windows; no maximo, tambem os dispensaveis seguros em uso.
  public static bool PararServico(string predef, string nome, string nivel, bool doWindows, bool rodando) {
    if (predef == "nenhuma" || predef == "leve") return false;
    string n = nome.ToLowerInvariant();
    if (n == "sysmain" || n == "wsearch") return true;
    if (!doWindows && (n.Contains("update") || n.Contains("updater"))) return true; // atualizadores de outros programas
    return predef == "maximo" && doWindows && nivel == "seguro" && rodando;
  }
}
