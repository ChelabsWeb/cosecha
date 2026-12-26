# Cosecha · sistema de diseño de la interfaz

Leer antes de tocar `Assets/Cosecha/UI/Hud.uss` o de armar un menú nuevo. Los tokens viven en `:root` del USS; los componentes, en `Hud.cs` (helpers `Panel`, `CloseButton`, `Key`, `Control`, `Btn`).

## Referencias (qué se toma de cada una)
- **Slime Rancher 2**: paneles de papel con contorno de madera (3 px) y un labio más grueso abajo (7 px). Dan volumen de juguete sin sombras.
- **Dave the Diver**: la X redonda y oscura que sobresale de la esquina del panel, grande (52 px de zona de clic) y siempre en el mismo lugar.
- **Stardew Valley**: filas de tienda con el precio a la derecha; si no alcanza, la fila dice cuánto falta.
- **A Short Hike**: pocas palabras. Las teclas se dibujan como teclas en lugar de explicarlas con frases.

## Tokens
| Grupo | Token | Uso |
|---|---|---|
| Papel | `--paper`, `--paper-2`, `--paper-3` | fondo del panel · filas y cajas internas · deshabilitado y scroll |
| Tinta | `--ink`, `--ink-2`, `--ink-3` | texto principal · secundario · etiquetas de sección y pistas |
| Madera | `--wood`, `--wood-dark` | contorno de paneles y teclas · X |
| Escena | `--cream`, `--chip`, `--scrim` | texto sobre el juego · avisos y pistas · fondo detrás de la pausa |
| Acento | `--tomato` (+ `-hi`, `-lip`): frambuesa `#c42e6a`, el complemento del verde (el token conserva el nombre viejo) | la acción principal: una por panel |
| Estado | `--leaf`, `--leaf-soft`, `--warn`, `--short`, `--gold` | títulos y completo · bolso · lleno · «te faltan» · plata flotante |
| Forma | `--r-sm` 8, `--r-md` 14, `--r-lg` 24 | teclas · filas y botones · paneles |

Tipografía: Baloo 2 (800 para títulos, nombres y botones; 600 para texto corrido). Escala: 16 · 17 · 19 · 21 · 26 · 34 · 60 px (referencia 1920×1080, la UI escala con la pantalla).

## Componentes
- **Paleta** (11/12/26): verde botella `#2f6a4a` → `#143826` + frambuesa `#c42e6a`. `Cuero.png` lleva el verde horneado: si cambia el cuero, recolorear el PNG (la versión anterior está en `cosecha-assets/backup/Cuero_tomate.png`).
- **Panel** (`.panel`): tapa de cuero verde cosida (`Cuero.png` + costura de `Hud.Stitch`), título `cuero-texto`, filas como tarjetas de papel, pie con costura arriba (`Hud.Seam`). Con `onClose` lleva la X. La fuente de verdad visual es el artifact «Cosecha · sistema de diseño».
- **X** (`.close`): redonda, madera, cruz crema dibujada; al pasar el mouse se pone frambuesa y crece un 6 %.
- **Tecla** (`.key`): papel con contorno y labio, texto corto (`E`, `Esc`, `Clic der.`).
- **Indicación** (`.prompt-chip`): tecla + verbo, abajo al centro. No aparece con un panel abierto.
- **Botón**: `.btn` (frambuesa, labio abajo), `.btn--small` (precios), `.btn--ghost` (secundario).
- **Fila de compra** (`.item`): nombre + niveles en puntos, efecto, precio. Estados: `is-short` (dice cuánto falta), `is-locked` (contorno, sin botón, dice qué hace falta), `is-max` (verde, «Completo»).
- **Pestañas** (`.tabs`, `.tab`): Herramientas, Razas, Venta. La elegida es papel y el resto son huecos; cada una lleva cuántas compras alcanzan (`tab-count`, la actual no). Tab y Shift+Tab las recorren (`Tienda.Siguiente`).
- **Foto de raza** (`RazaPic`): recorte redondo `Raza_<raza>.png` con aro en el color de cuerpo de la raza; apagada si el corral está cerrado.
- **Ficha de raza** (`.item--raza`): foto + nombre + estado (abierta, a la venta, bloqueada).
- **Escalera** (`.ladder`): los escalones de venta por mayor como puntos unidos por una línea (hecho, actual, siguiente, bloqueado); las líneas van detrás de los puntos.
- **Raza nueva** (`.nueva`): pantalla sobre `scrim--fuerte` con la foto de 220 px, «Raza nueva · N de 6», nombre en `titulo-grande`, tres datos y «Seguir» (Enter, E o Esc también siguen).
- **Primeros pasos** (`.tuto`, `HudTutorial.cs`): tarjeta de papel en la columna izquierda, debajo de la cuota. Etiqueta de chocolate con «Paso 2 de 6», título, tecla dibujada con una línea de ayuda, «Te faltan» en `--falta` y, al pie, la T de saltear. Late al pasar de paso.
- **Pegue** (`.pegue`): píldora arriba a la izquierda, debajo del tanque. Con el porro en la mano muestra la foto de la raza, el nombre y las pitadas que quedan, más «G pitar» y «Clic tirar». Después muestra el nombre del pegue con los segundos que quedan y «G cortar». Aparece y se va fundida.

## Reglas
- **Esc cierra el panel de arriba; si no hay ninguno, abre la pausa** (`UiStack`). Todo menú nuevo se suma a `UiPanel` y entra solo en la regla.
- Todo panel que se cierra tiene X **y** Esc; el pie lo recuerda con las teclas.
- Los paneles abren y cierran al instante: se abren con teclado y se usan cien veces.
- Una sola acción frambuesa por panel. Lo destructivo va en fantasma y pide un segundo clic («Empezar de cero»).
- Sentence case, sin mayúsculas con tracking. Nada de emoji.
- Verificar con `Cosecha.exe -autoshot-ui <carpeta>` (no toca la partida guardada).

## Pasada de HUD (25/12/26, línea hud): lo que vale hoy
Lo de arriba cuenta el sistema de cuero; desde el 12/12 la interfaz es la crema (DynaPuff, Baloo 2, celeste y chocolate sobre papel) y esta pasada la ordenó. Plan completo: `HUD_PASADA.md` de la línea hud.

**Letra.** Seis tamaños y ninguno más: 20 · 22 · 26 · 30 · 38 · 52 px sobre el lienzo de 1920 × 1080. El piso es 20 px (14,2 px reales a 1366 × 768). `HudUssTests` lee `Hud.uss` y falla si aparece otro tamaño. Papel sobre `--celeste` solo desde 26 px; lo chico va sobre `--celeste-osc`.

**Tokens de estado** (en `:root` de `Hud.uss`): `--aviso-fondo` y `--warn` (naranja: por vencer, casi lleno, casi moho), `--urgente-fondo` y `--falta` (rojo: vencido, lleno, moho), `--gana-fondo`, `--suerte-fondo`, `--pistacho`, `--canto-apagado`, `--celeste-medio`, `--celeste-hondo`, `--choco-hi`. Los colores de estado salen siempre de estos tokens.

**Tres recetas.**
- **Ficha** (`.pz-ficha`, 44 px): algo pendiente en un renglón. Título, dato, barra opcional y monto. Estados `es-lista` (celeste), `es-aviso` (naranja) y `es-urgente` (rojo).
- **Carga** (`.pz-carga`, 46 px): lo que llevás encima, tanque o canasta con la misma forma. Nombre, riel con un tramo por raza, número y tope. Estados `es-casi` (desde 85 %) y `es-lleno`. Con «formas además de colores», el riel crece y cada tramo ancho lleva la sigla de su raza (`HudLogic.Sigla`).
- **Marca** (`.pz-marca`): un cartel con punta sobre algo del mundo («Grupo 2 · casi moho»). Las que caen en el mismo lugar se apilan (`HudLogic.Desencimar`).

**La columna de la izquierda** (`HudPendientes.cs`), de arriba hacia abajo: la plata con los estados al lado (pegue y power ups), la carga, y hasta tres pendientes ordenados por apuro (`Pendientes.cs`: cuota, encargo, pedido, moho). Nunca pasa de cinco piezas. La humedad aparece solo si un grupo está en problemas. La cuadrilla va plegada arriba a la derecha (caras, total por segundo, Tab). La esquina de abajo a la izquierda está reservada para el «Ahora» y Pistaccio.

**Cifras y teclas.** En el HUD la plata se abrevia desde el millón redondeando para abajo (`Cifras.Hud`: «$5,97 M»); en el mostrador y en la venta va entera. Todas las teclas que se escriben en pantalla salen de `Teclas.cs`, incluida la lista de Opciones.

**Opciones** (`HudOpciones.cs`, valores en `Opciones.cs`, cuentas en `Ajustes.cs`): cinco pestañas con el componente del mostrador (Juego, Sonido, Pantalla, Controles, Accesibilidad). Tres piezas de fila: interruptor (`Hud.Opcion`), opciones que se excluyen (`.seg`) y deslizador (`.desliz`: riel fino, perilla de papel, sin anillo de foco ni fondo al pasar el mouse). El tamaño de la interfaz (100, 115, 130 %) achica el lienzo; con menos de 900 px de alto arranca en 115 %.

**Verificar.** `Cosecha.exe -autoshot-hud <carpeta>` a 1920 × 1080 y a 1366 × 768 recorre todas las pantallas en sus estados (vacío, lleno, bloqueado, sin plata), las pestañas de Opciones y la interfaz en sus tres tamaños. El admin (F1 → Interfaz) fuerza plata en millones, tanque al 85 y al 100 %, y todo lo pendiente a la vez.
