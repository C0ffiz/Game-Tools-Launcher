// Catalogo de servicos, drivers e recursos do Windows que costumam ser dispensaveis, com o que se perde.
// Base: WinUtil (Chris Titus, github.com/ChrisTitusTech/winutil, config/tweaks.json, dez/2026: DiagTrack, CscService e
// SharedAccess desativados; MapsBroker e StorSvc em Manual) e servicos citados por guias conhecidos de "debloat".
// Nivel: "seguro" = so perde o que esta descrito; "cuidado" = pode fazer falta conforme o uso.
// Para servicos, "Manual" e a escolha segura: nao abre com o Windows, mas o proprio Windows liga quando precisar.
static class Catalogo {
  public class Item { public string Tipo, Nome, Titulo, Perde, Nivel, Sugestao; }
  static Item S(string n, string t, string p, string nv, string sug) { return new Item { Tipo = "servico", Nome = n, Titulo = t, Perde = p, Nivel = nv, Sugestao = sug }; }
  static Item D(string n, string t, string p, string nv) { return new Item { Tipo = "driver", Nome = n, Titulo = t, Perde = p, Nivel = nv, Sugestao = "Desativado" }; }
  static Item R(string n, string t, string p, string nv) { return new Item { Tipo = "recurso", Nome = n, Titulo = t, Perde = p, Nivel = nv, Sugestao = "Desligado" }; }
  public static readonly Item[] Itens = {
    // ---- servicos do Windows ----
    S("DiagTrack", "Telemetria (Experiência do Usuário Conectado)", "o envio de diagnóstico à Microsoft (WinUtil: desativar)", "seguro", "Desativado"),
    S("dmwappushservice", "Roteamento de mensagens de telemetria (WAP Push)", "nada no uso doméstico", "seguro", "Manual"),
    S("CscService", "Arquivos offline", "pastas de rede de empresa disponíveis offline (WinUtil: desativar)", "seguro", "Desativado"),
    S("SharedAccess", "Compartilhamento de internet (ICS)", "usar o PC como roteador de internet (WinUtil: desativar)", "seguro", "Desativado"),
    S("MapsBroker", "Gerenciador de mapas baixados", "atualização automática de mapas offline (WinUtil: Manual)", "seguro", "Manual"),
    S("StorSvc", "Serviço de armazenamento", "nada: o Windows liga quando precisar (WinUtil: Manual)", "seguro", "Manual"),
    S("lfsvc", "Geolocalização", "localização para apps e para o relógio automático por região", "seguro", "Manual"),
    S("RetailDemo", "Modo de demonstração de loja", "nada fora de loja", "seguro", "Desativado"),
    S("Fax", "Fax", "enviar e receber fax", "seguro", "Desativado"),
    S("WerSvc", "Relatório de erros do Windows", "enviar relatórios de travamento à Microsoft", "seguro", "Manual"),
    S("RemoteRegistry", "Registro remoto", "editar o registro deste PC pela rede", "seguro", "Desativado"),
    S("TrkWks", "Rastreamento de links distribuídos", "atalhos que se corrigem quando o arquivo muda de lugar em outra unidade", "seguro", "Manual"),
    S("wisvc", "Programa Windows Insider", "receber versões de teste do Windows", "seguro", "Manual"),
    S("WpcMonSvc", "Controle dos pais", "limites de conta infantil da Microsoft", "seguro", "Manual"),
    S("SEMgrSvc", "Pagamentos e NFC", "pagamento por aproximação no PC", "seguro", "Manual"),
    S("PhoneSvc", "Telefonia", "ligações pelo app Celular (Phone Link)", "seguro", "Manual"),
    S("WMPNetworkSvc", "Compartilhamento de rede do Windows Media Player", "transmitir músicas do Media Player na rede", "seguro", "Manual"),
    S("icssvc", "Hotspot móvel do Windows", "usar o PC como ponto de acesso Wi-Fi", "seguro", "Manual"),
    S("WbioSrvc", "Biometria", "entrar com digital ou rosto (Windows Hello)", "cuidado", "Manual"),
    S("SCardSvr", "Cartão inteligente", "leitor de cartão (certificado digital em cartão)", "cuidado", "Manual"),
    S("stisvc", "Aquisição de imagens", "scanners e algumas câmeras", "cuidado", "Manual"),
    S("Spooler", "Spooler de impressão", "imprimir, inclusive 'Imprimir para PDF'", "cuidado", "Manual"),
    S("WSearch", "Windows Search (indexação)", "busca rápida no menu Iniciar e no Explorador; boa opção para parar só ao jogar", "cuidado", "Automático"),
    S("SysMain", "SysMain (pré-carregamento)", "abertura um pouco mais rápida de programas; boa opção para parar só ao jogar", "cuidado", "Automático"),
    S("XblAuthManager", "Xbox Live: autenticação", "jogos da Xbox/Game Pass e conquistas", "cuidado", "Manual"),
    S("XblGameSave", "Xbox Live: salvamento na nuvem", "salvamento na nuvem de jogos da Xbox/Game Pass", "cuidado", "Manual"),
    S("XboxNetApiSvc", "Xbox Live: rede", "partidas online de jogos da Xbox/Game Pass", "cuidado", "Manual"),
    S("XboxGipSvc", "Acessórios Xbox", "atualizar e configurar controles Xbox (o controle ainda funciona)", "cuidado", "Manual"),
    S("bthserv", "Bluetooth", "fones, controles e mouses Bluetooth", "cuidado", "Manual"),
    // ---- drivers do Windows ----
    D("lltdio", "Mapa da rede (LLTD, descoberta)", "o 'mapa de rede' antigo do Windows", "seguro"),
    D("rspndr", "Mapa da rede (LLTD, resposta)", "aparecer no 'mapa de rede' de outros PCs", "seguro"),
    D("MsLldp", "Descoberta de vizinhos de rede (LLDP)", "nada no uso doméstico", "seguro"),
    D("CSC", "Arquivos offline (driver)", "pastas de rede de empresa offline (junto com o serviço CscService)", "seguro"),
    // ---- recursos opcionais do Windows (pedem reiniciar) ----
    R("SMB1Protocol", "SMB 1.0 (rede antiga)", "acesso a aparelhos de rede muito antigos; desligar também é mais seguro", "seguro"),
    R("MicrosoftWindowsPowerShellV2Root", "PowerShell 2.0", "scripts muito antigos; desligar também é mais seguro", "seguro"),
    R("WorkFolders-Client", "Pastas de Trabalho", "sincronização de pastas de empresa", "seguro"),
    R("Printing-XPSServices-Features", "Documentos XPS", "imprimir e abrir arquivos XPS", "seguro"),
    R("Internet-Explorer-Optional-amd64", "Internet Explorer (legado)", "sites antigos que só abrem no Internet Explorer", "seguro"),
    R("Microsoft-Windows-Subsystem-Linux", "Subsistema Linux (WSL)", "WSL e Docker Desktop", "cuidado"),
    R("VirtualMachinePlatform", "Plataforma de máquina virtual", "WSL 2, Docker Desktop e outras máquinas virtuais; tira ~13 drivers", "cuidado"),
  };
}
