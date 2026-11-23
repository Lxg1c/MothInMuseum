# Вертикальный срез «Моль в музее»

## Игровой кадр

[Кадр перед переключением лампы 2](gdd-images/moth-museum-slice.png) снят из браузерного прототипа на маршруте A из [GDD](game-design.md). На шаге `100` погасили 1 и включили 2. Сняли кадр после шага `151`, перед гашением 2 на шаге `152`. В этот момент моль ещё летит вверх. Виден остаток таймера `3,2 с`, янтарный луч прожектора, стрелки ветра влево и открытое окно справа.

Передача игроку должна читаться в таком порядке. Контур 2 показывает текущую цель, луч подсказывает, что прожектор может подхватить моль, а полосы воздуха показывают, где проходит опасный нижний путь. Окно остаётся видимым по холодному свету и форме створки.

## Визуальный контракт

- Рисованный зал естественно-научного музея с фактурой гуаши. Камера смотрит сбоку, весь зал помещается в `16:9`.
- Тёмная стена `#19223A`, дерево и бронза светильников, кремовая моль `#FFF0CD`, янтарный активный свет `#FFCA82` и холодный воздух `#A9D4ED`. Окно выделено лунным светом внутри проёма.
- Архитектура и экспонаты остаются в тени. Моль, номера и края зон читаются поверх рисунка. В исходных изображениях выключатели, стрелки, таймер и яркий луч отсутствуют. Их состояние строится из `NightHall.json` и текущих данных симуляции.

## Подготовка ресурсов

Фон, окно, якорь моли и лист пропсов сгенерированы встроенным ImageGen по [референсу из GDD](gdd-images/moth-museum-target.png). Для полировки тем же инструментом сформирован один лист с четырьмя позами моли. При подготовке кадры разделены на квадранты, удалены отдельные артефакты альфа-канала, выровнены корпус и масштаб всех поз. В игру кадры входят из общей текстуры.

| Файл в `Assets/_Project/Gameplay/Resources/Slice/` | Экспорт | Назначение |
|---|---|---|
| `MuseumBackdrop.jpg` | 1600 × 900 | Стена, пол и витрины. |
| `OpenWindow.png` | 169 × 300 RGBA | Окно с раскрытой створкой. Точка игровой анимации проходит через видимый проём. |
| `Moth.png` | 208 × 162 RGBA | Якорь персонажа для генерации следующих кадров. |
| `MothAnimation.png` | 448 × 384 RGBA | Четыре кадра 224 × 192. Точка корпуса `x = 156, y = 105` от левого верхнего угла каждого кадра. |
| `OrdinaryLamp.png` | 193 × 230 RGBA | Подвесная лампа 1. |
| `TimedLamp.png` | 130 × 230 RGBA | Верхний фонарь 2. |
| `Spotlight.png` | 206 × 230 RGBA | Прожектор. Левая линза совмещена с вершиной луча. |
| `Fan.png` | 195 × 230 RGBA | Исходный вентилятор для генерации решётки. |
| `FanGuard.png` | 208 × 248 RGBA | Неподвижный корпус и решётка с прозрачными ячейками. Лопасти вращаются под решёткой вокруг точки `x = 60, y = 95`. |

Импорт использует билинейную фильтрацию, сохранение размеров и выключенные mipmaps. Схема нарезки и частота сохранены в [метаданных кадров](gdd-images/moth-animation.json). При вылете используется тот же цикл крыльев. Уменьшение масштаба начинается после входа корпуса в проём.

При зависании моль использует отдельный цикл из тех же кадров и смещение по вертикали до `2,6 ед.` в отрисовке. Янтарное свечение прожектора постепенно рассеивается вдоль луча и к его краям. Ветер обозначают стрелки, слабые голубые струи и три тканевые ленты, привязанные к решётке вентилятора. Направления движения, размеры и координаты игровых зон берутся из `NightHall.json`.

## Предпросмотр в Unity

Открой сцену `Assets/Scenes/NightHall.unity` в проекте `MothInMuseum`. Пункт **Window → Моль в музее → Предпросмотр зала** показывает исходный кадр из того же представления и конфига в отдельной вкладке редактора. В **Play → Game** доступны движение, лампы, ветер и вылет.

## Проверка

- Chrome загрузил все семь изображений. Маршруты A–E дают ожидаемые исходы. Проверены подсказки при передаче света и при выходе за луч, таймер, пролёт через центр окна и повтор.
- В Chrome сопоставлены кадры вращения вентилятора, движения лент и ветра. Проверены взмахи и покачивание при зависании, рассеивание и плавность переключения света. Скрытая область запускает вылет, моль исчезает внутри проёма перед экраном победы.
- C# проекта компилируется со ссылками на используемую версию Unity. Все 31 проверка модели прошла вне редактора.
- В открытом редакторе Unity подтверждены запуск `NightHall` в Play Mode и показ зала в отдельном предпросмотре.
- Для приёмки вертикального среза остаются полный прогон в Play Mode, звук переключения и ветра, WebGL-сборка, проверки двух разрешений и замеры по [M2.3](production-plan.md#майлстоун-2-vertical-slice).

## Запросы генерации

Входное изображение во всех четырёх запросах использовано как референс стиля. Фон сформирован непрозрачным. Окно, моль и лист пропсов запрошены с прозрачным фоном.

### Фон

```text
Use case: stylized-concept. Generate a single wide 16:9 production-ready background plate for the 2D game Moth in the Museum. Image 1 is only a style and material reference. Quiet nineteenth-century natural history museum at night. Front-on side-view flat game backdrop, no isometric perspective. Keep the frame filled to its edges. Deep desaturated ink-blue plaster wall (#19223a), dark oak beams and baseboards, bronze details low saturation, blue-gray floorboards across bottom 15 percent. Put two low museum display vitrines with shell, fern and fossil silhouettes low in the left quarter and very low in the right corner, entirely below the gameplay region, and two small faded botanical frames only against the far left. Matte near-empty wall with extremely low-contrast wall panel texture from 24% to 100% across the image and from 9% to 77% down, to leave a clear route for moving elements. At far right keep a plain unbroken wall where a separate window layer will be mounted. Keep all trim quiet and dark. Painterly 2D illustration with gouache grain, deep midnight-blue shadows, intricate selective details, mysterious and inviting, matching the reference. The game overlays its own moving amber and blue lighting. Do not include lamps or chains, moths, fan, window or doors, visible beams of light, fog, particles, arrows, lettering, numbers, logos, borders or UI. Output opaque full-bleed background only.
```

### Окно

```text
Use case: stylized-concept. Generate one isolated arched open window as a game prop on a genuine transparent background. Image 1 is the reference for style and especially the right-hand night window. Front-on side-view museum wall mounting with a narrow arched dark navy wooden frame, one slender glazed casement swung to the right, old latch, open central aperture, discreet cobalt night sky over steep roofs and tiny warm lit windows as seen THROUGH the opening, a small muted moon high within the arch. Tall portrait-shaped overall silhouette about 0.72 as wide as tall; keep entire frame and sill visible, tight clear margins, no cast shadow outside shape. Painterly 2D gouache texture, cool midnight blues and thin moonlit rim. Readable at about 90 x 135 pixels in gameplay. Only a single isolated asset; outside the frame including the sides and below the sill is transparent, no wall, no props, no text, no glow or streaks outside the asset.
```

### Моль

```text
Use case: stylized-concept. Generate a single isolated 2D game sprite of the small cream-colored moth from the provided style and species reference, Image 1. Right-facing side profile, both feathery antennae, plump ivory woolly torso, two pale oat wings angled up and back to the left with two boldly simplified tan bands, one clear charcoal eye. This is a single flight pose, clean recognizably moth silhouette that stays legible at 48 pixels, no extended fine details except short antennae, compact proportions, bright creamy values to read against a dark museum. Match the soft hand-painted gouache style of the reference with restrained texture. Center the full creature in a landscape footprint with clear margins on all sides. Neutral soft lighting. Genuine transparent background and only the moth; no trail, glow, shadow, text, floor, furniture, lamp, extra creature or extra views.
```

### Лист пропсов

```text
Use case: stylized-concept. Asset: one 2 by 2 sprite sheet of distinct antique brass interactive props for a hand-painted 2D night museum game. Image 1 is the specific art direction and design reference. Four isolated props, each ENTIRELY inside its own quadrant, centered in its quadrant with transparent gutters+clear margins, exactly one per quadrant; all face front-on side-view. Top left: wide dark brass pendant lamp with simple short antique hanging chain above, unlit. Top right: compact spherical fluted honey-colored glass lantern surrounded by an antique brass cage and cap, unlit, a very short chain above. Bottom left: late-Victorian horizontal brass optical spotlight on yoke and short base, in profile pointing LEFT, show a small round glass lens at its far left, body extends right, unlit. Bottom right: antique brass electric pedestal fan with visible oval wire grille, three bronze blades, side motor housing pointing RIGHT and pedestal/base below, fan blows LEFT. Rich muted bronze, dark brown, muted copper, soft painted material textures, selectively sharp silhouette with low-intensity warm rim lights. Match the reference artwork's gouache treatment exactly. No bright emitted light or halos, no wall, no backdrop, no floor plane, no overlap or lines across quadrants, no shadows outside the shapes, no text, numbers, frame or legend. True transparent outside the props. Fit each sprite within its quadrant; use empty transparent margin of at least 12% of cell on every side.
```

### Спрайт-лист моли

Референс для этого запроса — `Moth.png`.

```text
Generate ONE production sprite sheet, 2×2 grid of four side-profile poses of the SAME exact transparent cream museum moth. Image 1 is the character anchor, preserve its cream fluffy body, charcoal eye, plume antennae, taupe wing bands and hand-painted gouache texture. All four face RIGHT. Each pose sits inside one equal-size quadrant with large transparent gutters on all four sides. No grid marks, labels or titles. No background, alpha truly transparent. Use the same size and position for head profile, eye and wing roots within every equal-size quadrant. Mouth/head occupies the right third of the moth; the wings extend to the LEFT behind it. Keep the entire character inside its cell including antennae; blank clear margins at least 9% within each cell. Only move the wings, do not redraw head size, angle, palette or abdomen. TOP LEFT: high upstroke, lifted ivory wings, tent peaked WELL ABOVE the moth's head and angled up at ~55 degrees. TOP RIGHT: middle stroke, wings sweep behind almost HORIZONTALLY to the left. BOTTOM LEFT: lowest downstroke, the tips angle down at ~50 degrees and sit WELL BELOW its belly, feet invisible. BOTTOM RIGHT: resting/idle, both wings completely FOLDED in a narrow closed tent hugging the abdomen, compact silhouette. Emphasize the four different wing angles and the single anchored body. No floor, no text, no cast shadow, no particle and no halos. Real transparency for export, a single clean atlas.
```

### Решётка вентилятора

Исходное изображение для правки — `Fan.png`.

```text
Edit this exact transparent bronze desk fan sprite for a 2D game. Change only the rotor: remove the four large opaque brass fan blades between the spokes. Keep the brass motor housing, pedestal, foot, oval guard outer rings and wire lattice, and the small circular central brass hub EXACTLY as in the source. The rotor space between the wire spokes and around the central hub must be genuine transparent alpha so animated blades can be composited BEHIND the front guard. Restore any missing thin radial wires beneath old blades in matching wire color. Whole fan remains same side-facing orientation and scale, no extra ring or blade at all. Preserve the reference painterly gouache and wear. Transparent background everywhere outside the fan and inside the cage gaps. Nothing else added; no glow or text.
```

