(()=>{const T=window.__ll={t0:performance.now(),m:{},fim:0,raf:0,bloq:{}};
window.addEventListener('riotPlugin.pluginLoading',e=>{T.m[e.detail.plugin]=[performance.now()]});
window.addEventListener('riotPlugin.pluginLoaded',e=>{(T.m[e.detail.plugin]||=[0]).push(performance.now())});
window.addEventListener('riotPlugin.allPluginsLoaded',()=>{T.fim=performance.now()});

// 1. Modulos que nao entram: saem do mapa antes de o carregador da Riot ler
const FORA=new Set('lol-store lol-yourshop lol-tft lol-tft-troves lol-clash lol-esports-spectate lol-highlights lol-new-player-experience lol-event-hub lol-jade'.split(' ').map(x=>'rcp-fe-'+x));
const podar=g=>{g.sequence=g.sequence.filter(p=>!FORA.has(p));g.lazy=(g.lazy||[]).filter(p=>!FORA.has(p));for(const p in g.dependencies){if(FORA.has(p))delete g.dependencies[p];else g.dependencies[p]=g.dependencies[p].filter(d=>!FORA.has(d))}return g};
// Classic ('jade'): a selecao de campeoes pergunta por ele na abertura; um substituto vazio responde e informa as filas do modo
const CLASSIC='rcp-fe-lol-jade';
const ap=podar;const podar2=g=>{ap(g);g.sequence.push(CLASSIC);g.dependencies[CLASSIC]=[];return g};
document.addEventListener('riotPlugin.announce:'+CLASSIC,e=>e.registrationHandler(async()=>({JADE_QUEUE_IDS:[4300,4301,4302,4303,4304,4305,4306,4307,4308,4309,4310,4311,3260,3261,3262,4320,4321],show(){},hide(){}})));

// Trava do 'rcp-fe-lol-postgame': se um modulo final nao responder, a abertura segue e ele termina por tras
const LIMITE={'rcp-fe-lol-postgame':6000,'rcp-fe-lol-loot':6000,'rcp-fe-lol-leagues':6000,'rcp-fe-lol-kickout':3000};
const disp=document.dispatchEvent;
document.dispatchEvent=function(e){const n=e.type.startsWith('riotPlugin.announce:')&&e.type.slice(20),ms=LIMITE[n];
if(ms){const rh=e.registrationHandler;e.registrationHandler=reg=>rh(prov=>{let ok=false;const p=Promise.resolve(reg(prov)).finally(()=>{ok=true});
return Promise.race([p,new Promise(r=>setTimeout(()=>{if(ok)return;(T.lentos||=[]).push(n);console.warn('[gtl] '+n+' demorou; a abertura segue sem esperar');r({})},ms))])})}
return disp.call(this,e)};

const parse=JSON.parse;
JSON.parse=function(s,r){const v=parse.call(this,s,r);if(v&&v.sequence&&v.dependencies&&v.lazy){try{podar2(v);T.podado=v.sequence.length;JSON.parse=parse}catch(e){T.erro=String(e)}}return v};
const rj=Response.prototype.json;
Response.prototype.json=async function(){const v=await rj.call(this);if(v&&v.sequence&&v.dependencies&&v.lazy&&!T.podado){podar2(v);T.podado=v.sequence.length;Response.prototype.json=rj}return v};

// Consultas que nao servem para jogar nem para o loot: respondem 'nada' aqui mesmo, sem ocupar o motor
const NADA=/datadog_rum_config|^\/(telemetry|tracing|error-monitor|performance)\/|^\/lol-(activity-center|npe-rewards|event-hub|store|yourshop|directx-upgrade|mac-graphics-upgrade|tencent-diagnostic-assistant|kr-shutdown-law|honeyfruit|pft|esport-stream-notifications|marketing-preferences)\//;
// Depois de tudo pronto, o client ainda segura a tela de carga por 5 s ou mais esperando a pagina de propaganda
const FIXO={'/lol-lock-and-load/v1/home-hubs-waits':'{"initialWait":0,"additionalWait":0}','/lol-lock-and-load/v1/should-wait-for-home-hubs':'false','/lol-npe-rewards/v1/get_poro_experiments':'{"coopAiRoutingExperiment":null}'};
window.addEventListener('riotPlugin.allPluginsLoaded',()=>setTimeout(()=>window.dispatchEvent(new Event('homeHubsAreLoaded')),0));
// Sem pagina inicial: sempre que ela ficar ativa (ao abrir, ao sair do lobby ou do loot), vai para Jogar
window.addEventListener('riotPlugin.allPluginsLoaded',()=>{let ocupado=false;setInterval(async()=>{if(ocupado||!document.querySelector('.rcp-fe-viewport-persistent > .screen-root.active'))return;
const b=document.querySelector('.play-button-component.enabled .play-button-container');if(!b)return;ocupado=true;
try{const f=await (await ft.call(window,'/lol-gameflow/v1/gameflow-phase')).json();if(f==='None'||f==='Lobby'){b.click();T.jogar=T.jogar||Math.round(performance.now())}}catch(e){}ocupado=false},1000)});
const VAZIO='data:application/json,';// Protecao: se um endereco respondido aqui for pedido mais de 20 vezes em 10 s, a interface esta insistindo (espera outro
// formato); a partir dai o pedido segue para o motor. Ja aconteceu de o painel de amigos repetiu um pedido do Clash ~350x/s.
const insiste={},liberado=new Set();
const troca=c=>{if(liberado.has(c))return undefined;const v=c in FIXO?FIXO[c]:NADA.test(c)?'null':undefined;if(v===undefined)return v;
  const a=Date.now(),l=insiste[c]=(insiste[c]||[]).filter(x=>a-x<10000);l.push(a);if(l.length>20){liberado.add(c);(T.liberados||=[]).push(c);console.warn('[gtl] '+c+' pedido demais; liberado para o motor');return undefined}return v};const conta=c=>{const k=c.split('/')[1];T.bloq[k]=(T.bloq[k]||0)+1};
const cam=u=>String(u).replace(/^https:\/\/[^/]*127\.0\.0\.1:\d+/,'');
const ab=XMLHttpRequest.prototype.open;
XMLHttpRequest.prototype.open=function(m,u,...r){const c=cam(u),v=troca(c);if(v!==undefined){conta(c);this.setRequestHeader=()=>{};return ab.call(this,'GET',VAZIO+encodeURIComponent(v),...r)}return ab.call(this,m,u,...r)};
const ft=window.fetch;
window.fetch=function(u,o){const c=cam(u&&u.url||u),v=troca(c);if(v!==undefined){conta(c);return Promise.resolve(new Response(v,{status:200,headers:{'content-type':'application/json'}}))}return ft.call(this,u,o)};

// Fim de partida direto ao lobby: pula honra e comemoracoes, fecha as estatisticas, volta ao lobby e marca como vistos
// os avisos de honra recebida, recompensas, maestria e comemoracoes. Recompensa que pede escolha fica para voce.
const API=(m,u,c)=>ft.call(window,u,{method:m,headers:{'content-type':'application/json'},body:c===undefined?undefined:JSON.stringify(c)}).then(r=>{(T.fim_partida||=[]).push(m+' '+u.split('/').slice(1,4).join('/')+' '+r.status);return r}).catch(()=>null);
let faseAtual='',pulou=0;
const vistos=async()=>{
  for(const u of ['/lol-honor-v2/v1/level-change/ack','/lol-honor-v2/v1/mutual-honor/ack','/lol-honor-v2/v1/reward-granted/ack','/lol-honor-v2/v1/late-recognition/ack','/lol-champion-mastery/v1/notifications/ack'])API('POST',u);
  try{const g=await (await ft.call(window,'/lol-rewards/v1/grants')).json();const ids=(g||[]).filter(x=>x&&x.info&&x.info.viewed===false&&!/SELECT/i.test(String(x.info.status))).map(x=>x.info.id);if(ids.length)API('PATCH','/lol-rewards/v1/grants/view',ids)}catch(e){}
  try{const n=await (await ft.call(window,'/lol-player-messaging/v1/celebration/notification')).json();for(const x of [].concat(n||[]))if(x&&x.id)API('DELETE','/lol-player-messaging/v1/celebration/notification/'+x.id+'/acknowledge')}catch(e){}
};
const aoEvento=(uri,d)=>{
  if(uri==='/lol-gameflow/v1/gameflow-phase'){const de=faseAtual;faseAtual=d;
    if(d==='PreEndOfGame'&&pulou!==1){pulou=1;API('POST','/lol-pre-end-of-game/v1/skip-pre-end-of-game')}
    if(d==='EndOfGame'&&pulou!==2){pulou=2;(async()=>{let fila=0,custom=true;try{const g=await (await ft.call(window,'/lol-gameflow/v1/session')).json();fila=g&&g.gameData&&g.gameData.queue&&g.gameData.queue.id;custom=!!(g&&g.gameData&&g.gameData.isCustomGame)}catch(e){}
      const r=await API('POST','/lol-lobby/v2/play-again');if(r&&r.ok)return;
      await API('POST','/lol-end-of-game/v1/state/dismiss-stats');if(fila>0&&!custom)API('POST','/lol-lobby/v2/lobby',{queueId:fila})})()}
    if((d==='Lobby'||d==='None')&&/EndOfGame|PreEndOfGame|WaitingForStats|TerminatedInError/.test(de)){pulou=0;setTimeout(vistos,3000);setTimeout(vistos,15000)}}
  else if(uri==='/lol-pre-end-of-game/v1/currentSequenceEvent'&&d&&d.name&&faseAtual==='PreEndOfGame')API('POST','/lol-pre-end-of-game/v1/complete/'+encodeURIComponent(d.name));
};
// escuta a conexao que a propria interface abre com o motor (so le o fim de cada aviso; nao interpreta os grandes)
const WSo=window.WebSocket;
window.WebSocket=function(u,p){const w=p===undefined?new WSo(u):new WSo(u,p);try{w.addEventListener('message',e=>{const x=e.data;if(typeof x!=='string'||x.length>20000)return;
  const m=/"uri":"(\/lol-(?:gameflow\/v1\/gameflow-phase|pre-end-of-game\/v1\/currentSequenceEvent))"\}\]$/.exec(x);if(!m)return;try{aoEvento(m[1],JSON.parse(x)[2].data)}catch(e){}})}catch(e){}return w};
window.WebSocket.prototype=WSo.prototype;for(const k of ['CONNECTING','OPEN','CLOSING','CLOSED'])window.WebSocket[k]=WSo[k];

// 2. Animacoes: terminam na hora, sem repetir (os avisos de fim continuam chegando ao client)
const css='*,*::before,*::after{animation-duration:1ms!important;animation-delay:0s!important;animation-iteration-count:1!important;transition-duration:0s!important;transition-delay:0s!important;backdrop-filter:none!important;scroll-behavior:auto!important}';
const folha=new CSSStyleSheet();folha.replaceSync(css);
// Botoes de telas que nao existem mais, propaganda e enfeites
const menos=new CSSStyleSheet();menos.replaceSync('.menu_item_navbar_demacia,.menu_item_navbar_tft,.menu_item_navbar_tftu,.menu_item_TFT,.menu_item_navbar_clash,.menu_item_navbar_yourshop,.menu_item_navbar_store,[class*=menu_item_event_hub],[class*=menu_item_EVENT_HUB],.currency-rp-top-up,.bug-report-button,.particle-glow-overlay,.pip-cta-intro,.pip-cta-loop-anim,[class*=activity-center__background],.activity-center,lol-uikit-vignette-celebration-layer,.vignette-celebration,.activity-center-application,.menu_item_navbar_league,.parties-background .uikit-background-switcher{display:none!important}');
document.adoptedStyleSheets=[folha,menos];
// Animacoes SVG (SMIL) nao obedecem ao CSS: o contorno animado dos botoes redesenhava a tela ~40 vezes por segundo.
const pausar=n=>{if(n.nodeType!==1)return;if(n.tagName==='svg'&&n.pauseAnimations)n.pauseAnimations();if(n.querySelectorAll)for(const s of n.querySelectorAll('svg'))s.pauseAnimations&&s.pauseAnimations()};
const vigiar=r=>new MutationObserver(l=>{for(const m of l)for(const n of m.addedNodes)pausar(n)}).observe(r,{childList:true,subtree:true});
vigiar(document);
const at=Element.prototype.attachShadow;
Element.prototype.attachShadow=function(o){const r=at.call(this,o);try{r.adoptedStyleSheets=[folha,menos];vigiar(r)}catch{}return r};

// 3. Videos: os que repetem ficam parados no primeiro quadro; os de passagem correm 16x
const play=HTMLMediaElement.prototype.play;
HTMLMediaElement.prototype.play=function(){if(this.tagName==='VIDEO'){if(this.loop){this.pause();return Promise.resolve()}try{this.playbackRate=16}catch{}}return play.call(this)};
document.addEventListener('play',e=>{const v=e.target;if(v.tagName==='VIDEO'){if(v.loop)v.pause();else v.playbackRate=16}},true);
})();
