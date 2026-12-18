// Game Tools Launcher - nucleo de injecao na interface do client (LeagueClientUx). Nao toca no jogo, no motor nem no Vanguard.
// Ideia geral e forma de iniciar adaptadas do Pengu Loader (MIT, (c) 2024 Pengu Loader).
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#define UNICODE 1
#include <winsock2.h>
#include <windows.h>
#include <stdio.h>
#include <string>
#include <atomic>
#define CEF_STRING_TYPE_UTF16 1
#include "include/cef_version.h"
#include "include/capi/cef_app_capi.h"
#include "include/capi/cef_browser_capi.h"
#include "include/capi/cef_render_process_handler_capi.h"
#include "include/capi/cef_client_capi.h"
#include "include/capi/cef_request_handler_capi.h"
#include "include/capi/cef_resource_handler_capi.h"
#include "include/capi/cef_response_capi.h"
#include <vector>

extern "C" IMAGE_DOS_HEADER __ImageBase;
static std::wstring Pasta() { static std::wstring p; if (p.empty()) { wchar_t b[2048]; GetModuleFileNameW((HMODULE)&__ImageBase, b, 2048); p = b; p.resize(p.find_last_of(L"\\/") + 1); } return p; }
static void Anotar(const char *f, ...) {
    char b[1024]; SYSTEMTIME t; GetLocalTime(&t); int n = sprintf_s(b, "%02d:%02d:%02d.%03d [%lu] ", t.wHour, t.wMinute, t.wSecond, t.wMilliseconds, GetCurrentProcessId());
    va_list a; va_start(a, f); n += _vsnprintf_s(b + n, sizeof(b) - n - 3, _TRUNCATE, f, a); va_end(a); n = (int)strlen(b); b[n++] = '\r'; b[n++] = '\n';
    HANDLE h = CreateFileW((Pasta() + L"injecao.log").c_str(), FILE_APPEND_DATA, FILE_SHARE_READ | FILE_SHARE_WRITE, 0, OPEN_ALWAYS, 0, 0); if (h != INVALID_HANDLE_VALUE) { DWORD e; WriteFile(h, b, n, &e, 0); CloseHandle(h); }
}
static std::string Ler(const wchar_t *nome) {
    std::string r; HANDLE h = CreateFileW((Pasta() + nome).c_str(), GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE, 0, OPEN_EXISTING, 0, 0); if (h == INVALID_HANDLE_VALUE) return r;
    DWORD n = GetFileSize(h, 0), l = 0; r.resize(n); if (n) ReadFile(h, &r[0], n, &l, 0); r.resize(l); CloseHandle(h); if (r.size() > 2 && (uint8_t)r[0] == 0xEF) r.erase(0, 3); return r;
}
static std::u16string U16(const std::string &s) { int n = MultiByteToWideChar(CP_UTF8, 0, s.data(), (int)s.size(), 0, 0); std::u16string r(n, 0); MultiByteToWideChar(CP_UTF8, 0, s.data(), (int)s.size(), (wchar_t *)&r[0], n); return r; }
static cef_string_t Cef(const std::u16string &s) { return cef_string_t{(char16 *)s.data(), s.size(), nullptr}; }

// Troca um endereco na tabela de importacao de um modulo (nao altera codigo). nome com valor baixo = ordinal.
static void *Trocar(const char *modulo, const char *dll, const char *nome, void *novo) {
    auto b = (uint8_t *)GetModuleHandleA(modulo); if (!b) return nullptr;
    auto nt = (IMAGE_NT_HEADERS *)(b + ((IMAGE_DOS_HEADER *)b)->e_lfanew); auto d = nt->OptionalHeader.DataDirectory[IMAGE_DIRECTORY_ENTRY_IMPORT]; if (!d.VirtualAddress) return nullptr;
    for (auto i = (IMAGE_IMPORT_DESCRIPTOR *)(b + d.VirtualAddress); i->Name; i++) {
        if (_stricmp((char *)(b + i->Name), dll)) continue;
        auto o = (IMAGE_THUNK_DATA *)(b + i->OriginalFirstThunk), f = (IMAGE_THUNK_DATA *)(b + i->FirstThunk);
        for (; o->u1.AddressOfData; o++, f++) {
            bool ord = IMAGE_SNAP_BY_ORDINAL(o->u1.Ordinal);
            if ((uintptr_t)nome < 0x10000 ? !(ord && IMAGE_ORDINAL(o->u1.Ordinal) == (uintptr_t)nome) : (ord || strcmp(((IMAGE_IMPORT_BY_NAME *)(b + o->u1.AddressOfData))->Name, nome))) continue;
            void *ant = (void *)f->u1.Function; DWORD p; VirtualProtect(&f->u1.Function, 8, PAGE_READWRITE, &p); f->u1.Function = (ULONGLONG)novo; VirtualProtect(&f->u1.Function, 8, p, &p); return ant;
        }
    }
    return nullptr;
}

// ---------- injecao nos processos filhos ----------
static void InjetarEm(HANDLE proc) {
    wchar_t c[2048]; GetModuleFileNameW((HMODULE)&__ImageBase, c, 2048); SIZE_T n = (wcslen(c) + 1) * 2;
    void *m = VirtualAllocEx(proc, 0, n, MEM_COMMIT, PAGE_READWRITE); if (!m) return; WriteProcessMemory(proc, m, c, n, 0);
    HANDLE h = CreateRemoteThread(proc, 0, 0, (LPTHREAD_START_ROUTINE)&LoadLibraryW, m, 0, 0); if (h) { WaitForSingleObject(h, 15000); CloseHandle(h); } VirtualFreeEx(proc, m, 0, MEM_RELEASE);
}
static decltype(&CreateProcessW) CriarOrig;
static BOOL WINAPI CriarNovo(LPCWSTR a, LPWSTR l, LPSECURITY_ATTRIBUTES s1, LPSECURITY_ATTRIBUTES s2, BOOL h, DWORD f, LPVOID e, LPCWSTR d, LPSTARTUPINFOW si, LPPROCESS_INFORMATION pi) {
    bool r = l && wcsstr(l, L"LeagueClientUxRender") && wcsstr(l, L"--type=renderer"); bool susp = (f & CREATE_SUSPENDED) != 0;
    BOOL ok = CriarOrig(a, l, s1, s2, h, r ? f | CREATE_SUSPENDED : f, e, d, si, pi);
    if (ok && r) { InjetarEm(pi->hProcess); if (!susp) ResumeThread(pi->hThread); }
    return ok;
}

// ---------- rede do processo principal ----------
// O client consulta a conexao com o motor num laco: select() sem espera, repetido por 10 ms, 40 vezes por segundo (~4.400 chamadas por rajada),
// no mesmo fio que atende os cliques. Aqui: 1) o orcamento do laco cai de 10 para 1 ms; 2) sem nada para ler, o fio dorme em vez de girar.
static DWORD fioUi; static decltype(&select) SelOrig;
static uint64_t Us() { static LARGE_INTEGER f; if (!f.QuadPart) QueryPerformanceFrequency(&f); LARGE_INTEGER c; QueryPerformanceCounter(&c); return c.QuadPart * 1000000 / f.QuadPart; }
static void Dormir(int us) {
    static HANDLE t = CreateWaitableTimerExW(0, 0, 0x2 /* alta resolucao */, TIMER_ALL_ACCESS); LARGE_INTEGER q; q.QuadPart = -10LL * us;
    if (t && SetWaitableTimer(t, &q, 0, 0, 0, FALSE)) WaitForSingleObject(t, 20); else SwitchToThread();
}
static int WSAAPI SelNovo(int n, fd_set *r, fd_set *w, fd_set *x, const timeval *t) {
    int q = SelOrig(n, r, w, x, t);
    if (q == 0 && t && !t->tv_sec && !t->tv_usec && GetCurrentThreadId() == fioUi) { static uint64_t ultimo; uint64_t a = Us(); if (a - ultimo < 1500) Dormir(700); ultimo = Us(); }
    return q;
}
static bool EncurtarLaco() { // xor r8d,r8d ; mov edx,10 ; mov rcx,[r14+?] ; call
    auto b = (uint8_t *)GetModuleHandleW(0); auto nt = (IMAGE_NT_HEADERS *)(b + ((IMAGE_DOS_HEADER *)b)->e_lfanew); auto s = IMAGE_FIRST_SECTION(nt); uint8_t *achado = 0; int n = 0;
    static const uint8_t p[] = {0x45, 0x33, 0xC0, 0xBA, 0x0A, 0, 0, 0, 0x49, 0x8B, 0x8E};
    for (uint8_t *i = b + s->VirtualAddress, *f = i + s->Misc.VirtualSize - 20; i < f; i++) if (*i == 0x45 && !memcmp(i, p, sizeof p) && i[15] == 0xE8) { achado = i; n++; }
    if (n != 1) return false; DWORD v; if (!VirtualProtect(achado + 4, 1, PAGE_EXECUTE_READWRITE, &v)) return false; achado[4] = 1; VirtualProtect(achado + 4, 1, v, &v); FlushInstructionCache(GetCurrentProcess(), achado, 16); return true;
}

// ---------- CEF: opcoes de inicio ----------
static decltype(cef_app_t::on_before_command_line_processing) LinhaOrig;
static void CEF_CALLBACK LinhaNova(cef_app_t *s, const cef_string_t *tipo, cef_command_line_t *l) {
    l->base.add_ref(&l->base); LinhaOrig(s, tipo, l);
    std::string o = Ler(L"opcoes.txt"); size_t i = 0;
    while (i < o.size()) { size_t f = o.find('\n', i); if (f == std::string::npos) f = o.size(); std::string x = o.substr(i, f - i); i = f + 1; while (!x.empty() && (uint8_t)x.back() <= ' ') x.pop_back(); if (x.empty() || x[0] == '#') continue;
        size_t g = x.find('='); auto n = U16(x.substr(0, g)); cef_string_t cn = Cef(n); if (g == std::string::npos) l->append_switch(l, &cn); else { auto v = U16(x.substr(g + 1)); cef_string_t cv = Cef(v); l->append_switch_with_value(l, &cn, &cv); } }
    l->base.release(&l->base);
}
static decltype(&cef_initialize) IniOrig;
static int IniNovo(const cef_main_args_t *a, const cef_settings_t *c, cef_app_t *app, void *sb) { LinhaOrig = app->on_before_command_line_processing; app->on_before_command_line_processing = LinhaNova; fioUi = GetCurrentThreadId(); return IniOrig(a, c, app, sb); }

// ---------- bloqueio de arquivos (bloquear.txt: um trecho de endereco por linha) ----------
static std::vector<std::wstring> bloq;
static void LerBloqueios() { std::string o = Ler(L"bloquear.txt"); size_t i = 0; while (i < o.size()) { size_t f = o.find('\n', i); if (f == std::string::npos) f = o.size(); std::string x = o.substr(i, f - i); i = f + 1; while (!x.empty() && (uint8_t)x.back() <= ' ') x.pop_back(); if (x.empty() || x[0] == '#') continue; auto u = U16(x); bloq.emplace_back((wchar_t *)u.data(), u.size()); } }
static void CEF_CALLBACK SemRef(cef_base_ref_counted_t *) {}
static int CEF_CALLBACK RefNao(cef_base_ref_counted_t *) { return 0; }
static int CEF_CALLBACK RefSim(cef_base_ref_counted_t *) { return 1; }
static void Soltar(void *p) { if (p) ((cef_base_ref_counted_t *)p)->release((cef_base_ref_counted_t *)p); }
static cef_return_value_t CEF_CALLBACK Cancelar(cef_resource_request_handler_t *, cef_browser_t *b, cef_frame_t *f, cef_request_t *r, cef_callback_t *c) { Soltar(b); Soltar(f); Soltar(r); Soltar(c); return RV_CANCEL; }
static cef_resource_request_handler_t *Nega() { static cef_resource_request_handler_t h{}; if (!h.base.size) { h.base.add_ref = SemRef; h.base.release = RefNao; h.base.has_one_ref = RefNao; h.base.has_at_least_one_ref = RefSim; h.on_before_resource_load = Cancelar; h.base.size = sizeof h; } return &h; }
// ---------- pagina minima: entrega uma pagina nossa no lugar do index.html da Riot ----------
// O processo da interface continua o oficial. pagina.js (executado no inicio de cada index.html) monta a tela.
// index.html?gtl=completo -> pagina da Riot (com limpeza.js); ?gtl=minimo -> a nossa; sem nada -> o padrao (pagina.txt).
static bool padraoCompleto = false, minimoDesligado = false;
static const char HTML_MINIMO[] = "<!doctype html><html><head><meta charset=\"utf-8\"><meta name=\"gtl\" content=\"minimo\"><title>League of Legends</title></head><body></body></html>";
struct Pag { cef_resource_handler_t h; std::atomic<int> ref; size_t pos; };
static void CEF_CALLBACK PagMais(cef_base_ref_counted_t *b) { ((Pag *)b)->ref++; }
static int CEF_CALLBACK PagMenos(cef_base_ref_counted_t *b) { auto p = (Pag *)b; if (--p->ref == 0) { delete p; return 1; } return 0; }
static int CEF_CALLBACK PagUm(cef_base_ref_counted_t *b) { return ((Pag *)b)->ref == 1; }
static int CEF_CALLBACK PagAlgum(cef_base_ref_counted_t *b) { return ((Pag *)b)->ref >= 1; }
static int CEF_CALLBACK PagAbrir(cef_resource_handler_t *, cef_request_t *r, int *trata, cef_callback_t *cb) { Soltar(r); Soltar(cb); *trata = 1; return 1; }
static void CEF_CALLBACK PagCabecalho(cef_resource_handler_t *, cef_response_t *resp, int64 *tam, cef_string_t *) {
    resp->set_status(resp, 200); std::u16string m = u"text/html", c = u"utf-8"; cef_string_t cm = Cef(m), cc = Cef(c); resp->set_mime_type(resp, &cm); resp->set_charset(resp, &cc); *tam = sizeof(HTML_MINIMO) - 1; Soltar(resp); }
static int CEF_CALLBACK PagLer(cef_resource_handler_t *s, void *saida, int n, int *lidos, cef_resource_read_callback_t *cb) {
    Soltar(cb); auto p = (Pag *)s; size_t resta = sizeof(HTML_MINIMO) - 1 - p->pos, k = resta < (size_t)n ? resta : (size_t)n; memcpy(saida, HTML_MINIMO + p->pos, k); p->pos += k; *lidos = (int)k; return k > 0; }
static int CEF_CALLBACK PagPular(cef_resource_handler_t *s, int64 n, int64 *pulados, cef_resource_skip_callback_t *cb) { Soltar(cb); *pulados = -2; return 0; }
static void CEF_CALLBACK PagCancelar(cef_resource_handler_t *) {}
static cef_resource_handler_t *CEF_CALLBACK PagCriar(cef_resource_request_handler_t *, cef_browser_t *b, cef_frame_t *f, cef_request_t *r) {
    Soltar(b); Soltar(f); Soltar(r); auto p = new Pag{}; p->ref = 1; p->pos = 0; auto &h = p->h; h.base.size = sizeof(cef_resource_handler_t);
    h.base.add_ref = PagMais; h.base.release = PagMenos; h.base.has_one_ref = PagUm; h.base.has_at_least_one_ref = PagAlgum;
    h.open = PagAbrir; h.get_response_headers = PagCabecalho; h.read = PagLer; h.skip = PagPular; h.cancel = PagCancelar; return &p->h; }
static cef_resource_request_handler_t *Serve() { static cef_resource_request_handler_t h{}; if (!h.base.size) { h.base.add_ref = SemRef; h.base.release = RefNao; h.base.has_one_ref = RefNao; h.base.has_at_least_one_ref = RefSim; h.get_resource_handler = PagCriar; h.base.size = sizeof h; } return &h; }
static bool QuerMinima(const std::wstring &url) {
    size_t i = url.find(L"/index.html"); if (i == std::wstring::npos) return false; std::wstring resto = url.substr(i + 11);
    if (resto.find(L"gtl=completo") != std::wstring::npos) return false; if (resto.find(L"gtl=minimo") != std::wstring::npos) return true;
    return (resto.empty() || resto[0] == L'?' || resto[0] == L'#') && !padraoCompleto;
}

static decltype(cef_request_handler_t::get_resource_request_handler) RrhOrig;
static cef_resource_request_handler_t *CEF_CALLBACK RrhNovo(cef_request_handler_t *s, cef_browser_t *b, cef_frame_t *f, cef_request_t *r, int nav, int down, const cef_string_t *ini, int *sem) {
    if (nav && r && !minimoDesligado) { static auto livre2 = (void (*)(cef_string_userfree_t))GetProcAddress(GetModuleHandleA("libcef.dll"), "cef_string_userfree_utf16_free"); cef_string_userfree_t u = r->get_url(r);
        if (u) { std::wstring url((wchar_t *)u->str, u->length); livre2(u); if (QuerMinima(url)) { Soltar(b); Soltar(f); Soltar(r); Anotar("pagina minima entregue"); return Serve(); } } }
    if (!nav && r) { static auto livre = (void (*)(cef_string_userfree_t))GetProcAddress(GetModuleHandleA("libcef.dll"), "cef_string_userfree_utf16_free"); cef_string_userfree_t u = r->get_url(r);
        if (u) { std::wstring url((wchar_t *)u->str, u->length); livre(u); for (auto &x : bloq) if (url.find(x) != std::wstring::npos) { Soltar(b); Soltar(f); Soltar(r); return Nega(); } } }
    if (RrhOrig) return RrhOrig(s, b, f, r, nav, down, ini, sem); Soltar(b); Soltar(f); Soltar(r); return nullptr;
}
static decltype(cef_client_t::get_request_handler) RhOrig;
static cef_request_handler_t *CEF_CALLBACK RhNovo(cef_client_t *c) { auto h = RhOrig(c); if (h && h->get_resource_request_handler != RrhNovo) { RrhOrig = h->get_resource_request_handler; h->get_resource_request_handler = RrhNovo; } return h; }
static decltype(&cef_browser_host_create_browser) NavOrig;
static int NavNovo(const cef_window_info_t *w, cef_client_t *c, const cef_string_t *u, const cef_browser_settings_t *s, cef_dictionary_value_t *e, cef_request_context_t *x) {
    if (c && c->get_request_handler && c->get_request_handler != RhNovo) { RhOrig = c->get_request_handler; c->get_request_handler = RhNovo; } return NavOrig(w, c, u, s, e, x);
}

// ---------- renderizador ----------
static decltype(cef_render_process_handler_t::on_context_created) CtxOrig;
static void CEF_CALLBACK CtxNovo(cef_render_process_handler_t *s, cef_browser_t *b, cef_frame_t *f, cef_v8context_t *c) {
    cef_string_userfree_t u = f->get_url(f);
    if (u) { std::wstring url((wchar_t *)u->str, u->length); static auto livre = (void(*)(cef_string_userfree_t))GetProcAddress(GetModuleHandleA("libcef.dll"), "cef_string_userfree_utf16_free"); livre(u);
        if (url.rfind(L"https://riot:", 0) == 0 && url.find(L"/index.html") != std::wstring::npos) { std::string js = Ler(L"limpeza.js"); if (!js.empty()) { auto t = U16(js); cef_string_t x = Cef(t); std::u16string n = u"https://gtl/limpeza.js"; cef_string_t y = Cef(n); f->execute_java_script(f, &x, &y, 1); Anotar("limpeza.js aplicado (%zu bytes)", js.size()); } std::string pg = Ler(L"pagina.js"); if (!pg.empty()) { auto t2 = U16(pg); cef_string_t x2 = Cef(t2); std::u16string n2 = u"https://gtl/pagina.js"; cef_string_t y2 = Cef(n2); f->execute_java_script(f, &x2, &y2, 1); Anotar("pagina.js aplicada (%zu bytes)", pg.size()); } } }
    CtxOrig(s, b, f, c);
}
static decltype(cef_app_t::get_render_process_handler) RphOrig;
static cef_render_process_handler_t *CEF_CALLBACK RphNovo(cef_app_t *a) { auto h = RphOrig(a); if (h && h->on_context_created != CtxNovo) { CtxOrig = h->on_context_created; h->on_context_created = CtxNovo; } return h; }
static decltype(&cef_execute_process) ExeOrig;
static int ExeNovo(const cef_main_args_t *a, cef_app_t *app, void *sb) { if (app) { RphOrig = app->get_render_process_handler; app->get_render_process_handler = RphNovo; } return ExeOrig(a, app, sb); }

static void Comecar() {
    wchar_t e[2048]; GetModuleFileNameW(0, e, 2048); const wchar_t *n = wcsrchr(e, L'\\'); n = n ? n + 1 : e;
    // Uma atualizacao do LoL pode trocar o navegador interno; com outra versao, nada e alterado e o client abre normal.
    auto ver = (int (*)(int))GetProcAddress(GetModuleHandleA("libcef.dll"), "cef_version_info");
    if (!ver || ver(0) != CEF_VERSION_MAJOR) { if (!_wcsicmp(n, L"LeagueClientUx.exe")) Anotar("navegador interno em outra versao (%d); nada aplicado", ver ? ver(0) : -1); return; }
    if (!_wcsicmp(n, L"LeagueClientUx.exe")) {
        IniOrig = (decltype(IniOrig))Trocar(0, "libcef.dll", "cef_initialize", IniNovo); CriarOrig = (decltype(CriarOrig))Trocar("libcef.dll", "KERNEL32.dll", "CreateProcessW", CriarNovo);
        bool menos = Ler(L"opcoes.txt").find("#sem-laco") == std::string::npos; bool curto = false; if (menos) { SelOrig = (decltype(SelOrig))Trocar(0, "WS2_32.dll", (char *)18, SelNovo); curto = EncurtarLaco(); }
        LerBloqueios(); { std::string p = Ler(L"pagina.txt"); padraoCompleto = p.find("completo") != std::string::npos; minimoDesligado = Ler(L"pagina.js").empty(); }
        NavOrig = (decltype(NavOrig))Trocar(0, "libcef.dll", "cef_browser_host_create_browser", NavNovo);
        Anotar("interface: cef=%d filhos=%d espera=%d laco curto=%d bloqueio=%d (%zu)", !!IniOrig, !!CriarOrig, !!SelOrig, curto, !!NavOrig, bloq.size());
    } else if (!_wcsicmp(n, L"LeagueClientUxRender.exe")) { ExeOrig = (decltype(ExeOrig))Trocar(0, "libcef.dll", "cef_execute_process", ExeNovo); Anotar("renderizador: %d", !!ExeOrig); }
}
BOOL APIENTRY DllMain(HMODULE m, DWORD r, LPVOID) { if (r == DLL_PROCESS_ATTACH) { DisableThreadLibraryCalls(m); Comecar(); } return TRUE; }

// rundll32 "nucleo.dll",#1 <caminho>\LeagueClientUx.exe argumentos...
extern "C" void CALLBACK Iniciar(HWND, HINSTANCE, LPWSTR linha, int) {
    STARTUPINFOW si{sizeof(si)}; PROCESS_INFORMATION pi{}; std::wstring l = linha;
    if (!CreateProcessW(0, &l[0], 0, 0, FALSE, CREATE_SUSPENDED | DEBUG_ONLY_THIS_PROCESS, 0, 0, &si, &pi)) { Anotar("nao abriu a interface, erro %lu", GetLastError()); return; }
    HMODULE nt = GetModuleHandleA("ntdll"); auto q = (LONG(NTAPI *)(HANDLE, DWORD, PVOID, ULONG, PULONG))GetProcAddress(nt, "NtQueryInformationProcess"); auto rm = (LONG(NTAPI *)(HANDLE, HANDLE))GetProcAddress(nt, "NtRemoveProcessDebug");
    HANDLE d = 0; if (q(pi.hProcess, 30, &d, sizeof d, 0) >= 0) { rm(pi.hProcess, d); CloseHandle(d); }
    InjetarEm(pi.hProcess); ResumeThread(pi.hThread); SetProcessWorkingSetSize(GetCurrentProcess(), -1, -1); WaitForSingleObject(pi.hProcess, INFINITE); DWORD c = 0; GetExitCodeProcess(pi.hProcess, &c); ExitProcess(c);
}
