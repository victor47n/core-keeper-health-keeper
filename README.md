# Health Keeper 1.0

Barras de vida acima das criaturas e de outros jogadores, para Core Keeper 1.3.1. Só cliente: cada jogador que quiser ver as barras instala o mod.

Alternativa ao Enemy Health Bars (moorowl). Histórico em `CHANGELOG.md`, licença em `LICENSE`.

## Como funciona
- Só script: sem AssetBundle nem prefab. O jogo compila o `.cs` ao carregar, como no Door Keeper.
- A cada frame, o mod lê a vida das criaturas no mundo ECS do cliente (`HealthCD`) e acha o objeto gráfico de cada uma (`Manager.memory.TryGetEntityMono`). A barra vira filha desse objeto, então acompanha o sprite da criatura sem atraso.
- Faixa de "dano recente": mostra quanto o último golpe tirou e depois encolhe até o valor novo.
- Barra cinza quando a criatura está imune.
- Esconde a barra quando a criatura está num arbusto ou dentro da parede, ou quando a interface do jogo está oculta.
- Chefes ficam de fora (o jogo já mostra a barra deles).

## Histórico dos testes
- 0.1: nenhuma barra. Um erro no menu principal desligava o mod de vez.
- 0.2: nenhuma barra visível. As barras eram desenhadas fora da tela porque o jogo desenha tudo relativo a uma origem que segue a câmera (`RenderOrigo`).
- 0.3: barras visíveis, mas pulando de lugar. A posição vinha do ECS, e o sprite da criatura é interpolado.
- 0.4: a barra fica presa ao objeto gráfico da criatura, como no Enemy Health Bars. Às vezes não aparecia: o mod copiava o material de um sprite qualquer do jogo, e quando pegava um material iluminado (`LitAmplify`) a barra não era desenhada.
- 0.4.1 (só diagnóstico): barras visíveis e seguindo a criatura, mas embaixo dela. Com a câmera a 45°, o deslocamento do original só aproxima a barra da câmera. A altura vinha do prefab dele.
- 0.5: sempre usa o material padrão do Unity (`Sprites-Default`) e sobe a barra 1,15 bloco na direção "para cima" da câmera.
- 0.6: configuração corrigida (um arquivo por opção; o `cfg-settings.json` era ignorado). Barra própria para os outros jogadores: maior, com moldura, verde, com faixa de brilho em cima e visível mesmo com vida cheia.
- 0.7: testado em co-op, funciona nos dois lados. Barra de jogador volta ao estilo mínimo dos inimigos (sem moldura, mesmo tamanho), escondida com vida cheia, e muda de cor: verde acima de 70%, amarela de 40% a 70%, vermelha abaixo de 40%.
- 0.8: barras em pedregulhos de minério (vida enquanto minera + faixa azul fina embaixo com o progresso até o próximo minério cair), como no Enemy Health Bars. Opções `oreBoulders`, `oreBoulderLootProgress`, `lootProgressColor`. Pedra do Azeos (`BirdBossStone`) também ganha barra.
- 0.9: faixa amarela da casca dos caramujos de cristal (`shields`), barra de mana sobre o seu personagem enquanto segura item que gasta mana (`ownMana`, ligada), barra de vida no seu personagem (`ownHealth`, desligada). Em PvP, jogadores de outro time não mostram barra. Protótipo de menu no jogo (`HealthKeeperMenu.cs`): cópias dos botões e sliders do próprio jogo no fim de Opções > Interface, sem Harmony.
- 0.10: o menu da 0.9 não entrou (o jogo não tem botão genérico; cada opção é uma classe). Agora copia "Mostrar números de dano" e troca o script por `HealthKeeperToggle`. Pedregulho de minério: a vida tem 12.960.480 pontos e nunca mexe, então a barra mostra só o progresso até o próximo minério (azul, fundo opaco). Barras vão para a camada de desenho mais alta, acima da poeira das brocas.
- 0.11: menu vira submenu "Barras de vida" / "Health bars" dentro de Opções > Interface (abre com `MenuManager.PushMenu(menu)`, sem Harmony). Ligado/desligado agora aparece certo (cada opção desenha o próprio texto "on"/"off"). Textos em pt-BR quando o jogo está em português, inglês nos outros idiomas. Pedregulho: vida (`oreBoulders`) e progresso (`oreBoulderLootProgress`) são independentes e aparecem juntos quando os dois estão ligados.
- 0.12: menu passa a usar o `shared/ModOptionsMenu.cs` (mesmo dos outros mods). Nova opção "Altura extra".

## Testar
1. `dotnet build tools/Check.csproj` (checa se compila contra as DLLs do jogo).
2. Copie `mod/` para `CoreKeeper_Data\StreamingAssets\Mods\HealthKeeper` e abra o jogo.
3. Bata em um inimigo: a barra deve ficar presa acima dele enquanto ele anda e sumir quando ele morrer.
4. No `Player.log` devem aparecer `[HealthKeeper] Loaded v1.0` e, com `debugLogging` ligado, as linhas `[HealthKeeper] status (...)` a cada 5 segundos.

## Configuração
Um arquivo por opção em `mods/HealthKeeper/`, na pasta de saves do Core Keeper: `cfg-<opção>.json`. Mude o `"value"`; os arquivos são relidos a cada 5 segundos.
Opções: `creatures`, `otherPlayers`, `showAtFullHealth`, `hideAfterSeconds`, `displayOverObjects`, `width`, `height`, `extraHeight`, `healthColor`, `damageColor`, `immuneColor`, `backgroundColor`, `playerShowAtFullHealth`, `playerColor`, `playerMidColor`, `playerLowColor`, `oreBoulders`, `oreBoulderLootProgress`, `lootProgressColor`, `shields`, `shieldColor`, `ownHealth`, `ownMana`, `manaColor`, `debugLogging`.

Um arquivo só (`cfg-settings.json`, com todos os campos dentro de `"value"`) não funciona: a API de config do jogo grava e lê o `"value"` com `JsonUtility`, que não serializa uma classe do mod nesse campo. O arquivo antigo pode ser apagado.

Barra dos outros jogadores: o mod é só cliente, então cada jogador que tem o mod vê a barra dos outros (o host vê a do parceiro e vice-versa); a própria barra nunca aparece. Para desligar, `otherPlayers` = `false`.

Publicação (Steam e mod.io): `publishing/GUIA-PUBLICACAO.md`.

## Créditos e licença de terceiros
Os deslocamentos da barra (`OffsetDisplayOver`/`OffsetDisplayBehind`), a tabela de ajustes por criatura e as regras de "escondido"/"imune" vêm do Enemy Health Bars de moorowl (https://github.com/moorowl/HealthBars), licença MIT. Ao publicar, incluir o aviso de copyright e a licença MIT dele junto com o mod e citar o crédito na descrição.

## Próximos passos
- Valor numérico opcional (`120 / 300`).
- Barra de escudo (`EnemyActAsDestructibleCD`) e de duração de minion, que o original tem.
