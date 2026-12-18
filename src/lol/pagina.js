// Game Tools Launcher - pagina minima do client.
// Substitui a pagina da Riot (Ember, ~30 modulos, amigos, chat, missoes, animacoes) por HTML simples que so conversa com a
// API local do LoL. O processo da interface continua o oficial (o Vanguard exige). Depende so da API, que quase nao muda.
// Cada clique muda a tela na hora; o pedido vai ao motor em segundo plano e, se ele recusar, a tela mostra o motivo.
// "Client completo" no topo abre a pagina da Riot (com a limpeza); de la, "Modo mínimo" volta para esta.
(() => {
  // A DLL entrega uma pagina vazia marcada com <meta name="gtl"> no lugar do index.html da Riot (ver nucleo.cpp).
  if (document.readyState === 'loading') return document.addEventListener('DOMContentLoaded', comecar, { once: true });
  comecar();
  function comecar() {
  if (!document.querySelector('meta[name="gtl"]')) { // pagina da Riot (client completo): so um botao discreto para voltar
    const x = document.createElement('div'); x.textContent = 'Modo mínimo'; x.style.cssText = 'position:fixed;left:50%;bottom:2px;transform:translateX(-50%);z-index:99999;font:11px sans-serif;color:#cdbe91;background:#0008;padding:1px 8px;cursor:pointer';
    x.onclick = () => { location.href = '/index.html?gtl=minimo'; }; document.body.appendChild(x); return;
  }
  const st = document.createElement('style'); st.textContent = CSS(); document.head.appendChild(st);
  document.body.innerHTML = '<div id="topo"></div><div id="aviso"></div><div id="tela">Conectando ao LoL...</div>';
  if (window.__ll) window.__ll.minimo = true;

  // ---------- estado e API ----------
  const S = { fase: '', disponivel: null, filas: [], lobby: null, busca: null, sel: null, nomes: {}, meus: [], aba: 'jogar', ocupado: {}, loot: null, lootAba: 'Baús', convites: [] };
  const POS = { TOP: 'Topo', JUNGLE: 'Selva', MIDDLE: 'Meio', BOTTOM: 'Atirador', UTILITY: 'Suporte', FILL: 'Qualquer', UNSELECTED: '-', '': '-' };
  const MAPA = { 11: "Summoner's Rift", 12: 'ARAM', 30: 'Arena', 22: 'Teamfight Tactics', 453: 'Classic Rift' };
  // XHR com caminho relativo: o endereco da pagina leva a senha local do client (fetch recusa isso; XHR aceita, como na pagina da Riot)
  const api = (m, u, c) => new Promise((ok, falha) => { const q = new XMLHttpRequest(); q.open(m, u); q.setRequestHeader('Accept', 'application/json'); if (c !== undefined) q.setRequestHeader('Content-Type', 'application/json');
    q.onload = () => { let d = null; try { d = q.responseText ? JSON.parse(q.responseText) : null; } catch (e) { d = q.responseText; } if (q.status >= 200 && q.status < 300) ok(d); else falha(new Error((d && d.message) || ('erro ' + q.status))); };
    q.onerror = () => falha(new Error('sem resposta do client')); q.send(c === undefined ? null : JSON.stringify(c)); });
  const $ = id => document.getElementById(id), esc = s => String(s == null ? '' : s).replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
  const nome = id => S.nomes[id] || (id > 0 ? '#' + id : '-');
  const aviso = (t, erro) => { const a = $('aviso'); a.textContent = t || ''; a.className = erro ? 'erro' : ''; if (t && !erro) setTimeout(() => { if (a.textContent === t) a.textContent = ''; }, 5000); };
  // Executa um pedido mostrando "fazendo"; impede clique repetido; mostra o motivo se o motor recusar.
  const faz = (chave, m, u, c, texto) => { if (S.ocupado[chave]) return Promise.resolve(); S.ocupado[chave] = 1; if (texto) aviso(texto); desenha();
    return api(m, u, c).catch(e => { aviso('O client recusou: ' + e.message, true); throw e; }).finally(() => { delete S.ocupado[chave]; desenha(); }); };

  // ---------- eventos do motor (so os que esta pagina usa) ----------
  const ASSUNTOS = ['lol-gameflow_v1_gameflow-phase', 'lol-gameflow_v1_availability', 'lol-lobby_v2_lobby', 'lol-lobby_v2_received-invitations', 'lol-matchmaking_v1_search', 'lol-champ-select_v1_session', 'lol-pre-end-of-game_v1_currentSequenceEvent'];
  const ao = { '/lol-gameflow/v1/gameflow-phase': d => { const f = d || 'None'; if (f !== S.fase) { S.fase = f; if (f === 'ChampSelect' || f === 'ReadyCheck') S.aba = 'jogar'; if (f === 'ReadyCheck') tocar(); } },
    '/lol-gameflow/v1/availability': d => { S.disponivel = d; if (d && d.isAvailable && !S.filas.length) carregarFilas(); },
    '/lol-lobby/v2/lobby': d => { S.lobby = d; }, '/lol-lobby/v2/received-invitations': d => { S.convites = (d || []).filter(x => x.state === 'Pending'); },
    '/lol-matchmaking/v1/search': d => { S.busca = d; }, '/lol-champ-select/v1/session': d => { S.sel = d; } };
  let ws = null, vivo = 0;
  function conectar() {
    try { const u = new URL(document.URL); ws = new WebSocket('wss://riot:' + u.password + '@127.0.0.1:' + location.port + '/', ['wamp']); } catch (e) { return setTimeout(conectar, 2000); }
    ws.onopen = () => { vivo = 1; for (const a of ASSUNTOS) ws.send('[5,"OnJsonApiEvent_' + a + '"]'); ler(); };
    ws.onmessage = e => { try { const j = JSON.parse(e.data); if (j[0] !== 8) return; const f = ao[j[2].uri]; if (f) { f(j[2].eventType === 'Delete' ? null : j[2].data); desenha(); } } catch (x) { } };
    ws.onclose = () => { vivo = 0; setTimeout(conectar, 2000); };
  }
  function ler() { // estado inicial (e de seguranca se algum aviso se perder)
    for (const [u, f] of Object.entries(ao)) api('GET', u).then(d => { f(d); desenha(); }).catch(() => { f(null); desenha(); });
  }
  setInterval(() => { if (!vivo) ler(); }, 3000);

  // ---------- dados fixos ----------
  function carregarFilas() {
    api('GET', '/lol-game-queues/v1/queues').then(l => { S.filas = (l || []).filter(q => q.queueAvailability === 'Available' && q.isVisible && !q.isCustom && /^(PvP|VersusAi)$/.test(q.category)); desenha(); }).catch(() => { });
  }
  api('GET', '/lol-game-data/assets/v1/champion-summary.json').then(l => { for (const c of l || []) if (c.id > 0) S.nomes[c.id] = c.name; desenha(); }).catch(() => { });
  const meus = () => S.meus.length ? Promise.resolve(S.meus) : api('GET', '/lol-champions/v1/owned-champions-minimal').then(l => (S.meus = (l || []).filter(c => c.ownership && (c.ownership.owned || c.ownership.rental && c.ownership.rental.rented) || c.freeToPlay).map(c => ({ id: c.id, nome: c.name })).filter((c, i, l) => l.findIndex(x => x.id === c.id) === i).sort((a, b) => a.nome.localeCompare(b.nome))));
  let feiticos = null; const pegaFeiticos = () => feiticos ? Promise.resolve(feiticos) : api('GET', '/lol-game-data/assets/v1/summoner-spells.json').then(l => (feiticos = l || []));
  function tocar() { try { const a = new Audio('/fe/lol-static-assets/sounds/sfx-readycheck-ringmagic-countdown.ogg'); a.volume = 0.6; a.play().catch(() => { }); } catch (e) { } }

  // ---------- desenho ----------
  let fechar = false;
  let agendado = false; function desenha() { if (agendado) return; agendado = true; requestAnimationFrame(() => { agendado = false; try { pinta(); } catch (e) { console.error('[gtl] pagina', e); } }); }
  function pinta() {
    const f = S.fase, pode = f === 'None' || f === 'Lobby' || f === '';
    $('topo').innerHTML = '<b>LoL</b> <span class="fraco">' + esc(texto(f)) + '</span>' + (pode ? ' <button data-a="aba" data-v="jogar"' + (S.aba === 'jogar' ? ' class="sel"' : '') + '>Jogar</button><button data-a="aba" data-v="loot"' + (S.aba === 'loot' ? ' class="sel"' : '') + '>Loot</button>' : '') +
      '<span class="dir"><a data-a="completo">Client completo</a> ' + bt('minimizar', '_') + bt('fechar', fechar ? 'Fechar o LoL?' : '✕', '', fechar ? 'perigo' : '') + '</span>';
    const t = $('tela'); const html = pode && S.aba === 'loot' ? telaLoot() : f === 'Lobby' ? telaLobby() : f === 'Matchmaking' ? telaFila() : f === 'ReadyCheck' ? telaAceitar() : f === 'ChampSelect' ? telaSelecao() : f === 'Reconnect' ? telaReconectar() :
      /GameStart|InProgress/.test(f) ? '<h2>Em partida</h2><p class="fraco">O client fica parado até o fim.</p>' : /WaitingForStats|PreEndOfGame|EndOfGame/.test(f) ? '<h2>Fim de partida</h2><p class="fraco">Voltando ao lobby...</p>' :
      f === 'None' ? telaJogar() : '<p>Conectando ao LoL... ' + esc(S.disponivel ? S.disponivel.state || '' : '') + '</p>';
    if (t.dataset.h !== html) { const foco = document.activeElement && document.activeElement.id, ini = foco && document.activeElement.selectionStart; t.innerHTML = html; t.dataset.h = html; if (foco && $(foco)) { $(foco).focus(); try { $(foco).setSelectionRange(ini, ini); } catch (e) { } } filtra(); }
    if (window.__ll && !window.__ll.fim && f) window.__ll.fim = Math.round(performance.now());
  }
  const texto = f => ({ None: 'menu', Lobby: 'lobby', Matchmaking: 'na fila', ReadyCheck: 'partida encontrada', ChampSelect: 'seleção de campeão', GameStart: 'iniciando partida', InProgress: 'em partida', Reconnect: 'reconectar', WaitingForStats: 'fim de partida', PreEndOfGame: 'fim de partida', EndOfGame: 'fim de partida' }[f] || '');
  const bt = (acao, rotulo, extra, cls) => '<button data-a="' + acao + '"' + (extra || '') + (cls ? ' class="' + cls + '"' : '') + '>' + rotulo + '</button>';

  function telaJogar() {
    let h = '';
    for (const c of S.convites) h += '<div class="caixa">Convite de ' + esc(c.fromSummonerName || 'alguém') + ' ' + bt('convite', 'Aceitar', ' data-v="' + c.invitationId + '" data-ok="1"', 'ok') + bt('convite', 'Recusar', ' data-v="' + c.invitationId + '"') + '</div>';
    const ult = +localStorage.getItem('gtl_fila'), u = S.filas.find(q => q.id === ult);
    if (u) h += '<p>' + bt('fila', 'Repetir: ' + esc(rotulo(u)), ' data-v="' + u.id + '"', 'ok grande') + '</p>';
    if (!S.filas.length) return h + '<p class="fraco">Lendo os modos de jogo...</p>';
    const grupos = {}; for (const q of S.filas) { const g = (MAPA[q.mapId] || q.gameMode) + (q.category === 'VersusAi' || /_BOT$/.test(q.type) ? ' · contra IA' : ''); (grupos[g] = grupos[g] || []).push(q); }
    for (const [g, l] of Object.entries(grupos)) { h += '<h3>' + esc(g) + '</h3><div class="linha">'; for (const q of l.sort((a, b) => a.id - b.id)) h += bt('fila', esc(rotulo(q)), ' data-v="' + q.id + '" title="fila ' + q.id + '"'); h += '</div>'; }
    h += '<h3>Treino</h3><div class="linha">' + bt('treino', 'Modo Treino (sozinho)') + '</div>';
    return h;
  }
  const rotulo = q => q.description || q.shortName || q.name || ('fila ' + q.id);

  function telaLobby() {
    const l = S.lobby; if (!l) return '<p>Abrindo o lobby...</p>';
    const g = l.gameConfig || {}, eu = l.localMember || {}, fila = S.filas.find(q => q.id === g.queueId);
    let h = '<h2>' + esc(fila ? (MAPA[fila.mapId] || '') + ' · ' + rotulo(fila) : g.isCustom ? 'Personalizada: ' + (g.customLobbyName || '') : 'Lobby') + '</h2>';
    h += '<p class="fraco">' + (l.members || []).length + ' no grupo' + ((l.members || []).length > 1 ? ': ' + (l.members || []).map(m => esc(m.summonerName || m.gameName || '')).join(', ') : '') + '</p>';
    if (g.showQuickPlaySlotSelection) {
      const slots = eu.playerSlots || []; h += '<div class="caixa"><b>Seus dois campeões</b>';
      for (let i = 0; i < 2; i++) { const s = slots[i] || {}; h += '<div class="linha">Posição ' + seletorPos('slotpos', i, s.positionPreference, false) + ' Campeão <select id="slotc' + i + '" data-a="slotcamp" data-v="' + i + '">' + opcoesMeus(s.championId) + '</select></div>'; }
      h += '</div>';
    } else if (g.showPositionSelector) h += '<div class="caixa"><b>Posições</b> ' + seletorPos('pos', 1, eu.firstPositionPreference, true) + ' ' + seletorPos('pos', 2, eu.secondPositionPreference, true) + '</div>';
    for (const r of l.restrictions || []) h += '<p class="erro">Restrição: ' + esc(r.restrictionCode) + (r.expiredTimestamp ? ' (até ' + new Date(r.expiredTimestamp).toLocaleTimeString('pt-BR') + ')' : '') + '</p>';
    h += '<p>';
    if (g.isCustom) h += bt('iniciar', S.ocupado.iniciar ? 'Iniciando...' : 'Iniciar', '', 'ok grande');
    else h += bt('buscar', S.ocupado.buscar ? 'Buscando...' : 'Buscar partida', l.canStartActivity === false ? ' disabled' : '', 'ok grande');
    h += ' ' + bt('sairlobby', 'Sair do lobby') + '</p>';
    if (!S.meus.length && g.showQuickPlaySlotSelection) meus().then(desenha);
    return h;
  }
  function seletorPos(acao, i, v, comFill) { let o = ''; for (const p of ['TOP', 'JUNGLE', 'MIDDLE', 'BOTTOM', 'UTILITY'].concat(comFill ? ['FILL'] : [])) o += '<option value="' + p + '"' + (p === v ? ' selected' : '') + '>' + POS[p] + '</option>';
    return '<select data-a="' + acao + '" data-v="' + i + '"><option value=""' + (!v || v === 'UNSELECTED' ? ' selected' : '') + '>-</option>' + o + '</select>'; }
  function opcoesMeus(sel) { let o = '<option value="0">-</option>'; for (const c of S.meus) o += '<option value="' + c.id + '"' + (c.id === sel ? ' selected' : '') + '>' + esc(c.nome) + '</option>';
    if (sel && !S.meus.find(c => c.id === sel)) o += '<option value="' + sel + '" selected>' + esc(nome(sel)) + '</option>'; return o; }

  function telaFila() {
    const b = S.busca || {}; let h = '<h2>Na fila</h2><p class="grande" id="relogio">' + relogio(b.timeInQueue) + '</p><p class="fraco">Estimado: ' + relogio(b.estimatedQueueTime) + '</p>';
    for (const e of b.errors || []) h += '<p class="erro">' + esc(e.message || e.errorType) + (e.penaltyTimeRemaining ? ' (' + Math.ceil(e.penaltyTimeRemaining) + ' s)' : '') + '</p>';
    const lp = b.lowPriorityData; if (lp && lp.penaltyTimeRemaining > 0) h += '<p class="erro">Fila de baixa prioridade: ' + Math.ceil(lp.penaltyTimeRemaining) + ' s</p>';
    return h + '<p>' + bt('cancelar', 'Cancelar') + '</p>';
  }
  const relogio = s => { s = Math.max(0, Math.round(s || 0)); return Math.floor(s / 60) + ':' + String(s % 60).padStart(2, '0'); };
  setInterval(() => { const r = $('relogio'); if (r && S.busca && S.fase === 'Matchmaking') { S.busca.timeInQueue = (S.busca.timeInQueue || 0) + 1; r.textContent = relogio(S.busca.timeInQueue); } }, 1000);

  function telaAceitar() {
    const rc = (S.busca && S.busca.readyCheck) || {};
    if (rc.playerResponse === 'Accepted') return '<h2>Partida encontrada</h2><p class="grande">Aceita. Esperando os outros...</p>';
    if (rc.playerResponse === 'Declined') return '<h2>Partida encontrada</h2><p>Recusada.</p>';
    return '<h2>Partida encontrada</h2><p>' + bt('aceitar', 'ACEITAR', '', 'ok enorme') + ' ' + bt('recusar', 'Recusar') + '</p>';
  }
  function telaReconectar() { return '<h2>Partida em andamento</h2><p>' + bt('reconectar', S.ocupado.reconectar ? 'Reconectando...' : 'Reconectar', '', 'ok grande') + '</p>'; }

  // ---------- selecao de campeao ----------
  function minhaAcao(s) { for (const g of s.actions || []) for (const a of g) if (a.actorCellId === s.localPlayerCellId && a.isInProgress && !a.completed) return a; return null; }
  let listaSel = null, tipoLista = '';
  function telaSelecao() {
    const s = S.sel; if (!s) return '<p>Abrindo a seleção...</p>';
    const eu = (s.myTeam || []).find(m => m.cellId === s.localPlayerCellId) || {}, a = minhaAcao(s), t = s.timer || {};
    let h = '<h2>Seleção · ' + esc({ PLANNING: 'planejamento', BAN_PICK: 'escolhas', FINALIZATION: 'finalização', GAME_STARTING: 'iniciando' }[t.phase] || t.phase || '') + ' <span id="tempo">' + Math.max(0, Math.round((t.adjustedTimeLeftInPhase || 0) / 1000)) + '</span> s</h2>';
    h += '<div class="cols"><div><b>Seu time</b>' + (s.myTeam || []).map(m => '<div' + (m.cellId === s.localPlayerCellId ? ' class="eu"' : '') + '>' + esc(POS[m.assignedPosition] || '') + ' ' + esc(nome(m.championId || m.championPickIntent)) + (m.championId ? '' : m.championPickIntent ? ' (?)' : '') + '</div>').join('') + '</div>';
    h += '<div><b>Inimigos</b>' + (s.theirTeam || []).map(m => '<div>' + esc(nome(m.championId)) + '</div>').join('') + '</div>';
    const bans = ((s.bans || {}).myTeamBans || []).concat((s.bans || {}).theirTeamBans || []).filter(x => x > 0); if (bans.length) h += '<div><b>Banidos</b>' + bans.map(b => '<div>' + esc(nome(b)) + '</div>').join('') + '</div>';
    h += '</div>';
    if (a) {
      const tipo = a.type === 'ban' ? 'ban' : 'pick';
      if (tipoLista !== tipo + a.id) { tipoLista = tipo + a.id; listaSel = null; api('GET', '/lol-champ-select/v1/' + (tipo === 'ban' ? 'bannable' : 'pickable') + '-champion-ids').then(l => { listaSel = (l || []).map(id => ({ id, n: nome(id) })).sort((x, y) => x.n.localeCompare(y.n)); desenha(); }).catch(() => { }); }
      h += '<div class="caixa"><b>' + (tipo === 'ban' ? 'Banir' : 'Escolher') + ':</b> ' + esc(a.championId ? nome(a.championId) : 'ninguém') + ' ' + bt('travar', tipo === 'ban' ? 'Confirmar banimento' : 'Confirmar', a.championId ? ' data-v="' + a.id + '"' : ' disabled', 'ok grande') +
        '<br><input id="busca" placeholder="buscar campeão" autocomplete="off"><div id="grade" class="grade">' + (listaSel ? listaSel.map(c => '<button data-a="hover" data-v="' + c.id + '" data-acao="' + a.id + '" data-n="' + esc(c.n.toLowerCase()) + '">' + esc(c.n) + '</button>').join('') : 'carregando...') + '</div></div>';
    } else { tipoLista = ''; }
    if (eu.cellId !== undefined && s.timer && s.timer.phase !== 'PLANNING') h += carga(s, eu);
    if (s.benchEnabled && (s.benchChampions || []).length) h += '<div class="caixa"><b>Banco</b> ' + s.benchChampions.map(b => bt('banco', esc(nome(b.championId)), ' data-v="' + b.championId + '"')).join('') + (s.allowRerolling ? ' ' + bt('reroll', 'Sortear') : '') + '</div>';
    if (s.isCustomGame) h += '<p>' + bt('sairsel', 'Sair da seleção') + '</p>';
    return h;
  }
  let runas = null, skins = null, skinsDe = 0;
  function carga(s, eu) { // feiticos, runas e skin
    if (!feiticos) pegaFeiticos().then(desenha);
    if (!runas) { runas = []; api('GET', '/lol-perks/v1/pages').then(l => { runas = (l || []).filter(p => p.isValid !== false); desenha(); }).catch(() => { }); }
    if (eu.championId && skinsDe !== eu.championId) { skinsDe = eu.championId; skins = null; api('GET', '/lol-champ-select/v1/skin-carousel-skins').then(l => { skins = (l || []).filter(k => k.unlocked); desenha(); }).catch(() => { }); }
    const modo = (S.lobby && S.lobby.gameConfig && S.lobby.gameConfig.gameMode) || 'CLASSIC';
    const fs = (feiticos || []).filter(x => x.id > 0 && (!x.gameModes || !x.gameModes.length || x.gameModes.includes(modo))).sort((a, b) => a.name.localeCompare(b.name));
    const sf = (n, v) => '<select data-a="feitico" data-v="' + n + '">' + fs.map(x => '<option value="' + x.id + '"' + (x.id === v ? ' selected' : '') + '>' + esc(x.name) + '</option>').join('') + '</select>';
    const atual = (runas || []).find(p => p.current);
    return '<div class="caixa"><b>Feitiços</b> ' + sf(1, eu.spell1Id) + ' ' + sf(2, eu.spell2Id) + ' <b>Runas</b> <select data-a="runa"><option value="">' + esc(atual ? '' : '-') + '</option>' + (runas || []).map(p => '<option value="' + p.id + '"' + (p.current ? ' selected' : '') + '>' + esc(p.name) + '</option>').join('') + '<option value="rec">Recomendadas para o campeão</option></select>' +
      (skins && skins.length ? ' <b>Skin</b> <select data-a="skin">' + skins.map(k => '<option value="' + k.id + '"' + (k.id === eu.selectedSkinId ? ' selected' : '') + '>' + esc(k.name) + '</option>').join('') + '</select>' : '') + '</div>';
  }
  function filtra() { const i = $('busca'), g = $('grade'); if (!i || !g) return; const q = i.value.trim().toLowerCase(); for (const b of g.children) b.style.display = !q || (b.dataset.n || '').includes(q) ? '' : 'none'; }
  setInterval(() => { const e = $('tempo'), s = S.sel; if (e && s && s.timer && S.fase === 'ChampSelect') { const n = Math.max(0, +e.textContent - 1); e.textContent = n; } }, 1000);

  // ---------- loot ----------
  const CAT = t => t === 'CHEST' || t === 'MATERIAL' ? 'Baús' : t.startsWith('SKIN') ? 'Skins' : t.startsWith('CHAMPION') ? 'Campeões' : t.startsWith('STATSTONE') ? 'Eternos' : 'Outros';
  let lootMenu = {}, lootConf = null;
  function telaLoot() {
    if (!S.loot) { S.loot = []; api('GET', '/lol-loot/v1/player-loot').then(l => { S.loot = l || []; desenha(); }).catch(e => aviso('Não consegui ler o loot: ' + e.message, true)); return '<p>Lendo o loot...</p>'; }
    const v = id => (S.loot.find(x => x.lootId === id) || {}).count || 0;
    let h = '<p class="fraco">Essência azul ' + v('CURRENCY_champion') + ' · laranja ' + v('CURRENCY_cosmetic') + ' · mítica ' + v('CURRENCY_mythic') + ' · chaves ' + v('MATERIAL_key') + ' ' + bt('lootler', 'Atualizar') + '</p><div class="linha">';
    const itens = S.loot.filter(x => x.type !== 'CURRENCY' && x.lootId !== 'MATERIAL_key' && x.count > 0);
    for (const c of ['Baús', 'Campeões', 'Skins', 'Eternos', 'Outros']) h += bt('lootaba', c + ' (' + itens.filter(x => CAT(x.type) === c).length + ')', ' data-v="' + c + '"', S.lootAba === c ? 'sel' : '');
    h += '</div><table>';
    for (const x of itens.filter(x => CAT(x.type) === S.lootAba).sort((a, b) => (a.localizedName || a.itemDesc || '').localeCompare(b.localizedName || b.itemDesc || ''))) {
      const n = x.localizedName || x.itemDesc || x.lootId, m = lootMenu[x.lootId];
      h += '<tr><td>' + esc(n) + (x.itemStatus === 'OWNED' ? ' <span class="fraco">(já tem)</span>' : '') + '</td><td>' + x.count + '</td><td>' +
        (m ? m.filter(o => /DISENCHANT|UPGRADE|OPEN|redeem/i.test(o.actionType)).map(o => {
          const id = x.lootId + '|' + o.name, conf = lootConf === id, rot = { DISENCHANT: 'Desencantar (+' + o.essenceQuantity + ')', UPGRADE: 'Tornar permanente (' + Math.abs(o.essenceQuantity) + ')', OPEN: 'Abrir', redeem: 'Resgatar' }[o.actionType] || o.actionType;
          return bt('lootfaz', conf ? 'Confirmar: ' + rot + '?' : rot, ' data-v="' + esc(id) + '" data-tipo="' + o.actionType + '"' + (o.enabled ? '' : ' disabled'), conf ? 'perigo' : '');
        }).join(' ') || '<span class="fraco">nada a fazer</span>' : bt('lootmenu', 'Opções', ' data-v="' + esc(x.lootId) + '"')) + '</td></tr>';
    }
    return h + '</table>';
  }
  async function lootFazer(id, tipo) {
    if (lootConf !== id) { lootConf = id; desenha(); setTimeout(() => { if (lootConf === id) { lootConf = null; desenha(); } }, 6000); return; } // segundo clique confirma
    lootConf = null; const [lootId, receita] = id.split('|');
    try {
      if (tipo === 'redeem') await faz('loot', 'POST', '/lol-loot/v1/player-loot/' + lootId + '/redeem', undefined, 'Resgatando...');
      else {
        let ids = [lootId];
        if (tipo === 'OPEN' || tipo === 'UPGRADE') { const rs = await api('GET', '/lol-loot/v1/recipes/initial-item/' + lootId), r = (rs || []).find(x => x.recipeName === receita); if (!r) throw new Error('receita não encontrada');
          ids = (r.slots || []).map(s => (s.lootIds || []).includes(lootId) ? lootId : (s.lootIds || [])[0]).filter(Boolean); }
        const res = await faz('loot', 'POST', '/lol-loot/v1/recipes/' + receita + '/craft?repeat=1', ids, 'Fazendo...');
        const g = ((res && res.added) || []).map(a => a.deltaCount + 'x ' + ((a.playerLoot && (a.playerLoot.localizedName || a.playerLoot.itemDesc)) || '')).join(', '); aviso(g ? 'Você recebeu: ' + g : 'Feito.');
      }
    } catch (e) { aviso('Não deu: ' + e.message, true); }
    S.loot = null; lootMenu = {}; desenha();
  }

  // ---------- cliques ----------
  document.addEventListener('click', e => {
    const el = e.target.closest('[data-a]'); if (!el || el.disabled || el.tagName === 'SELECT') return; const a = el.dataset.a, v = el.dataset.v;
    if (a === 'completo') location.href = '/index.html?gtl=completo';
    else if (a === 'aba') { S.aba = v; desenha(); }
    else if (a === 'minimizar') api('POST', '/riotclient/ux-minimize').catch(() => { });
    else if (a === 'fechar') { if (!fechar) { fechar = true; desenha(); setTimeout(() => { fechar = false; desenha(); }, 4000); } else api('POST', '/process-control/v1/process/quit').catch(() => { }); }
    else if (a === 'fila') { localStorage.setItem('gtl_fila', v); S.fase = 'Lobby'; S.lobby = null; desenha(); faz('lobby', 'POST', '/lol-lobby/v2/lobby', { queueId: +v }).then(d => { if (d) S.lobby = d; desenha(); }).catch(() => { S.fase = 'None'; desenha(); }); }
    else if (a === 'treino') { S.fase = 'Lobby'; S.lobby = null; desenha(); faz('lobby', 'POST', '/lol-lobby/v2/lobby', { queueId: 3140, isCustom: true, customGameLobby: { lobbyName: 'Treino ' + Math.floor(Math.random() * 90000 + 10000), lobbyPassword: String(Math.random()).slice(2, 10), configuration: { gameMode: 'PRACTICETOOL', gameMutator: '', gameServerRegion: '', mapId: 11, mutators: { id: 1 }, spectatorPolicy: 'NotAllowed', teamSize: 5 } } })
      .then(() => api('PUT', '/lol-lobby/v2/lobby/partyType', 'closed')).catch(() => { S.fase = 'None'; desenha(); }); }
    else if (a === 'buscar') faz('buscar', 'POST', '/lol-lobby/v2/lobby/matchmaking/search');
    else if (a === 'iniciar') faz('iniciar', 'POST', '/lol-lobby/v1/lobby/custom/start-champ-select');
    else if (a === 'sairlobby') { S.fase = 'None'; S.lobby = null; desenha(); faz('sair', 'DELETE', '/lol-lobby/v2/lobby'); }
    else if (a === 'cancelar') faz('cancelar', 'DELETE', '/lol-lobby/v2/lobby/matchmaking/search');
    else if (a === 'aceitar') { if (S.busca && S.busca.readyCheck) S.busca.readyCheck.playerResponse = 'Accepted'; desenha(); faz('aceitar', 'POST', '/lol-matchmaking/v1/ready-check/accept'); }
    else if (a === 'recusar') faz('recusar', 'POST', '/lol-matchmaking/v1/ready-check/decline');
    else if (a === 'reconectar') faz('reconectar', 'POST', '/lol-gameflow/v1/reconnect');
    else if (a === 'convite') faz('convite', 'POST', '/lol-lobby/v2/received-invitations/' + v + (el.dataset.ok ? '/accept' : '/decline'));
    else if (a === 'hover') { const ac = minhaAcao(S.sel || {}); if (ac) ac.championId = +v; desenha(); api('PATCH', '/lol-champ-select/v1/session/actions/' + el.dataset.acao, { championId: +v }).catch(x => aviso('O client recusou: ' + x.message, true)); }
    else if (a === 'travar') { const ac = minhaAcao(S.sel || {}); if (ac) faz('travar', 'PATCH', '/lol-champ-select/v1/session/actions/' + v, { championId: ac.championId, completed: true }); }
    else if (a === 'banco') faz('banco', 'POST', '/lol-champ-select/v1/session/bench/swap/' + v);
    else if (a === 'reroll') faz('reroll', 'POST', '/lol-champ-select/v1/session/my-selection/reroll');
    else if (a === 'sairsel') faz('sairsel', 'POST', '/lol-lobby/v1/lobby/custom/cancel-champ-select');
    else if (a === 'lootaba') { S.lootAba = v; desenha(); }
    else if (a === 'lootler') { S.loot = null; lootMenu = {}; desenha(); }
    else if (a === 'lootmenu') api('GET', '/lol-loot/v1/player-loot/' + v + '/context-menu').then(m => { lootMenu[v] = m || []; desenha(); }).catch(x => aviso('O client recusou: ' + x.message, true));
    else if (a === 'lootfaz') lootFazer(v, el.dataset.tipo);
  });
  document.addEventListener('input', e => { if (e.target.id === 'busca') filtra(); });
  document.addEventListener('keydown', e => { if (e.target.id === 'busca' && e.key === 'Enter') { const b = [...($('grade') || {}).children || []].find(x => x.style.display !== 'none'); if (b) b.click(); } });
  document.addEventListener('change', async e => {
    const el = e.target, a = el.dataset.a, v = el.dataset.v; if (!a) return;
    try {
      if (a === 'pos') { const eu = (S.lobby && S.lobby.localMember) || {}, p1 = v === '1' ? el.value : eu.firstPositionPreference || '', p2 = v === '2' ? el.value : eu.secondPositionPreference || '';
        await faz('pos', 'PUT', '/lol-lobby/v2/lobby/members/localMember/position-preferences', { firstPreference: p1, secondPreference: p2 }); }
      else if (a === 'slotpos' || a === 'slotcamp') await mudarSlot(+v, a === 'slotpos' ? { positionPreference: el.value } : { championId: +el.value });
      else if (a === 'feitico') { const eu = (S.sel.myTeam || []).find(m => m.cellId === S.sel.localPlayerCellId) || {}; await faz('feitico', 'PATCH', '/lol-champ-select/v1/session/my-selection', v === '1' ? { spell1Id: +el.value, spell2Id: eu.spell2Id } : { spell1Id: eu.spell1Id, spell2Id: +el.value }); }
      else if (el.dataset.a === 'runa' && el.value === 'rec') await runaRecomendada();
      else if (a === 'runa' && el.value) { await faz('runa', 'PUT', '/lol-perks/v1/currentpage', +el.value); runas = null; }
      else if (a === 'skin') await faz('skin', 'PATCH', '/lol-champ-select/v1/session/my-selection', { selectedSkinId: +el.value });
    } catch (x) { }
  });
  async function runaRecomendada() {
    const s = S.sel, eu = (s.myTeam || []).find(m => m.cellId === s.localPlayerCellId) || {}; if (!eu.championId) return aviso('Escolha o campeão antes.', true);
    const l = await api('GET', '/lol-perks/v1/recommended-pages/champion/' + eu.championId + '/position/' + (eu.assignedPosition || 'NONE') + '/map/11'), z = (l || [])[0]; if (!z) return aviso('Sem runas recomendadas.', true);
    await faz('runa', 'POST', '/lol-perks/v1/pages', { name: 'GTL: ' + nome(eu.championId), primaryStyleId: z.primaryPerkStyleId, subStyleId: z.secondaryPerkStyleId, selectedPerkIds: (z.perks || []).map(p => p.id), current: true, isTemporary: true }); runas = null; aviso('Runas recomendadas aplicadas.');
  }
  async function mudarSlot(i, novo) { // Partida rapida: dois campeoes, um por posicao
    const atuais = ((S.lobby && S.lobby.localMember && S.lobby.localMember.playerSlots) || []).map(s => Object.assign({}, s)); while (atuais.length < 2) atuais.push({ championId: 0, skinId: 0, positionPreference: '', perks: '', spell1: 4, spell2: 14 });
    const s = Object.assign(atuais[i], novo);
    if (novo.championId) s.skinId = novo.championId * 1000;
    if (s.championId && s.positionPreference && (novo.championId || novo.positionPreference)) { // runas e feiticos recomendados para a nova combinacao
      try { const z = ((await api('GET', '/lol-perks/v1/recommended-pages/champion/' + s.championId + '/position/' + s.positionPreference + '/map/11')) || [])[0];
        if (z) s.perks = JSON.stringify({ perkIds: (z.perks || []).map(p => p.id), perkStyle: z.primaryPerkStyleId, perkSubStyle: z.secondaryPerkStyleId }); } catch (e) { }
      const smite = 11, base = { JUNGLE: [4, 11], UTILITY: [4, 14], BOTTOM: [4, 7], MIDDLE: [4, 14], TOP: [4, 12] }[s.positionPreference];
      if (base && (s.positionPreference === 'JUNGLE' ? s.spell1 !== smite && s.spell2 !== smite : s.spell1 === smite || s.spell2 === smite || !s.spell1)) { s.spell1 = base[0]; s.spell2 = base[1]; }
    }
    await faz('slot', 'PUT', '/lol-lobby/v1/lobby/members/localMember/player-slots', atuais);
  }

  function CSS() { return 'body{margin:0;background:#101318;color:#e4e4e8;font:14px "Segoe UI",sans-serif}#topo{padding:8px 12px;background:#1b1e27;user-select:none;-webkit-app-region:drag}#topo button,#topo a{-webkit-app-region:no-drag}' +
    '#topo .dir{float:right}a{color:#cdbe91;cursor:pointer}#aviso{padding:0 12px;min-height:18px;color:#9aa}#aviso.erro,.erro{color:#e88}#tela{padding:4px 14px;overflow:auto;height:calc(100vh - 70px)}' +
    'button{background:#232733;color:#e4e4e8;border:1px solid #3a4050;padding:5px 10px;margin:2px;font:inherit;cursor:pointer}button:hover{border-color:#cdbe91}button.sel{background:#2f4f7a}button.ok{background:#245c3c}button.perigo{background:#7a2f2f}button:disabled{opacity:.4}' +
    '.grande{font-size:18px}.enorme{font-size:28px;padding:14px 40px}.fraco{color:#969aa5}.caixa{background:#1b1e27;padding:8px;margin:8px 0}.linha{margin:4px 0}.cols{display:flex;gap:30px}.eu{color:#cdbe91}' +
    'select,input{background:#1b1e27;color:#e4e4e8;border:1px solid #3a4050;padding:4px;font:inherit}.grade{max-height:300px;overflow:auto;margin-top:6px}.grade button{width:130px;text-align:left}table td{padding:2px 8px}h2,h3{margin:8px 0 4px;font-weight:600}'; }

  window.__gtl = { S, conectado: () => vivo, desenha, ler }; // para diagnostico
  conectar(); ler(); setTimeout(() => { if (!S.filas.length) carregarFilas(); }, 1500);
  }
})();
