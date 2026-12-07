# Prompt da capa (Gemini)

## v3: gerar de novo, com referências (recomendado)

O Gemini recusou editar a imagem. Gere de novo anexando: a 1ª geração (só como referência de layout)
e 2 ou 3 prints do jogo com bichos de verdade e as barras do mod (caramujo de cristal, minério com
brocas).

```
Create a new wide 16:9 cover image for a video game mod. Do not edit the attached images: use them only as references.
- Attached cover: use it only as the layout reference (title on the left, two text lines under it, scene on the right).
- Attached game screenshots: use them as the visual reference for the art style, the creatures and the health bars.

Style: 2D pixel art matching the attached game screenshots, 3/4 top-down view. Same pixel density as the screenshots, chunky sprites with a dark 1-pixel outline, muted earthy colors, warm torch light and teal glows. Creatures look like they belong to that game: simple faces with small dot eyes, no big cartoon eyes, no cute chibi look.

Left third: the title "HEALTH KEEPER" in two lines ("HEALTH" above "KEEPER"), big chunky carved-stone pixel letters, teal-blue stone faces with a darker bronze-brown 3D edge, small patches of green moss hanging from the letters. Dark cave background with a soft vignette and a few floating teal spores. Under the title, two lines of bold pixel-font text: "HEALTH BARS FOR EVERY FOE" in light teal, and "TRACK ALLIES AND ORE" in warm gold.

Right two thirds: a dim cave room with sandy-brown ground, stone brick walls and two wall torches. In the center, a small adventurer with a mining helmet and a sword, with NO bar above him. A bit behind him, a second player (an ally) with a thin green health bar above the ally's head. The adventurer fights three creatures: a small glossy orange slime blob, a pale cream segmented cave larva, and a crystal snail like the one in the screenshot (spiky glowing blue crystal shell).

Bars, exactly like in the screenshots: thin, flat, minimalist horizontal bars floating just above each creature's head: dark background, red fill, and a short pale cream segment where the red ends (recent damage). Each creature's bar is partly empty, at a different amount. Under the crystal snail's red bar, a second thinner yellow bar.

Top right: a large rock ore boulder with glowing ore veins, surrounded by four small mechanical drills throwing dust. Above the boulder: ONE red health bar, almost full, with ONE thin blue progress bar directly under it, touching it. Nothing below the boulder: no line, no bar.

A few small hit sparks and floating damage numbers near the creatures. Crisp pixel art, clean readable composition, no logos, no watermark, no other text besides the title and the two lines.
```

## v2: editar a primeira geração (o Gemini recusou editar)

A 1ª geração acertou título, frases e layout, mas os bichos ficaram genéricos/fofos e o minério
ganhou uma linha azul a mais embaixo. Em vez de gerar do zero, peça a edição da própria imagem e
anexe junto, como referência visual, 2 ou 3 prints do jogo com bichos de verdade e as barras do mod
(ex.: o caramujo de cristal e o minério com as brocas).

```
Edit this image. Keep the left side exactly as it is (the "HEALTH KEEPER" title, the two text lines, the dark cave background) and keep the overall layout, lighting and camera angle of the right side.

Use the attached game screenshots as the visual reference for the creatures and the bars: redraw the creatures so they look like they belong to that game. Same pixel density as the screenshots, chunky sprites with a dark 1-pixel outline, muted earthy colors, simple faces with small dot eyes, no big cartoon eyes and no cute chibi look. Replace the purple slime with a small glossy orange slime blob, the orange larva with a pale cream segmented cave larva, and make the crystal snail match the one in the screenshot.

Bars: every bar is thin, flat and minimalist, exactly like in the screenshots, floating just above the head of its creature: dark background, red fill, a short pale cream segment where the red ends. Keep the thin yellow bar under the crystal snail's red bar.

Ore boulder: only ONE red health bar above it, almost full, with ONE thin blue progress bar directly under that red bar, touching it, both above the boulder. Remove the blue line below the boulder: nothing under the boulder.

Players: remove the green bar from the adventurer in the center. Add a second player (an ally) a bit behind him, with a thin green health bar above the ally's head.

No other changes, no new text, no logos, no watermark.
```

## v1: geração do zero (1ª tentativa)

Mesmo estilo da capa do Chest Keeper (`core-keeper-crafting-range/publishing/cover.jpg`): título de
pedra azul-esverdeada com musgo à esquerda, duas frases embaixo, cena em pixel art à direita.
Depois de gerar, salve o original como `publishing/cover-source.jpg`; a capa de envio precisa ser
1280×720 e abaixo de 1 MB (`publishing/cover.jpg`).

```
Wide 16:9 cover image for a video game mod, 2D pixel art in the style of a cozy top-down underground mining and exploration game, viewed from a 3/4 top-down angle.

Left third: the title "HEALTH KEEPER" in two lines ("HEALTH" above "KEEPER"), big chunky carved-stone pixel letters, teal-blue stone faces with a darker bronze-brown 3D edge, small patches of green moss and vines hanging from the letters. Dark cave background with a soft dark vignette and a few floating teal glowing spores. Under the title, two lines of bold pixel-font text: "HEALTH BARS FOR EVERY FOE" in light teal, and below it "TRACK ALLIES AND ORE" in warm gold.

Right two thirds: a dim cave arena with sandy-brown ground, stone walls and two wall torches casting warm orange light. In the center, a small adventurer with a mining helmet and a sword fights a group of cave creatures: a purple slime blob, a big orange cave larva, and a spiky crystal snail with a glowing blue shell. Above the head of every creature floats a small, thin, minimalist horizontal health bar: dark almost-black background, red fill, and a short pale cream segment at the end of the red showing recent damage. Each bar is partly empty, at a different amount. Under the crystal snail's red bar there is a second, thinner yellow bar for its shell.

Behind the adventurer, a second player (an ally) with a thin green health bar above their head.

In the background right, a large glowing ore boulder surrounded by small mechanical drills throwing dust, with a thin red health bar above it and a thin blue progress bar right under it.

Small bright hit sparks and a few floating damage numbers near the creatures. Rich warm and teal lighting, crisp pixel art, clean readable composition, no logos, no watermark, no extra text besides the title and the two lines.
```
