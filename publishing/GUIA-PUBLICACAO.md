# Publicando o Health Keeper

Até a 0.12 eram protótipos (nunca publicados). A 1.0 é a primeira versão pública.

## 0. Antes de publicar
1. `dotnet build tools/Check.csproj` (compila contra as DLLs do jogo e roda a checagem de segurança).
2. Copie `mod/` para `CoreKeeper_Data\StreamingAssets\Mods\HealthKeeper` e abra o jogo.
3. Teste e confira no `Player.log`: `[HealthKeeper] Loaded v1.0`.
4. Capa: `publishing/cover.jpg`, 1280×720, abaixo de 1 MB (pronta). O original do Gemini fica em `publishing/cover-source.jpg` (fora do Git: grande demais).

Antes de testar a versão da Steam, apague `StreamingAssets\Mods\HealthKeeper` para não rodar duas cópias.

## Arquivos
| Arquivo | Para quê |
|---|---|
| `mod/` | Conteúdo enviado |
| `dist/HealthKeeper-<versão>.zip` | Zip para o mod.io: `.\tools\build-modio-zip.ps1` |
| `publishing/cover.jpg` | Capa enviada |
| `publishing/upload-config.json` | Campos da Steam (descrição em inglês), lidos pelo PugModUploader |
| `publishing/description-pt-BR.txt` | Descrição em português, enviada como tradução da Steam |
| `publishing/PROMPT-CAPA.md` | Prompts do Gemini usados na capa |

## Steam Workshop
| Campo | Valor |
|---|---|
| Title | `Health Keeper - Health Bars` |
| Title pt-BR | `Health Keeper - Barras de vida` |
| Tags | `Script`, `Quality of Life`, `1.3.1` |
| Visibility | `Private` no primeiro envio; `Public` depois de testar a versão baixada |

1. Steam aberta e logada.
2. Na raiz do mod:
   ```powershell
   .\tools\upload-steam.ps1 -UploaderDir "C:\dev\core-keeper-mod\PugModUploader"
   ```
   Não redirecione a saída com `2>&1`: o PowerShell 5 trata a primeira linha do uploader no stderr como erro e para o script.
3. Aparece `SUCCESS_FILE_ID:<número>` e o número vai para `"FileId"` no `upload-config.json`.
   > Já enviado em 07/12/2026: item **3852548044** (Private), gravado no config. Página: https://steamcommunity.com/sharedfiles/filedetails/?id=3852548044
4. Abra a página do item, aceite o acordo do Workshop se pedir, inscreva-se e teste.
5. Funcionando: `"Visibility": "Public"` e envie de novo.

**Descrição em português (tradução da Steam):** os envios do uploader não mexem na tradução. Com a Steam aberta, na raiz `C:\dev\core-keeper-mod`:
```powershell
dotnet run --project tools/SteamWorkshopTranslate -- 3852548044 brazilian "Health Keeper - Barras de vida" core-keeper-health-bars/publishing/description-pt-BR.txt
```
Ao mudar a descrição em inglês, atualize também o `description-pt-BR.txt` e rode o comando de novo.

## mod.io
https://mod.io/g/corekeeper/m/add

| Campo | Valor |
|---|---|
| Mod name | `Health Keeper` |
| Summary | `Thin health bars over creatures, other players and ore boulders, with ore drop progress, crystal snail shells and your mana. Settings in Options > Interface. Script-only, client-side.` |
| Description | a mesma da Steam, trocando o BBCode por texto |
| Game Version | 1.3.1 |
| Type | Quality of Life |
| Access Type | Script |
| Arquivo | `dist/HealthKeeper-1.0.zip` |
| Changelog | seção da versão no `CHANGELOG.md` |

## A cada atualização do jogo
1. Teste o mod na versão nova.
2. Adicione a tag da versão em `Tags` e reenvie; no mod.io, marque a versão.
3. Mudou o código: aumente a versão no `ModManifest.json` e no `MOD_VERSION`, escreva o `CHANGELOG.md`, gere o zip e envie.
