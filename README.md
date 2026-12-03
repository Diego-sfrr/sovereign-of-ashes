# Sovereign of Ashes (Ecos do Trono Vazio)

Roguelike deckbuilder de estratégia divina e fantasia sombria, feito em Unity (C#).

> **Como foi feito:** o código foi gerado com IA (Claude, da Anthropic), e as artes com Gemini. A ideia do jogo, as
> regras, a história e as decisões de design são minhas, e eu testei e ajustei cada versão jogando. É um experimento
> de desenvolvimento assistido por IA, não um projeto em que escrevi o código à mão.

Arquitetura, diagramas e regras: [ARQUITETURA.md](ARQUITETURA.md).

## Como jogar (2 minutos de configuração)

1. Instale o [Unity Hub](https://unity.com/download) e, por ele, um Editor **LTS** (2022.3 ou Unity 6).
2. No Hub: **New project → 3D (Built-In Render Pipeline)**. "Universal 3D" também funciona.
3. Copie a pasta `Assets/_Project` deste repositório para dentro de `Assets/` do projeto.
4. Na cena aberta: **GameObject → Create Empty**, e no Inspector **Add Component → Sovereign Game View**.
   (O `SovereignBootstrapper` é adicionado junto, automaticamente.)
5. Aperte **Play**.

Nenhum asset é necessário: sem configuração, a partida usa o conteúdo padrão (baralho de 10 cartas,
receitas de alquimia, a civilização "Filhos da Cinza" e ondas de invasores).

### Controles

| Ação | Como |
|---|---|
| Jogar carta com alvo | Clique na carta, depois no setor destacado do tabuleiro |
| Jogar carta de uso imediato | Clique na carta ("Uso imediato") |
| Cancelar seleção | Botão direito do mouse |
| Ler uma carta em tamanho grande | Passe o mouse sobre ela na mão |
| Ver detalhes de um setor | Passe o mouse sobre ele (com uma carta de infusão selecionada, mostra o que ela faria ali; com invasor, mostra o retrato) |
| Abrir o Grimório (receitas de alquimia) | Botão **GRIMÓRIO** ou tecla **G**; **Esc** fecha |
| Pausar (continuar, configurações, reiniciar, menu principal) | **Esc** durante a partida |
| Encerrar o turno | Botão **ENCERRAR TURNO** |

### Menu e configurações

Ao abrir o jogo aparece o **menu principal** (Jogar agora, Como jogar, Configurações, Sair). Em **Configurações**, salvas automaticamente:
**Dificuldade** (Fácil / Normal / Difícil: vida do Núcleo, Fé inicial e crescimento das invasões), **Tela cheia**, **Animações** (normal/rápidas) e **Semente** (0 = aleatória; o mesmo número repete a partida). Dificuldade e semente valem a partir da próxima partida. **Música** e **Efeitos** têm volume próprio de 0 a 10.

**Alquimia (19 receitas):** além das 6 fusões iniciais há 7 combinações novas (Pira do Terror, Carrasco Carmesim, Astrolábio, Oráculo, Aberração, Relicário de Sangue, Névoa do Medo) e 6 evoluções (Forja Eterna, Golem de Magma, Mártir, Fênix, Ceifador, Altar Profano), em que um elemento já criado + um conceito vira algo maior. Os elementos agem sozinhos no fim do turno: queimam o anel inteiro, curam o Núcleo, repelem invasores, giram o anel sozinhos ou rendem Fé. O Grimório (G) rola para mostrar todas.

**Dificuldade:** no Normal e no Difícil os invasores novos chegam mais fortes a cada poucos turnos (vida e, depois, ataque) e as ondas são maiores; o Fácil não reforça ninguém.

**Cartas de nicho:** além das cartas básicas, as Oferendas trazem cartas para estilos específicos (Maré de Cinzas contra hordas, Muro de Chamas/Fundição/Carne Florescente para fusões em massa, Sangria e Golpe Sanguessuga para sangue, Veredito e Debandada para controle, Giro Duplo e Pêndulo para rotação, Confissão e Colheita Sagrada para Fé e heresia). Cada civilização tem um tema e toda Oferenda traz ao menos uma carta dele.

**Painéis recolhíveis:** durante a partida cada seção dos painéis (Civilizações, Ao fim deste turno, Invasores, Mandamentos, Crônica e Intervenção) tem um botão `-`/`+` para abrir e fechar; com a Crônica fechada o tabuleiro ganha espaço. O jogo lembra o que você deixou fechado.

**Interface e controles:** em **Configurações → Interface e controles** dá para deixar a tela do seu jeito. *Tamanho na
partida* (Menor a Grande) escala tudo de uma vez; *Cores do jogo* troca entre **Esmeralda** (verde, o visual novo) e
**Brasa** (dourado); *Folhagem* liga ou desliga as vinhas e folhas dos painéis. O botão **TAMANHO E VISIBILIDADE...**
abre uma tela com uma linha para cada elemento da partida (painéis de civilizações, Crônica e Intervenção, legenda dos
anéis, faixa de turno, texto de ajuda, dicas guiadas, aviso de conquista, botões do alto, Mandamentos, pilhas, cartas da
mão e ENCERRAR TURNO): cada um pode ficar *Normal*, *Discreto* (transparente, sem sair do lugar) ou *Oculto*, e o tamanho
vai de 60% a 140%, com uma prévia ao vivo. **RESTAURAR** volta tudo ao normal; **TELA COMPLETA** e **TELA SIMPLES** são
atalhos. Esconder um elemento só tira o desenho, a regra do jogo continua.

**História:** o jogo tem lore próprio (ver `HISTORIA.md`): o Primeiro Soberano que partiu, o Núcleo que é âncora e prisão, a Razão como despertar. A Crônica abre com o mito, cada civilização tem sua frase, os invasores falam na primeira vez que surgem, o Inquisidor tem fala própria no turno 10 e na morte, e a tela de fim de jogo mostra um epílogo (vitória por civilização; derrota pela causa).

**Áudio:** música (tema do menu e tema de batalha, em loop contínuo) e 21 efeitos sonoros (cartas, alquimia, dano no Núcleo, Fé, anéis girando, heresia, vitória/derrota...). Tudo é **sintetizado por código** ao abrir o jogo, sem arquivos de som.

**Civilizações:** antes do pacto você escolhe sua seita: **Filhos da Cinza** (equilibrada), **Forjadores do Abismo** (Poder 8 e um Golem inicial), **Flagelantes do Eclipse** (cada carta de Sangue ou Medo cura o Núcleo, mas a Razão sobe 2 por turno) ou **Eremitas do Tempo** (girar anel de graça, Razão só sobe nos turnos pares).

**Intervenção Divina:** o painel ao lado do tabuleiro gasta Fé para **girar um anel 1 casa** (1 Fé) para qualquer lado ou **congelá-lo** (2 Fé): ele ignora a próxima rotação programada. Só 1 intervenção por turno; a previsão de marcha já mostra o efeito.

**Pactos e Oferendas:** antes de cada partida você escolhe 1 de 3 **Pactos** (regras especiais com vantagem e preço, como "Mão Larga" ou "Mundo em Rotação"), ou segue sem pacto. A cada 3 turnos surge uma **Oferenda Divina**: escolha 1 de 3 cartas para levar ao baralho (ou recuse e ganhe +1 de Fé). O pool tem 10 cartas novas, entre elas **Giro Divino / Contragiro** (giram um anel inteiro), **Exílio** (empurra um invasor para fora) e **Dízimo de Sangue** (vida por Fé).

**Novos invasores:** o **Profanador** destrói o elemento do setor em que chega; o **Arauto Herege** e o **Inquisidor** (chefe do turno 10) somam Razão às civilizações a cada turno. No modo infinito eles escalam sem parar.

**Conquistas:** 21 conquistas ganhas jogando (primeiro sangue, mestre alquimista, vencer sem dano, chegar ao turno 50 no modo infinito...). Veja a lista e o progresso em **CONQUISTAS** no menu; um aviso desce do topo quando você ganha uma. O progresso fica salvo.

**Modo infinito (hardcore):** botão no menu principal. As ondas nunca acabam (Cultistas todo turno, Colossos de 2 em 2 a partir do turno 4, uma orda dobrada a cada 5 turnos, e todos ficam mais fortes a cada 10 turnos), com a dificuldade Difícil fixa. Não há vitória: o objetivo é bater o recorde de turnos, que fica salvo e aparece no botão.

### Barra do topo

- **Fé em cristais:** um por ponto de capacidade. Cristal aceso = Fé disponível; apagado = vazio. Ao ganhar Fé os
  cristais novos "estouram"; ao gastar, os gastados se dissolvem. O custo de cada carta é um cristal igual.
- **Vida do Núcleo em corações** (até 10; com vida alta cada coração vale vários pontos), com preenchimento parcial.
  Ao levar dano os corações atingidos tremem e deixam um rastro claro; com vida baixa (25% ou menos) pulsam em vermelho.
- **Trilha de turnos** na borda inferior: um segmento por turno até a vitória.

### Objetivo

Sobreviva **20 turnos** com o Núcleo Divino de pé.

- Invasores surgem nos **Ermos Externos** e marcham um anel por turno até o Núcleo, seguindo o setor
  **alinhado** naquele turno. A rotação dos anéis muda o caminho deles.
- Sua civilização devota combate os invasores, mas a **Razão** dela cresce todo turno.
  No máximo, ela vira **herege** e passa a atacar o Núcleo. Use **Sermão** para conter isso.
- O painel **"Ao fim deste turno"** mostra quais anéis vão girar e qual onda vai chegar.
- **Intenção dos invasores:** na sua vez, cada invasor mostra para onde vai marchar (pontos até o setor de
  destino, já contando a rotação prevista): seta dourada = avança, escudo = bloqueado, espada = ataca o Núcleo.
  Os **números nas bordas** do anel externo são as posições angulares: a marcha alinha invasor e destino pelo
  mesmo número.
- **Alquimia:** as cartas "Infundir" manifestam conceitos; jogar um conceito sobre outro os funde em um
  elemento que age sozinho (Forja queima invasores, Golem bloqueia a marcha, Santo acalma a Razão,
  Espectro drena vida, Cinzas e Altar rendem Fé). **A ordem importa**: veja as receitas no Grimório.

## Testes automáticos

No Unity: **Window → General → Test Runner → EditMode → Run All**.

## Personalizar

Tudo em **Create → Sovereign of Ashes** (cartas, efeitos, receitas, invasores, ondas, Mandamentos,
perfis de Fé, de turnos e de civilização). Arraste os assets nos campos do `SovereignBootstrapper`;
qualquer campo vazio continua usando o conteúdo padrão.

### Pinturas da interface

Pinturas geradas no Gemini, carregadas de `Assets/_Project/Resources` (sem elas a interface usa os desenhos
em pixel art gerados por código):

| Pasta | Arquivos | Uso |
|---|---|---|
| `UI/` | `backdrop`, `defeat`, `victory`, `cardback` | Fundo atrás do tabuleiro, telas de fim de jogo, verso das cartas nas pilhas |
| `Portraits/` | `ash_cultist`, `void_colossus`, `civ_devout`, `civ_heretic` | Painel de invasores, tooltip do setor e painel da civilização (o retrato muda se ela virar herege) |

Um invasor novo ganha retrato colocando `Portraits/<id do invasor>.jpg`. Os originais ficam em `ArtSource/`
(fora do build). A importação (sem compressão, bilinear) é configurada pelo `PaintingImporter`.

### Arte das cartas

Cada carta usa a ilustração `Assets/_Project/Resources/CardArt/<id da carta>.png`, se ela existir
(ex.: `fire_spear.png`). Sem imagem, a carta mostra o sprite em pixel art gerado por código.
A importação (sem compressão, com mipmaps, até 512px) é configurada sozinha pelo `CardArtImporter`.
Os originais em 2048px, gerados pelo Gemini, ficam em `ArtSource/Cards` (fora do build).

## Estrutura

```
Assets/_Project/
  Scripts/
    Core, Board, Alchemy, Cards, Civilization, Rules, Economy, Invaders, Turns   regras em C# puro
    Session        monta a partida (GameSession), conteúdo padrão, crônica e ações do jogador
    Presentation   bootstrapper, interface (tabuleiro gerado + HUD) e geometria de clique
  Tests/           testes EditMode (NUnit)
```

## Publicar uma versão nova para os amigos

Um comando só (Unity Hub aberto):

```powershell
.\publicar-versao.ps1 -Version 0.4.0 -Notes "Novo chefe e ajustes"
```

Ele grava a versão, roda os testes (para se algum falhar), gera o build do Windows e o **APK** do Android, atualiza a
pasta e o `SovereignOfAshes-Windows.zip` na área de trabalho, calcula o SHA-256 dos dois arquivos e escreve
`tools\version.json`. O jogo consulta o endereço `SupportInfo.UpdateManifestUrl` ao abrir e mostra "Nova versão
disponível".

### Atualizar sem desinstalar

- **No celular conectado por cabo:** `.\atualizar-celular.ps1` (ou `-Build` para gerar o APK antes). Usa `adb install -r`:
  o Android troca o app por cima e o progresso fica guardado. O script mostra a versão antes e depois e confere que a
  data da primeira instalação não mudou.
- **Para quem recebeu o APK:** é só abrir o APK novo; o Android pergunta "Atualizar?". Funciona porque o APK sai sempre
  assinado com a mesma chave (a chave de depuração do Unity em `%USERPROFILE%\.android\debug.keystore`, **faça backup
  dela e nunca troque**) e o `versionCode` sobe a cada APK gerado (`SovereignSetup.BuildAndroid`).
- **Dentro do jogo (atualização automática):** se o `version.json` trouxer links diretos com SHA-256 (campos `apkUrl` +
  `apkSha256` para Android e `zipUrl` + `zipSha256` para Windows), o botão **ATUALIZAR AGORA** do menu baixa o arquivo,
  confere o SHA-256 e instala por cima: no Android abre o instalador do sistema (a pessoa libera "instalar desta fonte"
  uma vez e confirma); no Windows o jogo fecha, um script copia os arquivos novos por cima da pasta e abre o jogo de
  novo. Sem os links diretos, o botão só abre a página de download.

Os links diretos precisam ser **https** e de um lugar que entregue o arquivo de verdade (o MediaFire não serve). O jogo
já sai configurado para as **Releases do repositório público do GitHub** (`Diego-sfrr/sovereign-of-ashes`):
`SupportInfo.UpdateManifestUrl` aponta para
`https://github.com/Diego-sfrr/sovereign-of-ashes/releases/latest/download/version.json` e `tools\release-repo.txt` tem a
linha `Diego-sfrr/sovereign-of-ashes`. Com esse arquivo presente, o `publicar-versao.ps1` **cria uma release pública**
`v<versão>` com o zip, o APK e o `version.json` (o endereço fixo acima passa a servir sempre a release mais recente).
Para publicar em outro lugar, apague `tools\release-repo.txt` e use `-ZipUrl`/`-ApkUrl` com links próprios, ou um gist
(`tools\gist-id.txt`) — e troque a constante, porque ela fica gravada em cada build já entregue.

O que o jogo envia: ao abrir, **uma** requisição GET ao endereço acima (como qualquer navegador: o IP e o `User-Agent`
padrão do Unity, nada da partida nem de conta). Sem internet, não acontece nada. Conferido na 0.4.1
observando as conexões TCP do processo logo depois de abrir o jogo: 40 s no Windows e 50 s no Android (app
reiniciado do zero, parado no menu inicial). Nos dois só apareceram `github.com` e o servidor de arquivos do GitHub,
nenhuma conexão para a Unity (no Android, 2 destinos e 2 consultas de DNS). A medição cobre a abertura e o menu, não
uma partida inteira nem os botões que abrem o navegador (Feedback e Apoie o criador). A 0.4.0 ainda carregava
os pacotes de analytics e de compras da Unity (`com.unity.analytics`, `com.unity.purchasing`) e, ao abrir, se conectava a
`config.uca.cloud.unity3d.com` e `cdp.cloud.unity3d.com`; esses pacotes foram removidos na 0.4.1.

### Aviso do Google Play Protect no Android

Ao instalar o APK, e também ao atualizar pelo botão ATUALIZAR AGORA, o Play Protect pode mostrar **"Este app pode ser
nocivo"**. Na versão 0.4.1 isso aconteceu num aparelho de teste (02/12/2026): a análise na nuvem do Google devolveu
"possivelmente indesejado" (`POTENTIALLY_UNWANTED`) do tipo `generic_malware`, sem citar nenhuma família de vírus
conhecida, e o Google não informa o motivo. Não dá para provar de fora que um app não é nocivo, mas dá para conferir: o
código-fonte está neste repositório; o SHA-256 dos arquivos está nas notas da Release; o APK pede só duas permissões do
Android, `INTERNET` e `REQUEST_INSTALL_PACKAGES` (esta serve para o atualizador do jogo abrir o instalador do sistema); e
a rede do jogo foi medida (parágrafo acima). Só instale se confiar: toque em "Mais detalhes" e escolha "Instalar mesmo
assim" (o nome do botão pode variar no aparelho). Não é preciso desligar o Play Protect.

### Testar a atualização sem publicar nada

O jogo aceita um servidor do próprio computador (só `127.0.0.1`/`localhost`): no Windows com
`-sovereign-update-url http://127.0.0.1:8765/version.json` (e `-sovereign-update-auto` para confirmar sozinho); no Android
com os extras `sovereign_update_url` / `sovereign_update_auto` da intent (`adb reverse tcp:8765 tcp:8765`). Para isso o
build precisa sair com `-sovereign-test-updater` (libera http só nesse build de teste).
