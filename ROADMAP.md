# Cosecha · ideas y prioridades

Anotado el 10/12/26 a partir del pedido del usuario. El orden es una propuesta y queda abierto a que lo cambie.

## 1. Paisaje tranqui (en curso, aprobado)
Hecho el 10/12, en la escena y sin recompilar todavía: pasto, zona de juego más chica, colisiones, menos carga, follaje y sierras. Falta la música.

- Pasto de cerca: hoy las hojas se ven como púas oscuras; pasarlas a un degradé suave.
- Zona de juego más chica, con un borde natural (cerro, alambrado, monte).
- Árboles y rocas con colisión: no se atraviesan.
- Menos cargado: menos árboles, rocas y flores, agrupados en manchas con aire entre ellas. Un lindo paisaje, pero calmo.
- Follaje menos oliva y sierras con algo de variación de color (pendientes de la pasada anterior).
- Música temporal con licencia libre (CC0 o dominio público), en la línea de guitarra criolla o milonga. El usuario va a componer la definitiva.
  - 11/12 noche: hay **7 temas para elegir** en `Assets/Cosecha/Audio/Musica` (las licencias están en `LICENCIAS.md`). La 01 es una milonga propia sintetizada (`cosecha-assets/musica/milonga.py`, Mi menor, bajo 3+3+2 y 50 s en loop sin corte). Las otras 6 son loops de guitarra acústica CC0 de OpenGameArt; milonga CC0 no se encontró. `Musica.cs` entra de a poco, M la calla junto con los efectos y **N pasa al tema siguiente** (provisorio, con aviso). Tiene 8 tests en `MusicaTests` (la suite da 131/131) y el exe está en `Build/Musica`, con pinza y frambuesa incluidas. Falta que el usuario elija el tema; después se saca la N y se dejan solo los elegidos.

## 2. Sistema de diseño de la interfaz
Primera pasada hecha el 10/12 (ver `UI_DESIGN.md`): tokens, panel con X, teclas dibujadas, filas de compra con niveles y faltante, Esc con pila de paneles, borrar partida con doble clic. Probado en `Build/Prueba` con `-autoshot-ui`; falta la opinión del usuario.

- Tokens (color, tipografía, radios, espaciado) y componentes: panel, botón, tarjeta de compra, botón de cerrar, aviso y globo de diálogo.
- Botón de cerrar (X) más claro y grande, con buena zona de clic.
- Esc cierra cualquier panel. Si no hay ninguno abierto, abre la pausa.
- Referencias a estudiar: Slime Rancher 2 (paneles redondeados), A Short Hike (calidez y pocas palabras), Dave the Diver (menús de teléfono claros), Stardew Valley (tienda) y Balatro (el ritmo del azar, para la timba).
- Va antes que el loop nuevo porque ese loop suma muchos menús, y así se arman directamente con el sistema.

## 3. Loop incremental
Hecho el 10/12. Suite de 109 tests en verde y build en `Build/Fumar`, el más nuevo, que trae también los puntos 4 y 5:
- 6 razas, cada una con su corral que se abre comprándolo (`Economy`, `Corrales`), y venta por mayor en escalones.
- Vallas con onda, una por raza (`cosecha-assets/blender/vallas.py` → `Valla_<raza>.fbx`): rollizo y tablas, cubiertas con caño, empalizada tóxica, piquetes con frutilla, pilares de piedra con rejas doradas y bambú con soga. `SceneBuilder.BuildCorrales` las arma tramo a tramo siguiendo el terreno y las junta en una malla por material.
- Mostrador con pestañas (Herramientas, Razas, Venta) que se cambian con Tab; cada pestaña muestra cuántas compras alcanzan (`Runtime/Tienda.cs`, 12 tests). La venta por mayor se ve como escalera.
- Pantalla de raza nueva al abrir un corral: foto, «Raza nueva · N de 6», precio por cogollo, rebrote y plantas, con su arpegio (`Sfx.NuevaRaza`).
- Empleados y dron quedan afuera de la demo (aprobado).

## 4. Seis cogollos distintos y fumar
- Los 6 cogollos, cada uno con su forma y su color (hecho antes).
- Fumar, hecho el 10/12 (`Runtime/Fumar.cs`, `Runtime/Pegue.cs`, 10 tests). A los 3 minutos, cerca del mostrador, el Gordo te tira papel de armar. Con G te armás uno con el último cogollo que entró al tanque: el porro aparece entre los dedos, se prende con chispas, la mano lo sube a la boca y salen tres anillos de humo. La primera vez es pura tos.
- Fumada en la mano, rehecha el 11/12 a pedido («que la animación esté clean y los efectos también»):
  - Con G la mano baja y vuelve con el porro. Un encendedor rojo sube desde abajo hasta la punta, salta la llama con su luz, la brasa agarra con chispas y el encendedor se va.
  - El porro queda prendido en la mano, humeando un hilo azulado que se enrula. Cada G es una pitada: la mano lo lleva a la boca, la brasa y la banda de ceniza se avivan, el FOV se cierra un poco al inhalar y después se largan el humo y tres anillos.
  - Los anillos ahora son rondas de bocanadas que se abren y se frenan, en vez de un toro sólido.
  - Son tres pitadas y el porro se va achicando hacia el filtro. Con la última, o con un clic (o F/Q), se tira la colilla con un golpe de muñeca. La colilla vuela con física, humea mientras la brasa se apaga y desaparece a los 9 s.
  - El pegue arranca con la primera pitada y cada pitada lo renueva. Si cambia la raza, el efecto anterior se funde.
  - La primera de tu vida y todas las de Cof Cof hacen toser en vez de largar anillos.
  - La pose de la boca la calcula `Editor/PoseSolver.cs` (filtro abajo al medio, brasa a la vista, muñeca abajo a la derecha). El filtro viaja derecho a la boca mientras la mano gira por el camino corto.
  - 11/12: **agarre en pinza** (pedido del usuario: «que lo agarre con la punta de los dedos y no atraviese la mano»). Las yemas del pulgar y del índice quedan enfrentadas a 1 cm, y el porro sale de la pinza hacia afuera de la palma. `PoseSolver.Todo` resuelve tres cosas: la pinza (sin choque con ningún dedo), el giro de la mano en reposo para que la pinza se vea y la pitada (porro en diagonal, dedos abajo sin tapar). Los valores van a los defaults de `ViewModel`. Hay 5 tests en `PinzaTests.cs`, la suite da 123/123 y el exe está en `Build/Pinza`.
- 11/12: **paleta botella + frambuesa** elegida por el usuario: cuero `#2f6a4a` → `#143826`, acento `#c42e6a` (el token sigue llamándose `--tomato`), papel más rosado y costura rosa clara. Se recoloreó `Cuero.png`, que tiene el verde horneado (la versión anterior está en `cosecha-assets/backup/Cuero_tomate.png`). Están los tokens en `Hud.uss`, `Hud.Costura` y el artifact (v 1797015820-3150). El exe está en `Build/Frambuesa` y las capturas en `Capturas/frambuesa`.
  - La mano se dibuja con FOV 58 y el mundo con FOV 70, así que el humo, la llama y la colilla se corren con `ViewModel.AlMundo` para salir justo en la brasa.
  - Sonido nuevo: llevar la mano, encendedor, chisporroteo, inhalar, largar, anillo y tirar. Lógica en `Fumada` (estados y curvas, 19 tests, incluido uno que prohíbe saltos de un cuadro a otro).
  - Build en `Build/Fumar2`. Capturas cuadro a cuadro con `-autoshot-fumar` en `Capturas/fumar2/` (láminas `L_*.png`).
- El pegue dura 30 s, es solo visual y cómico, y G lo corta:
  - Zorrino Default, «El de siempre»: colores un cambio arriba y el FOV respira.
  - Dame Más Gasolina, «Todo va a mil»: aberración, lente ojo de pez, FOV que late, y el Gordo habla finito.
  - Mandarina Tóxica, «Mundo cítrico»: el mundo cambia de tono.
  - Cof Cof Frutilla, «Cof cof»: viñeta rosada y toses que vuelven solas.
  - Abuelo Sigma, «Película vieja»: sepia con grano, y el Gordo se ve cabezón.
  - Volver al Mono, «Bailan las plantas»: las plantas bailan y la cámara se ladea.
- La primera vez que probás cada raza sale su nota de cata. El HUD muestra el pegue con su tiempo, el Gordo lo comenta y la pausa suma la tecla G.
- Modelo: `cosecha-assets/blender/porro.py` → `Porro.fbx`. Capturas: `-autoshot-fumar` → `Capturas/fumar/`.

## 5. Timba con d20
Hecha el 10/12 (`Runtime/Timba.cs`, 8 tests). Es una cuarta pestaña del mostrador, «Timba», que aparece cuando ya ganaste $300 en la chacra.
- Apostás $10, $50, $250 o la mitad de lo que tenés contra un d20 dibujado. El dado gira rápido y frena cara por cara, al ritmo de Balatro.
- Pagos: con 1 es pifia, de 2 a 12 perdés, con 13 empatás, de 14 a 18 cobrás ×2, con 19 ×3 y con 20 ×5. La casa devuelve el 95 % en promedio, así que es un gasto con suspenso y no una forma de hacer plata.
- El Gordo comenta cada tirada, y debajo se lleva la cuenta de tiradas y del neto. Lo ganado en la timba no suma a la plata ganada en la chacra.
- Capturas: `-autoshot-ui` → `ui_4f` a `ui_4i`, en `Capturas/timba/`.

## 6. Empleado parodia de Stephen Curry
El usuario dijo «vemos después». Sin tocar.

## 7. Capítulo 2: indoor en una cueva
Propuesta escrita el 10/12 en `CAPITULO2.md`, solo con mecánicas y ambiente: luz en vez de sol, humedad y moho, el ascensor como tolva, encargos del NPC y la cama de la casa. Al final del archivo están las decisiones que le tocan al usuario. La historia la escribe él.

## Pendientes del 10/12 (pedido del usuario)
- ~~El cartel del corral tiene que quedar paralelo a la valla~~: hecho el 10/12. Mira al camino, y la E elige el cartel que mirás, porque los de cada par quedan enfrentados (`Corrales.CartelFrente` / `CartelMirado`, 63 tests). El exe está en `Build/Corrales`.
- Colores y diseño: antes de rehacerlos, buscar referencias de los juegos más jugados (qué hacen y cómo). Recién después rehacer el sistema de diseño.
- Reusar el cuero del artifact de D&D (y probar otros colores o usos) en el sistema de diseño nuevo.
- 10/12 (noche): hechas en el artifact del sistema de diseño la sección «Referencias» (Grow a Garden, Schedule I, Stardew, Slime Rancher 2, Animal Crossing, Balatro, Minecraft) y la tarjeta «Cuero» (grupo Exploraciones) con cuatro opciones: marco marrón, tapa suela, tira bordó y tabaco de noche. Falta que el usuario elija; recién después se tocan tokens y Hud.uss.
- 10/12 (21 h): el usuario eligió el **marco de cuero marrón** (el de D&D). Ya está en el artifact: tokens `cuero`, `cuero-oscuro`, `cuero-borde`, `cuero-labio`, `costura`, `cuero-texto`, `cuero-texto-2`, `cuero-hondo`, `marco` 14 px, `r-hoja` 18 px, `labio-panel` 4 px; el panel es marco de cuero + hoja de papel (`.panel-sheet`), con el título sobre el cuero. Falta llevarlo a `Hud.uss`/`Hud.cs` (grano y costura en textura 9-slice) y recompilar.
- 10/12 (22 h): el usuario cambió de idea: **prefiere la tapa de cuero suela**. Ya está en el artifact (versión 1796938432-b97c): mismos nombres de token con valores de suela (`cuero` #b9733a a `cuero-oscuro` #7a4119, `cuero-texto` #fff6e2, `cuero-hondo` #00000047), `marco` 16 px, sin `r-hoja`. El panel entero es cuero; filas, opciones, estadísticas y `.tarjeta` son tarjetas `paper` con labio de 2 px; las bloqueadas y la bandeja de pestañas son huecos `cuero-hondo`; la pestaña elegida es papel; el pie lleva costura arriba. Ojo: `cuero-texto` da 3,5:1 arriba del panel, así que ahí solo texto grande (19 px en 800). Falta pasarlo a `Hud.uss`/`Hud.cs` (cuero en textura 9-slice) y recompilar.
- 10/12 (23 h): **cuero verde botella** (pedido del usuario: «¿el cuero se podría hacer verde?») y las recomendaciones de `referencias.md` aplicadas, en el artifact (versión 1796940206-72dc) **y en el juego** (`Build/Prueba/Cosecha.exe`, capturas en `Capturas/ui_verde/`):
  - Paneles: `Cuero.png` (degradé + grano, sin compresión) estirado en `.panel`; costura punteada dibujada por `Hud.Stitch` y `Hud.Seam`; filas = tarjetas de papel; bloqueadas = huecos `cuero-hondo`. Texto crema sobre el verde da 5,9:1.
  - Contorno oscuro (`contorno-escena`, `-unity-text-outline`) en plata, tanque y plata que flota.
  - Tanque por raza: un tramo por tanda en su color (`Game.Tank`), borde `warn` y «Lleno».
  - Plata con jugo: rueda hacia el valor real, late 240 ms en gold al cobrar; la que flota crece pasando $100 y lleva «×1,5» en `mult`.
  - El Gordo en el mostrador: retrato (`UI/Gordo.png`, recorte de `Capturas/gordo_cerca.png`) + frase según el estado (`Hud.GordoDice`), etiqueta torcida también en el globo.
  - Anillos de rebrote sobre las plantas que vuelven a crecer (`Hud.RingsTick`): segundos hasta 6 m, solo anillo hasta 14 m, se apartan de la mira y no se pisan.
  - `Game.Buy` devuelve bool. Falta: la opinión del usuario y pasar el build a `Build/Windows`.
- 10/12 (cierre de la noche): lógica del HUD sacada a `Runtime/HudLogic.cs` (pura: `Tramos`, `GordoFrase`, `RingAlpha`, `RingSegundos`, `RingTapado`) con 17 tests en `Tests/EditMode/HudLogicTests.cs`; suite 80/80. La captura `ui_8_cobro` ahora mira a la tolva y se ve el «+$144 ×1,5» (`Capturas/ui_hud/`). `Build/Prueba` recompilado; las capturas salen iguales a las de `ui_verde`.
