# Game Tools Launcher (GTL)

[English](README.md)

Um programa pequeno de bandeja do Windows para quem joga jogos da Riot e da Steam: troca de conta da Riot, abre qualquer jogo instalado com um clique, deixa você offline no chat e mantém o PC leve enquanto você joga. Um único .exe, em português e inglês.

![Build](https://github.com/C0ffiz/Game-Tools-Launcher/actions/workflows/build.yml/badge.svg)

## Download

Baixe o `GameToolsLauncher.exe` na [versão mais recente](https://github.com/C0ffiz/Game-Tools-Launcher/releases/latest) e abra. Não tem instalador.

- Windows 10 ou 11, 64 bits. O .NET Framework 4.8 que ele usa já vem no Windows.
- O .exe não é assinado; na primeira vez o SmartScreen pode avisar: *Mais informações* → *Executar assim mesmo*.
- Cada versão traz também um arquivo `.sha256` para conferir o download.

## O que ele faz

**Contas e jogos** (clique no ícone da bandeja)
- Troca de conta da Riot no estilo do TcNo: guarda a sessão "manter conectado" de cada conta e troca, com o Riot Client fechado. As contas aparecem pelo login da Riot, a que está em uso fica destacada, e as do TcNo Account Switcher são trazidas na primeira vez.
- Mostra só os jogos instalados: Riot (LoL, VALORANT, TFT, LoR, 2XKO) e Steam, além de só o Riot Client ou só a Steam. Escolha a conta, o jogo e clique em Abrir: o jogo abre direto.
- **Offline**: aparecer offline no chat da Riot, embutido (sem outro programa).

**Modo jogo** (liga sozinho quando um jogo conhecido está aberto)
- Enquanto o jogo está na frente, congela ou segura os programas que você escolheu e libera RAM. Saiu com Alt-Tab, solta tudo na hora.
- Cada jogo pode ter o seu perfil; o padrão começa vazio, então nada é mexido até você escolher.

**Otimizar o PC para jogos** (menu da bandeja)
- Uma tela com os programas abertos (e o que fazer com eles ao jogar: segurar, congelar, fechar e reabrir depois), os programas que iniciam com o Windows, os serviços de outros programas e os serviços e drivers do Windows que dá para desligar.
- Predefinições (recomendada, máximo, leve, nenhuma), perfil por jogo e caixas de seleção para agir em vários itens. As mudanças se salvam sozinhas. O que precisa de administrador é aplicado de uma vez, com um único aviso do Windows.

**Outras ferramentas**
- **Desempenho dos jogos**: um relatório por jogo (processador, RAM livre, ping até o roteador e até a internet, tempo na frente). O LoL soma FPS e tempo de quadro dos registros dele; o VALORANT soma um relatório por partida.
- **Logs**: uma pasta por jogo.
- **Resolução**: troca para resoluções esticadas na frequência nativa do monitor; criar resoluções novas pede placa NVIDIA (com outras placas, use as que o Windows já oferece).
- **Medir a rede ao vivo**: ping até o roteador e até a internet, para achar o melhor lugar do roteador ou do PC.
- **League of Legends**: abrir, mostrar, reiniciar e fechar; o client vem para a frente ao abrir; o ícone da bandeja mostra o ícone do LoL na cor da fase (amarelo abrindo ou na fila, azul no menu, verde em partida). *Client leve* opcional (veja abaixo).
- **VALORANT**: abrir, reiniciar e fechar; vídeos do menu personalizados (a galeria já vem com 7 vídeos feitos para o projeto, em `assets/galeria`, baixados uma vez em segundo plano); o ícone da bandeja mostra o ícone do VALORANT na cor do estado do modo jogo.

## Observações

- Tudo o que o programa guarda fica em `%LOCALAPPDATA%\GameToolsLauncher`. As sessões da Riot ficam cifradas com a chave do seu usuário do Windows (DPAPI) e não saem do PC.
- Nada é injetado nos jogos e o Vanguard nunca é mexido. Não há automação na seleção de campeão nem nas partidas.
- O **client leve** é opcional e vem desligado: ele carrega uma DLL pequena na interface do client do LoL (`LeagueClientUx`, não no jogo) para tirar loja, eventos e animações, e pode trocar a página inicial por uma mínima. Ligar pede permissão de administrador. Use por sua conta e risco.
- O modo offline usa a técnica do [Deceive](https://github.com/molenzwiebel/Deceive) e baixa o certificado público que o projeto Deceive publica para o endereço local do chat.
- Parar serviços ao jogar usa duas tarefas agendadas na pasta *Game Tools Launcher* do Agendador de Tarefas, criadas na primeira vez que você escolhe serviços, para o Windows não pedir permissão a cada partida.

## Compilar

```powershell
git clone https://github.com/C0ffiz/Game-Tools-Launcher.git
cd Game-Tools-Launcher
./build.ps1
```

O resultado é `bin\GameToolsLauncher.exe`. A parte em C# não precisa de nada além do Windows. A DLL do client leve precisa do Visual Studio Build Tools com C++; sem ele, o `build.ps1` compila sem o client leve (ou use `./build.ps1 -NoLightClient`). O GitHub Actions compila a cada envio e publica uma versão a cada tag `v*`.

## Créditos e licença

- [Deceive](https://github.com/molenzwiebel/Deceive) (GPL-3.0): a técnica do chat offline, reescrita aqui.
- [TcNo Account Switcher](https://github.com/TCNOco/TcNo-Acc-Switcher): a ideia da troca de contas e a importação das contas salvas nele.
- Cabeçalhos da API C do [Chromium Embedded Framework](https://github.com/chromiumembedded/cef) (BSD), em `third_party/cef`.

Licença [GPL-3.0](LICENSE). Sem ligação com a Riot Games nem com a Valve.
