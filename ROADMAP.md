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
  - Mono con Navaja, «Bailan las plantas»: las plantas bailan y la cámara se ladea.
- La primera vez que probás cada raza sale su nota de cata. El HUD muestra el pegue con su tiempo, el Gordo lo comenta y la pausa suma la tecla G.
- Modelo: `cosecha-assets/blender/porro.py` → `Porro.fbx`. Capturas: `-autoshot-fumar` → `Capturas/fumar/`.

## 5. Timba con d20
Hecha el 10/12 (`Runtime/Timba.cs`, 8 tests). Es una cuarta pestaña del mostrador, «Timba», que aparece cuando ya ganaste $300 en la chacra.
- Apostás $10, $50, $250 o la mitad de lo que tenés contra un d20 dibujado. El dado gira rápido y frena cara por cara, al ritmo de Balatro.
- Pagos: con 1 es pifia, de 2 a 12 perdés, con 13 empatás, de 14 a 18 cobrás ×2, con 19 ×3 y con 20 ×5. La casa devuelve el 95 % en promedio, así que es un gasto con suspenso y no una forma de hacer plata.
- El Gordo comenta cada tirada, y debajo se lleva la cuenta de tiradas y del neto. Lo ganado en la timba no suma a la plata ganada en la chacra.
- Capturas: `-autoshot-ui` → `ui_4f` a `ui_4i`, en `Capturas/timba/`.

## 5b. Opciones: apagar fumar y la timba
Hecho el 11/12 (`Runtime/Opciones.cs`, 8 tests en `OpcionesTests.cs`; suite 139/139). En la pausa, debajo de los controles, hay una tarjeta «Opciones» con dos interruptores:
- **Fumar**: apagado, la G no hace nada, el Gordo no te da papel y la G desaparece de la lista de controles. Si lo apagás con el porro en la mano o con el pegue encima, se corta en el acto.
- **Timba**: apagada, la pestaña no aparece y Tab la saltea. Si estaba abierta, el mostrador vuelve a Herramientas.
- Se guardan en `cosecha-opciones.json`, aparte de la partida: «Empezar de cero» no las borra. Las capturas automáticas arrancan con todo prendido.
- Capturas: `-autoshot-ui` → `ui_4j_timba_apagada` y `ui_4k_pausa_opciones_apagadas`, en `Capturas/opciones/`. Exe en `Build/Opciones`.

## Versión web (WebGL)
11/12: para que se pueda jugar desde Mac o cualquier compu sin instalar nada. `BuildTool.Web` (menú Cosecha → Compilar para la web) compila a `Build/Web` con la plantilla `Assets/WebGLTemplates/Cosecha` (pantalla de carga con la estética del juego, pantalla completa, aviso en celulares). Gzip con descompresión en el loader: anda en cualquier hosting estático. En el navegador, Esc suelta el mouse sin llegar al juego, así que perder el mouse jugando abre la pausa (`Game.lockVisto`, solo en WebGL).

11/12 (noche): el build web salió (55 MB, carga en ~3 s en local, 60 FPS en Chromium). Usa la calidad Mobile (escala 0,8). El aviso de URP «Edge Adaptive Spatial Upsampling… PostProcessing render passes will not execute» solo apaga el reescalado FSR: el resto del posproceso se ve igual que en Windows. Trampa: sin `autoSyncPersistentDataPath: true` en `createUnityInstance` la partida queda en memoria y se pierde al cerrar la pestaña (las opciones entraban de casualidad); ya está en la plantilla. Se prueba con `Build/Web` servido por `python -m http.server`.

## 6. Empleados y el Chef Curri
11/12, a pedido del usuario. Los modelos salen de `cosecha-assets/blender/peones.py` (`Peon.fbx` y `Curri.fbx`): piezas rígidas con pivote, como el Gordo, y animación procedural en `Runtime/Cuadrilla.cs`.
- **Peones.** Hay uno por nivel de Empleados: Rubén, Chiquito, Washington, El Pocho, Nacho y Tito. Cada uno tiene boina, sombrero de paja o gorra, bigote o no, y su propia camisa, pantalón y gorro, teñidos con `MaterialPropertyBlock`. Van a la planta madura que más paga por metro, sin amontonarse, y saltan las vallas de un brinco. Cosechan 3 plantas, las llevan en el canasto a la tolva y cobran sin corte justo.
- **Chef Curri** (la 30, vincha y muñequeras; pide 2 empleados). Cosecha al doble y no camina hasta la tolva: tira cada planta en arco desde donde esté. Grita «¡De tres!» o «¡Desde la mitad de la cancha!» según la distancia. Antes de que la pelota entre ya se dio vuelta y festeja con los brazos en V. Erra el 8 % («Ladrillo»), y lo errado queda en el piso para aspirarlo.
- Lógica pura en `Runtime/Peones.cs`, con 15 tests en `PeonesTests.cs` y 2 en `TiendaTests.cs`; la suite da 174/174.
- Sonidos nuevos en `Sfx`: swish, red y ladrillo. El Gordo tiene frases para cada contratación y para Curri.
- El exe está en `Build/Peones` y las capturas en `Capturas/peones` (`-autoshot-peones`).
- El «noche, noche» de verdad, con codos, se hizo el 24/12: ver §8.27. Falta que el usuario opine.

## 6b. Salto, guante visible y Tostadero (11/12)
- **Zapatillas con resorte** ($450): con Espacio frente a una valla de corral la saltás en arco y caés con envión ×1,5 que se apaga en 1,4 s (`Salto.cs`, 9 tests).
- **Guante visible**: malla inflada desde la piel de `ArmR` (`Guante.cs`, 5 tests): dedos y palma verde pistacho, dorso de tela y puño frambuesa.
- **Tostadero** (5 niveles, $500 ×3,2): +10 % al precio de todas las razas por nivel. La segunda zona pasó a $750.000.
- Concepto de marca **Pistaccio** en `PISTACCIO.md` y en la tarjeta «Marca» del artifact. Falta que el usuario elija la fuente y confirme los nombres de las razas antes de aplicarlo.

## 6c. Menú de crema y hallazgos (11/12 noche, decidido por el usuario)
- **Menú:** la dirección A (banda de crema que chorrea, `previews/ui/ui_chorreado.png`) «quedó muy bien»; la dirección B (crema untada como fondo del panel, `ui_mancha.png`) le gusta como dirección. Se usan las dos: A como borde de arriba y B como fondo de los paneles grandes del centro. B rehecha el 11/12 (19:50): verde pistacho `#9cc65e`, labio redondeado y centro liso (`crema.py -- rapido mancha`; la v1 quedó en `crema_v1.py`). Maqueta de la pantalla de inicio en `cosecha-assets/previews/ui/maqueta_inicio.png` (`tools/maqueta_inicio.py`): A arriba, B al centro, título en DynaPuff (`cosecha-assets/fuentes/`), botón Jugar celeste y los otros chocolate, mascota abajo a la izquierda. Falta su opinión.
- **Hallazgos:** la barra Dubai (`ui_barra.png`) y el copo de crema (`ui_copo.png`, «la caca») pasan a ser cosas que te encontrás en la chacra. Cada una se puede **comer por un power up** o **vender**.
- Números (APROBADOS por el usuario el 11/12 ~20:10, junto con la maqueta del inicio y la mascota v2):
  - aparece uno a la vez, cada 2 a 3 min, entre las plantas de un corral comprado; si no lo agarrás en 60 s se derrite;
  - el copo es lo común (80 %) y la barra lo raro (20 %);
  - comer el copo: «Azúcar», velocidad ×1,4 por 30 s;
  - comer la barra: «Subidón Dubai», cosecha doble por 20 s;
  - vender: el copo vale 15 pistachos de la mejor raza desbloqueada y la barra 40, con el Tostadero encima.
- **Hechos en el juego el 11/12 (noche)**, en `Build/Hallazgos/Cosecha.exe`, con capturas en `Capturas/hallazgos/` (`-autoshot-hallazgos`):
  - lógica pura en `Runtime/Hallazgos.cs` (`Hallazgos` + `HallazgoReloj`) con 21 tests en `Tests/EditMode/HallazgosTests.cs`; la suite da 195/195;
  - la escena usa `Runtime/HallazgoVista.cs`: el hallazgo entra con un salto, gira, brilla y en los últimos 15 s se aplasta hasta desaparecer;
  - modelos: `cosecha-assets/blender/hallazgos.py` → `Hallazgo_Copo.fbx` y `Hallazgo_Barra.fbx` (barra con envoltorio dorado y crema que se escapa por la punta mordida); material nuevo `M_Hallazgo_Choco`;
  - cae en el medio entre una planta comprada y su vecina más cercana del mismo corral (`Hallazgos.Lugar`), así nunca queda en la valla;
  - **decisión mía, a confirmar con el usuario:** se vende ahí mismo con **R** (el Gordo te lo compra) y se come con **E**. La alternativa era guardarlo en el bolsillo y venderlo en el mostrador;
  - HUD: indicación «Copo de crema · E comer (más rápido por 30 s) · R vender $15» y fichas con cuenta atrás debajo del pegue («Azúcar · 23 s», «Subidón Dubai · 12 s»), que titilan los últimos 3 s;
  - Subidón Dubai duplica los cogollos que larga cada planta que cosechás vos (no los de los peones). Azúcar multiplica la velocidad de las Zapatillas.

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

## 8. Pedido del 11/12 (noche): lista entera, para priorizar
Mostrador v2 aprobado («aplicar esto para todo»); la X se corrió adentro del panel (`maqueta_mostrador.py`, ya regenerada).

**Interfaz**
- Llevar el formato del mostrador (panel ancho a pantalla completa, DynaPuff, celeste + chocolate) a todos los menús: pausa, opciones, raza nueva, cartel, venta, timba.

**3D y personajes**
- Rehacer al Gordo, a los peones y a Curri con el 3D estilizado nuevo (tipo Slime Rancher 2). Hecho el 24/12: §8.25.
- Buscar repos y herramientas que ayuden a hacer ese 3D estilizado (generadores de personajes, shaders toon, addons de Blender).
- Modelar lo que se tira según la venta por mayor: cogollo (1), bolsita (5), paquete (25), y seguir subiendo con los escalones de arriba. Cambia la tabla de `ECONOMIA.md`, donde 5 era «puñado».
- Animación del tiro de un cogollo a la tolva.

**Empleados**
- El primer empleado es Curri (el que mirás y te da risa). Los demás, cada uno con un remate propio, por ejemplo «Lionel Pesci».
- Asignar un empleado a un corral fijo.
- Empleados en el HUD: se pueden cliquear, se mejoran en algún aspecto y muestran cuánta plata hacen por segundo.

**Timba**
- Blackjack con el Gordo, en el mostrador.
- Adentro de la casa, una mesa de D&D en 3D con un Gordo brujo enfrente y una bandeja para tirar. Los dos tiran d20 y gana el más alto (el empate es de la casa). Las cuentas de abajo dan un 95 % de retorno, como la timba de hoy:
  - normal: ganás el 47,5 % de las veces y pagás ×2;
  - con ventaja (tirás dos y te quedás con el mejor): 64 %, paga ×1,5;
  - con desventaja (tirás dos y te quedás con el peor): 31 %, paga ×3. Con ×10 el jugador se lleva el triple de lo que pone y la casa quiebra;
  - para el «×10» que pedía el usuario, una cuarta opción: «a todo o nada», solo gana con 20 natural (5 %) y paga ×18.
- Más juegos para la casa: a decidir.

**Mundo**
- Reparar una tolva del otro lado, para descargar ahí cuando los corrales del fondo quedan lejos.
- La aspiradora existe en el mundo como objeto físico y la tenés que ir a comprar ahí.

### 8.1 Menús en el estilo crema (12/12, hecho)
Inicio, pausa, opciones, mostrador (las 4 pestañas) y raza nueva ya están en Unity con el formato del mostrador v2. El exe está en `Build/Crema`, las capturas en `Capturas/crema` (`-autoshot-ui`) y la lámina en `Capturas/crema/L_menus_crema.png`.
- Las piezas que UI Toolkit no dibuja salen de `cosecha-assets/tools/ui_unity.py` → `Assets/Cosecha/UI/Crema/`:
  - los paneles de crema con su sombra horneada, el chorreado, el título Pistaccio, los rótulos (Mostrador, En pausa, Opciones y el nombre de cada raza) y la mascota;
  - DynaPuff en pesos fijos (600 y 700), porque Unity toma la instancia por defecto de la fuente variable;
  - Baloo 2 con el interlineado achicado (`-junta`, de 1,6 a 1,28 em).
- El inicio y la pausa son la misma pantalla con dos caras: el juego arranca en el inicio; «Salir al inicio» vuelve ahí y «Salir» cierra (en la web no aparece). Opciones es un panel nuevo de la pila (`UiPanel.Opciones`): Esc vuelve a la pausa (test en `UiStackTests`).
- Con un menú abierto se esconde el HUD (`Hud.ShowHud`). Suite: 196/196.
- Falta: la opinión del usuario.

### 8.2 HUD en el estilo crema (12/12, hecho)
- La plata es la píldora de chocolate del mostrador; el canasto, el pegue, los power ups, los avisos, el subtítulo del Gordo y las indicaciones son píldoras de papel con canto. Se usa DynaPuff en lo que se lee de reojo y Baloo 2 `-junta` en el texto corrido. Lo que flota en el mundo (cobro, rebrote) conserva el contorno oscuro.
- El cartel del corral pasó de renglón a tarjeta: foto de la raza, qué se compra («Planta nueva · 9 de 16», «Abrir el corral», «Corral lleno»), el precio en celeste (gris si no alcanza, con «Te faltan») y la E.
- El pegue y los power ups van apilados bajo el canasto (`.hud-izq`), sin hueco cuando no hay pegue.
- Exe: `Build/HudCrema`. Capturas: `Capturas/hud_crema` (+ `ha/` y `fu/`), lámina `L_hud_crema.png`. Suite 196/196.

### 8.3 Empleados: Curri primero, corral fijo y cuadrilla en el HUD (12/12, hecho)
- **Plantel nuevo** (`Peones.Plantel`, uno por nivel de Empleados): Chef Curri, Leo Pepsi (hasta el 24/12, Lionel Pesci), Diego Porlán, Edinson Canabbani, Lebrote James y Usain Bong. Cada uno tiene una frase de remate en la ficha. Usain Bong camina ×1,4.
- **Curri ya no se compra aparte:** es el primer empleado. Las partidas viejas que lo tenían suman un nivel de Empleados (`GameState.FromJson`). Ya no cosecha al doble: lo que lo distingue es que no camina hasta la tolva.
- **Corral fijo:** cada empleado está en «Libre» (va a la planta que más paga) o fijo en un corral abierto. Si su corral no tiene nada maduro, espera adentro, al lado de la tranquera. Desde el 23/12 la zona puede tener varios corrales (§8.22).
- **Ritmo:** es una mejora por empleado de 5 niveles. Cada nivel cosecha ×0,8 y camina ×1,08. Cuesta 120 × 2^índice × 2,2^nivel.
- **Cuadrilla en el HUD:**
  - Arriba a la derecha hay una píldora por empleado con su $/s de los últimos 60 s (`Tasa`) y la foto del corral si está fijo.
  - Tab suelta el mouse sin pausar (`UiPanel.Cuadrilla`); las píldoras se cliquean y se abre la ficha.
  - La ficha muestra el $/s, lo hecho en total, el ritmo con «Mejorar» y la elección de corral.
- Tests: `EquipoTests` (30) y 3 más en `UiStackTests`. Suite: 227/227.
- Exe en `Build/Cuadrilla`, capturas en `Capturas/cuadrilla` (`-autoshot-peones`; pe_10 a pe_13 son las del HUD).
- Falta:
  - que el usuario opine;
  - ¿«remate» era solo el chiste del nombre, o cada uno tiene que cerrar distinto, por ejemplo Pesci que patea de tiro libre?
  - los peones nuevos todavía usan el modelo viejo con otra ropa.

### 8.3b Cada empleado remata a su manera (12/12, hecho)
Pedido del usuario: «que cada uno haga algo en específico»; Canabbani de volea y un séptimo de otro deporte, Novak, que saca.
- Chef Curri: tira de tres planta por planta, desde donde esté (como antes).
- Leo Pepsi: junta el canasto, lo apoya y la mete de tiro libre con comba (zurda), desde unos 16 m.
- Diego Porlán: bombazo de media distancia; en el aire la pelota se mueve (bamboleo tipo Jabulani), desde unos 20 m.
- Edinson Canabbani: tira el canasto para arriba y le pega de volea, desde unos 12 m. Festeja con el arquero.
- Lebrote James: camina hasta la tolva y la vuelca de volcada; se queda colgado un toque.
- Usain Bong: corre (paso ×1,4), vuelca, hace la pose del rayo y se sienta 3 s.
- Novak Porrovic (nuevo, séptimo, $16.000): con raqueta; tira para arriba y saca desde unos 24 m. «Ace» o «Doble falta».
- Pueden errar (salvo la volcada y el pique): cae al lado de la tolva y la podés aspirar.
- Código: `Peones.Golpe`, `Alcance`, `VueloDe`, `Comba`, `Bamboleo`, `Entra`; `Game.Preparar` y `Game.Golpear`; fases `Prepara`, `Volcada`, `Pose` y `Sienta` en `Peon`. Tests en `RemateTests.cs` (247/247).
- Build en `Build/Remates`, capturas en `Capturas/remates` (`-autoshot-remates`).

### 8.4 Mundo, tanda 1: bultos por escalón e inicio sin crema chorreada (12/12, hecho)
El usuario respondió «sí a todo»: la tolva rota del otro lado, los nombres por escalón y el inicio sin la crema chorreada.
- Escalones renombrados: Cogollo (1), Bolsita (5), Paquete (25), Ladrillo (100), Fardo (500). `ECONOMIA.md` actualizado.
- Modelos en `cosecha-assets/blender/bultos.py`: bolsita de nylon atada (transparente, con cogollos adentro), paquete de papel madera con hilo y sello, ladrillo prensado en cinta de embalar con una esquina rota y fardo de arpillera con tres sogas.
- `Economy.Bulto(n)` elige el modelo según cuántos lleva el tiro; vale para el jugador, los remates de los empleados y Curri. Lo pesado gira menos y no se entierra al caer.
- El inicio ya no muestra `Chorreado.png`.
- Ojo: los modelos nuevos necesitan reconstruir la escena (`SceneBuilder.BuildBatch`) antes de compilar.
- Build en `Build/Bultos`, capturas en `Capturas/bultos`. 260/260 tests.
- Falta del punto 3: la segunda tolva (rota, se arregla) cerca de los corrales del fondo, la aspiradora como objeto físico y la animación del tiro.

### 8.5 Mundo, tanda 2: la tolva rota del fondo (12/12, hecho)
- **Dónde:** al final del camino central, en (0, 24), entre los dos corrales del fondo. El camino de tierra ahora sigue hasta ahí y deja un claro alrededor (`GroundShape.PathMask`).
- **Rota:** el embudo está vencido hacia un poste partido, abollado y con un agujero de óxido. Faltan tablas, que están tiradas en el pasto, el caño está suelto, salen yuyos secos y tiene un cartón que dice «No anda».
- **Arreglo:** al lado aparece la tarjeta del cartel («Tolva rota · Arreglala y descargá acá», $2.500 desde el 14/12, E). No está en el mostrador. Al pagar aparece la tolva arreglada con un rebote: tiene una tabla nueva sin pintar, el poste entablillado, un parche remachado, el caño a un tacho y un cartel de «Vendé acá».
- **Después:** el jugador tira en la que tenga más cerca. Cada peón y Curri eligen la tolva andando más cercana cuando salen a descargar. Los cogollos sueltos van a la boca más cercana.
- Modelo: `cosecha-assets/blender/tolva_rota.py` → `TolvaRota.fbx`, con las piezas de `club.py`: `Rota`, `Arreglada`, `HopperMouth` y `Frente`. Escena: `SceneBuilder.BuildTolvaFondo` y `Runtime/TolvaFondo.cs`. Lógica pura en `Runtime/Tolvas.cs` (`Cercana`, `FrenteARota`), con 9 tests en `TolvasTests.cs`. Suite: 269/269.
- De paso: el subtítulo del Gordo se corre arriba de la indicación cuando la tarjeta es alta. Antes tapaba el nombre del cartel del corral con «Te faltan».
- Build en `Build/Tolva`, capturas en `Capturas/tolva` (`-autoshot-tolva`). En la prueba entró un fardo y la cuadrilla de los corrales del fondo cobró 4 veces ahí.
- Precio: era $6.000 provisorio; el 14/12, con la economía rehecha, quedó en **$2.500** (ver `ECONOMIA.md`).

### 8.6 Mundo, tanda 3: la aspiradora rota en un banco (12/12, hecho)
- **Dónde:** en un banco de taller delante del club, del lado opuesto a la tolva, entre la puerta y las macetas. Lo eligió el usuario («junto al mostrador»). Ya no está en el mostrador.
- **Rota:** sobre un tablón con dos caballetes. Es la misma `Aspiradora.fbx` de la primera persona, acostada de costado, vacía y sin la boquilla, que quedó tirada en el piso. Arriba hay cinta, destornillador, tornillos sueltos, una aceitera, un trapo y una mancha de aceite. Abajo, un cajón con chatarra y un cartón que dice «Se arregla».
- **Arreglo:** al lado aparece la tarjeta del cartel («Aspiradora rota · El Gordo te la arregla», $300, E). Sin tijeras, dice «Primero comprá las tijeras» y no muestra la E. Si el mostrador también queda al alcance, gana el más cercano. Al pagar, la aspiradora y la boquilla vuelan a la mano achicándose, el cartón desaparece y el banco queda con las herramientas.
- **El Gordo:** cuando lo próximo que conviene es la aspiradora, en el mostrador te manda al banco («Está en el banco, al costado del club»). `Tienda.Proximo` también mira lo que se compra en el mundo.
- Modelo: `cosecha-assets/blender/aspi_rota.py` → `AspiradoraRota.fbx`, con las piezas de `club.py`: `Banco`, `Cartel`, `Apoyo`, `Boquilla` y `Frente`. Escena: `SceneBuilder.BuildAspiRota`, que desarma el prefab de la aspiradora para soltar la boquilla, y `Runtime/AspiRotaVista.cs`. Lógica pura en `Runtime/AspiRota.cs`, con 7 tests en `AspiRotaTests.cs`. Suite: 276/276.
- Trampa: en batch, `Renderer.bounds` no se actualiza después de mover un objeto. Para apoyar cosas, `SceneBuilder.Limites` calcula la caja desde las mallas.
- Build en `Build/Aspi`, capturas en `Capturas/aspi` (`-autoshot-aspi`, y `aspi_banco` / `aspi_lado` del CaptureTool).
- Falta: que el usuario opine. Pendiente aparte: rehacer la economía.

### 8.7 Mundo, tanda 4: la animación del tiro a la tolva (13/12, hecho; con esto se cierra el punto 3)
El usuario escribió «seguí» sin elegir entre esto y rehacer la economía, así que fue esto. Lo que se ve, en tres tiempos:
- **Salida:** el cogollo (o el bulto) asoma de la boquilla a la mitad de su tamaño, se pasa un 12 % y se asienta en 0,22 s. La boquilla escupe un soplido de aire con dos hojitas, y el retroceso del brazo crece con el bulto.
- **Vuelo:** durante los primeros 0,6 s va soltando una estela de hojitas (doradas, si el cogollo es dorado). Solo en los tiros del jugador.
- **Llegada:** se cobra al entrar, como antes, pero el cogollo ya no desaparece de golpe. La tolva se lo traga en 0,14 s achicándolo y bajándolo a la garganta. La tolva se aplasta, se ensancha y rebota con un resorte. Un cogollo suelto se nota poco; un fardo la aplasta mucho más. Con una ráfaga queda hundida «comiendo», y cada golpe empuja menos cuanto más hundida está. Vale para las dos tolvas y también para los remates, Curri y los peones que descargan.
- Código: lógica pura en `Runtime/Tiro.cs` (`Salida`, `ConEstela`, `TragoEscala`, `TragoAvance`, `Fuerza(n)`, `Escala(x)` y el struct `Resorte`), con 9 tests en `TiroTests.cs`. Suite: 285/285. `Runtime/TolvaGolpe.cs` mete en tiempo de juego la malla `Hopper` del club y el FBX de la tolva del fondo dentro de un pivote apoyado en la base (`Game.ArmarGolpes`). `Fx.Soplido` y `Fx.Estela`. En `LooseBud` se agregaron `mio`, `trago` y `esc` (la escala con la que vuela).
- Capturas en cámara lenta con `-autoshot-tiro` en `Capturas/tiro`; `lamina_tiro.png` compara la tolva cuadro a cuadro. Build en `Build/Tiro`.
- Lo que decidió Claude: los tiempos, cuánto se aplasta la tolva y que la estela sea solo del jugador. Falta que el usuario opine.

### 8.8 Economía rehecha (14/12)
El usuario escribió «seguí con todo lo siguiente» sin decir qué no le cerraba de la economía, así que se rehízo la simulación con lo que el juego tiene hoy y se fijaron los precios pendientes. Detalle en `ECONOMIA.md` (sección «Rehecha el 14/12»).
- `sim/economia.py` ahora usa las distancias reales de los corrales (12,5 · 20,1 · 27,8 m) y la tolva del fondo (21,3 · 13,7 · 6,7 m), y modela a los 7 empleados como en `Peones.cs`: Curri tira desde donde está, cada peón camina hasta el alcance de su remate y la mejora de ritmo entra entre las compras.
- La tolva del fondo pasa de $6.000 provisorio a **$2.500** (`Tolvas.Costo`, test actualizado). Con ese precio el bot la arregla en el min 21, apenas abre Abuelo Sigma. Probado de $1.500 a $9.000: no mueve el final, sirve para caminar menos.
- Duración sin cambios: 29 min el jugador bueno y 42 el lento. Ningún otro precio cambió.
- Falta: que el usuario diga si algo no le cierra (ritmo, precios o duración). Las palancas están en `ECONOMIA.md`.

### 8.9 Blackjack con el Gordo (14/12; reemplazado por §8.11: la pestaña del mostrador ya no existe)
- Nueva pestaña **Blackjack** en el mostrador, al lado de Timba. Se abre y se apaga con ella (`Tienda.Visible`).
- Reglas: un mazo de 52 que se mezcla en cada mano. El Gordo pide hasta 17 y se planta con 17 blando. El blackjack de entrada paga 3 a 2 y, si el Gordo tiene blackjack, perdés enseguida. Se dobla solo con las dos primeras cartas, y no se separa. El retorno da alrededor del 98-99 %, verificado en un test con 40.000 manos.
- Paño verde con la mano del Gordo (una tapada) y la tuya. Las cartas entran volando una atrás de otra, la tapada se da vuelta y el Gordo saca de a una cada 0,6 s (`Game.BjTick`). El resultado va en una línea al pie del paño. Lo que dice el Gordo, en su globo (`Hud.BjDice`). Los palos se dibujan con Painter2D, porque la fuente no trae ♠♥♦♣.
- Código: `Runtime/Blackjack.cs` (puro), `Game.Bj*`, `Hud.BlackjackTab`, estilos `.bj-*` y `.carta*` en `Hud.uss`, y `Sfx.Carta` / `BjFin`. `GameState.bj` / `bjNeto` llevan la cuenta.
- Tests: `BlackjackTests.cs` (16). Suite: 301/301.
- Build en `Build/Blackjack`, capturas en `Capturas/blackjack` (`-autoshot-bj`).

### 8.10 Mesa del brujo en la casa (14/12, HECHA; falta opinión)
- Lógica: `Runtime/Brujo.cs` (puro), con los 4 modos: normal ×2 (47,5 %), con ventaja ×1,5 (64,1 %), con desventaja ×3 (30,9 %) y a todo o nada ×18 (5 %). En «a todo o nada» el 20 natural gana aunque el Gordo también saque 20. El empate es de la casa y el retorno va del 90 al 96 %. Tests en `BrujoTests.cs`.
- La sala sale de Blender (`cosecha-assets/blender/casa.py` → `Casa.fbx`, `GorroBrujo.fbx`, `D20.fbx`): piso de tablas, paredes ciruela con zócalo, techo con vigas, ventana en arco con luna, biblioteca, alfombra redonda, mesa con cuero y costura, bandeja con paño verde, sillón alto, banqueta, apliques y candelabro con velas, bola de cristal, caldero y ramas colgadas. Los empties (Entrada, Salida, Silla, BrujoSpot, Bandeja, Luz_*) dicen dónde va cada cosa. Va abajo del campo (`Casa.Origen` = (0, −40, 2)): no toca el límite del jugador. Adentro se apagan el sol y la niebla, la cámara corta a 25 m y la luz es de 4 puntuales que titilan (`CasaVista`).
- El brujo es una copia del Gordo con túnica violeta (`M_BrujoTunica`) y gorro cónico colgado de la cabeza (`GorroBrujo.fbx` se importa con `preserveHierarchy`). `Gordo.brujo` lo separa del de afuera: solo habla el que está del lado del jugador (frases `brujo_entra`, `brujo_sienta`, `brujo_quieto` y `Brujo.Frase` después de cada tirada).
- La puerta del club: «E · Entrar a la casa» con fundido a negro (`Casa.Negro`) y teletransporte. Cerrada hasta que abre la timba («La casa del Gordo · todavía no te invitó»). Con el banco de la aspiradora al lado gana el que mirás. Adentro, «E · Sentarse con el brujo» en la banqueta y «E · Salir al campo» mirando la puerta.
- Sentado: la cámara baja a 1,18 m, se esconde la mano y abajo queda un panel chico (`UiPanel.Brujo`, `HudBrujo.cs`) con los 4 modos (teclas 1-4), las apuestas de `Timba.Apuestas` (clic tira, Espacio repite), la chance y el resultado. Los d20 caen en la bandeja, suenan al rebotar, y arriba de cada uno queda su número: dorado el que gana, gris el descartado. Desde el 24/12 caen con física de verdad (§8.24).
- `-autoshot-brujo` hace 13 capturas en `Capturas/brujo`. Build en `Build/Brujo`. Suite 321/321.
- La puerta de salida, que quedaba oscura, tiene su aplique desde el 24/12 (§8.27).
- Para después: el gorro tapa un poco las orejas; el Gordo de afuera sigue en el mostrador mientras el brujo está adentro (son dos copias).

### 8.11 Blackjack en 3D en la casa del Gordo (15/12, HECHO; falta opinión)
Pedido del usuario: «el blackjack estaría bueno que sea 3D y tenga la lógica completa y correcta de blackjack y tengas fichas de casino». Eligió hacerlo en la casa del Gordo y con la plata a la vista: las fichas son tu plata, sin caja para cambiar.
- **Reglas de casino** (`Runtime/Blackjack.cs`, puro):
  - Zapato de 6 mazos con carta de corte al 75 % (±8 cartas); se mezcla antes de la ronda siguiente.
  - El Gordo se planta con 17 blando y espía la carta tapada cuando muestra As o 10.
  - Seguro 2 a 1 por la mitad de la apuesta; pago parejo si tenés blackjack contra un As.
  - Blackjack 3 a 2.
  - Se separan pares del mismo valor (10 con K vale) hasta 4 manos. Los Ases separados reciben una carta y no se vuelven a separar, y 21 en una mano separada no es blackjack.
  - Se dobla con cualquier par de cartas, también después de separar.
  - Rendición tardía (devuelve la mitad).
  - Si todas tus manos se pasaron o te rendiste, el Gordo no saca.
  - Mesa de $10 a $25.000.
  - El test de estrategia básica (200.000 rondas) da una ventaja de la casa de entre −1 % y 2 %.
- **Fichas** (`Fichas` en `Blackjack.cs`): $5, $10, $50, $250, $1.000 y $5.000. La de $5 solo sirve para pagar el 3 a 2 y el seguro; se apuesta desde la de $10.
- **El ala del blackjack** (`casa.py`):
  - La sala se estira a la derecha pasando un arco con el cartel «Blackjack».
  - Mesa de media luna con baranda acolchada y paño impreso: «Blackjack paga 3 a 2», «Seguro paga 2 a 1» y «El Gordo pide con 16 y se planta con 17».
  - Círculo de apuesta, bandeja de fichas con 6 compartimentos, zapato, descarte, banqueta, lámpara verde colgante, cartel en la pared y aparador con botellas.
  - Los empties `BJ_*` dicen dónde va cada cosa.
- **Texturas** (`cosecha-assets/texturas/casino.py`): `Cartas.png` es el atlas de las 52 cartas más el dorso frambuesa con hoja; `Fichas.png` lleva la cara y el canto de cada ficha.
- **Vista 3D** (`BlackjackVista.cs` + `MesaBJ.cs` puro):
  - Las mallas de cartas y fichas se hacen en código.
  - Las cartas salen del zapato de a una (0,2 s), vuelan y se dan vuelta. La tapada se da vuelta en su lugar, la del doble va atravesada y al terminar van al descarte.
  - Las fichas se calculan cada cuadro a partir del estado:
    - tu plata en pilas a la izquierda (hasta 20 por valor);
    - lo armado en el círculo;
    - apuesta, doble, premio y seguro por mano;
    - la bandeja del Gordo.
  - Lo que perdés vuela a la bandeja; lo que ganás sale de la bandeja y, después de 1,6 s, vuelve a tus pilas.
  - Cartas un 25 % más grandes que las reales para que se lean sentado.
- **El Gordo atiende las dos mesas** (hasta el 23/12; desde §8.22 cada mesa tiene su dueño): al sentarte en la otra, un fundido lo cambiaba de lugar. Detrás del blackjack queda a la altura del sillón (no tiene piernas). Frases nuevas `bj_sienta`.
- **Jugar**: «E · Sentarse a la mesa de blackjack» (`UiPanel.Blackjack`).
  - Al apostar: teclas 1-5 ponen fichas ($10 … $5.000), Borrar las saca y Espacio reparte (sin fichas, repite la última).
  - Con el seguro: 1 sí, 2 no.
  - Jugando: 1 pedir, 2 plantarse, 3 doblar, 4 separar, 5 rendirse.
  - E te levanta, pero no en mitad de una mano: ahí Esc pausa.
  - El Gordo juega cuando las cartas quedaron quietas.
- **Interfaz** (`HudBlackjack.cs`):
  - Panel chico abajo con lo que se puede hacer en cada momento y la tarjeta de pino con el resultado.
  - Píldoras en la mesa: puntos de cada mano (celeste la activa, dorado si ganó, rosa si perdió), los del Gordo en violeta y lo apostado en el círculo.
  - Sentado a la mesa, el subtítulo del Gordo va arriba.
  - El globo del Gordo ya no se corta arriba.
- La pestaña Blackjack del mostrador se sacó (`Tienda`: Herramientas, Razas, Venta, Timba).
- **Tests**: `BlackjackTests` y `MesaBJTests` (layout y recortes de textura). Suite 345/345.
- **Capturas**: `-autoshot-bj` saca 17 capturas en `Capturas/blackjack3d` con cartas cargadas: reparto, Gordo que se pasa, separar con doble, seguro que salva, blackjack, de costado y vuelta al brujo. Build en `Build/Blackjack3D`.
- La banqueta del Gordo detrás de la mesa se hizo el 24/12 (§8.27).

### 8.12 Opinión del 15/12 y lo que sigue
Sobre la casa, el usuario dijo: «me encantó». Pidió tres cosas:
- ver bien las cartas;
- un tope más alto;
- dados de verdad para el brujo: un d20 con las 20 caras numeradas, tirado con física y visto de arriba. **Hecho el 24/12, ver §8.24.**

**Hecho el 15/12:**
- Mesa de $10 a **$100.000**, con la ficha nueva de **$25.000** en frambuesa (tecla 6).
- La bandeja del Gordo tiene 7 compartimentos (`casa.py`), y el atlas `Fichas.png` pasa a 3584×640 (`casino.py`).
- **Tab** pone la vista de arriba: la cámara se para sobre tu lado del paño y mira casi a pique (`MesaBJ.Arriba*`, `PlayerController.arriba`, `Game.BjArribaTick`). Otra vez Tab vuelve a la vista sentada.
- Se arregló el bug que no dejaba ver la séptima ficha: `Array.Clear(…, 6)` estaba fijo.
- Tests: 345/345.
- Capturas `bj_5b_arriba` y `bj_9b_separadas_arriba` en `Capturas/blackjack3d`.
- Exe: `Build/Blackjack3D`.

**Lo que sigue (decidido el 15/12, ver `PROGRESION.md`):**
- Llenar el pozo de después de la aspiradora con las cuatro líneas: manguera y aspersores, bici y cuatriciclo, cotorras y gomera, caño de vacío y dron.
- Metas a la vista: la deuda con el Gordo en cuotas, más encargos.
- La cueva se abre al terminar la chacra y reemplaza a «la quebrada».
- El nivel 3 (tu propio club) queda para más adelante.

### 8.13 Tanda 1 de PROGRESION.md: manguera y aspersores (15/12)
Qué hay:
- **La canilla**: está al lado del corral 1, mirando a la tolva (`Riego.Canilla`). Tiene el rollo de manguera colgado y la pistola en el gancho. Con E comprás la manguera ($150, pide las tijeras). Después de comprarla, el rollo y la pistola desaparecen.
- **La manguera en la mano**: es una pistola de riego verde con dial amarillo y usa la misma empuñadura que la aspiradora. GripFit las acomoda a las dos con `Pistola()`.
  - Con 2 o la rueda del mouse la sacás.
  - Con 1, la rueda o el clic derecho la guardás.
  - Mientras está afuera no cosechás ni tirás a la tolva.
  - Con el clic izquierdo o F sale el chorro. Moja las plantas que agarra la mira, hasta 7 m: cada una rebrota al doble durante un minuto y medio (eran 20 s hasta el 23/12, §8.22). Al pie le queda un charco oscuro y su anillo se pone celeste.
  - Salpica donde pega el chorro y tiene un siseo propio en loop.
- **El aspersor**: se compra con R en el cartel del corral. La tarjeta suma el renglón «R · Aspersor $X». Cuesta $150 × 3^corral y pide la manguera y el corral abierto.
  - Aparece en el medio del corral con un saltito.
  - Gira a los golpecitos y tira un chorro que barre. Ese corral rebrota ×4/3 para siempre.
  - El cartel avisa «Con aspersor · rebrota más rápido».
- **El Gordo** recomienda la manguera («cuelga de la canilla») y los aspersores («se pide con R en el cartel»).

Dónde está el código y los modelos:
- Modelos:
  - `herramientas.py` → `build_manguera` (`Manguera.fbx`);
  - `riego.py` → `Canilla.fbx` y `Aspersor.fbx`.
- Código:
  - lógica y vistas: `Riego.cs`, `RiegoVista.cs`;
  - jugador y mano: `Game.RiegoTick`/`SacarManguera`, ViewModel (`manguera`);
  - efectos: `Fx.Chorro`/`Salpicar`/`Rociar`, `Sfx.SetAgua`;
  - planta: `PlantField.Mojar`/`CharcoTick`.

Verificación:
- 358 tests, entre ellos 13 nuevos en `RiegoTests`.
- Capturas con `-autoshot-riego` en `Capturas/riego` (16 capturas).
- El exe está en `Build/Riego`.

Falta la opinión del usuario. La tanda 2 (bici y cuatriciclo) quedó postergada a pedido del usuario; se siguió con la 3.


### 8.14 Tanda 3 de PROGRESION.md: cotorras y gomera (15/12)
La bici y el cuatriciclo se saltearon a pedido del usuario. Sin ellos, el sim (`sim/cosas.py`) da:
- Jugador bueno: fin a los 27 min y la gomera a los 14:37.
- Jugador lento: fin a los 41,7 min.

**Las cotorras** (`cotorras.py`) son verdes con pecho gris, como las de acá. Tienen la cabeza y las alas sueltas para animarlas.
- **Cuándo vienen**:
  - Aparecen cuando abrís Mandarina, el corral 2.
  - La primera bandada llega a los 25 s; después, cada 70 a 110 s.
  - Son 5 y eligen un corral con 3 plantas maduras o más. Cuantas más maduras tiene un corral, más chance de que lo elijan.
  - Avisan con un cartel («Cotorras en Mandarina Tóxica…») y el Gordo las comenta.
- **Qué hacen**:
  - Llegan volando del monte en arco y cada una se posa arriba de una planta distinta.
  - Picotean 6,5 s y se comen la planta: queda en cero y, si era dorada, pierde el dorado. Después saltan a otra.
  - Si pasás a menos de 3 m, la cotorra se corre a la planta libre más lejos tuya y empieza de nuevo.
  - A los 30 s se van solas, o antes si se quedan sin comida.
- **La gomera** cuesta $1.500 en el mostrador. Aparece cuando abrís Mandarina.
  - Se saca con 3 o con la rueda. El 1, la rueda o el clic derecho la guardan.
  - Se estira manteniendo el clic o F: la bolsa viene hacia la cara, la mano apunta y tiembla al tope.
  - Al soltar sale la piedra, que cae con gravedad (14 a 34 m/s según cuánto estiraste). La bolsa se pasa y rebota.
  - Recarga en 0,35 s.
- **La pedrada**:
  - Si le das a una cotorra, da una vuelta en el aire, suelta una pluma y se va toda la bandada. Tardan 35 s más en volver.
  - Si la piedra cae a menos de 1,8 m de una cotorra, también se van, pero sin pluma.
  - La pluma baja hamacándose y en el piso brilla y gira. Se levanta pasando por arriba y paga 12 × el valor de tu mejor raza, con el tostado. Dura 45 s.
- **El HUD**: tiene una pista mientras usás la gomera («Mantené el clic para estirar · 1 guarda la gomera»). En controles aparece «Manguera · gomera · volver: 2 3 1».
- **El Gordo** tiene líneas nuevas para cuando llegan las cotorras (con y sin gomera), para la gomera y para la pluma.
- **El estado** cuenta comidas, piedras, pedradas, espantadas y plumas.

Dónde está el código y los modelos:
- Modelos: `cotorras.py` → `Cotorra.fbx`, `Pluma.fbx` y `Gomera.fbx`.
- Lógica pura:
  - `Cotorras.cs`: `Cotorras`, `Gomera`, `Extras`, `BandadaReloj`.
  - `Extras` maneja lo que tenés en la mano: nada, manguera o gomera.
- Vista: `CotorrasVista.cs`.
- Juego:
  - `Game.CotorrasTick`, `GomeraTick`, `Pedrada`, `LevantarPluma`, `Sacar(Extra)`.
  - La manguera pasó al mismo sistema de `Extra`.
- La mano en primera persona:
  - ViewModel (`gomera`). Las gomas son dos LineRenderer atados a las puntas de la malla de la bolsa.
  - `GripFit` (`GomeraGrip`/`GomeraEuler`).
- Sonido: `Sfx.Cotorras`, `Picotazo`, `Estirar`, `Gomera`, `Piedra`, `Pedrada`, `Pluma`.

Verificación:
- 375 tests, entre ellos 17 nuevos en `CotorrasTests`.
- Capturas con `-autoshot-cotorras` en `Capturas/cotorras` (14 capturas). La piedra pega de verdad, no es forzada.
- El exe está en `Build/Cotorras`.

Falta la opinión del usuario. Sigue la tanda 4: caño de vacío y dron.

### 8.15 Tanda 4 de PROGRESION.md: caño de vacío y dron (15/12)
Los precios son los del sim y no se tocó la economía: el caño cuesta $9.000 y el dron, $9.000.

**El caño de vacío** (`cano_dron.py` → `Boca.fbx`, `Arco.fbx`, `CanoPico.fbx`):
- **Cuándo y dónde se compra**:
  - En el mostrador, cuando abrís el cuarto corral (Cof Cof Frutilla).
  - Aparece una **boca** en cada corral abierto, y en los que abrís después.
- **Cómo es la boca**:
  - Un embudo galvanizado con el labio rojo, contra la tranquera, del lado del fondo. El cartel queda del lado del club.
  - Detrás sube el caño por un poste de madera.
- **Por dónde va el caño**:
  - De cada boca sale un ramal que cruza al medio del camino.
  - El tronco corre colgado a 3,4 m de unos arcos en los pasillos entre corrales.
  - Dobla 2,4 m antes del club y baja con una campana de goma sobre la tolva del club.
  - El caño es una malla hecha en Unity (`Tubo.Malla`), con codos redondeados y cuplas cada 2,6 m.
- **Cómo se usa**:
  - Le tirás con el clic derecho como a una tolva y cobrás en el acto. La indicación dice «Tirá al caño».
  - El embudo se aplasta, suena un chupón y un **bulto** viaja por el caño a 15 m/s. Tarda unos 2 s.
  - Al llegar, la tolva del club se aplasta y larga hojitas.
  - Los tiros seguidos viajan en el mismo bulto, que engorda.
- **Quién lo usa**: solo vos y el dron. Los empleados siguen con las tolvas, así no cambia la economía del sim.
- **Los arcos**: se sacó el que iba en el tramo hacia la tolva, porque tapaba el mostrador.

**El dron** (`Dron.fbx`):
- **Cómo es**: casco crema y frambuesa, cuatro hélices con aro, cúpula con cámara y una garra de tres dedos colgada de un cable.
- **Qué hace**:
  - Sigue duplicando el ritmo de los empleados.
  - Desde ahora se ve: sale de arriba del club y da vueltas a 4,6 m sobre los corrales abiertos.
  - Cuando un cogollo o un ladrillo de Curri queda quieto 3 s en el pasto, a más de 4 m tuyo, va a buscarlo:
    1. Viaja alto.
    2. Se para a 1,8 m encima.
    3. Baja la garra con el cable.
    4. Engancha.
    5. Sube.
    6. Lo suelta 1,5 m arriba de la boca más cercana (una tolva o el caño).
  - No toca el canasto que un peón tiene apoyado para el remate.
- **Cómo se mueve**: se inclina para donde acelera, las hélices giran y la garra se hamaca y se cierra cuando lleva algo.
- **Sonido**: zumba según la distancia.
- **El Gordo** tiene dos líneas para el caño y dos para el dron.
- **El mostrador**: entró a la demo, porque ya tiene modelo.

Dónde está el código:
- Lógica pura:
  - `Cano.cs`: `Cano` (lugares, tronco, ramal, ruta y arcos) y `Tubo` (redondear, largo, punto a distancia, malla).
  - `Dron.cs`: `Dron` (elegir, volar, ronda, inclinación) y `DronPiloto` (fases Ronda, Va, Baja, Sube, Lleva y Suelta).
- Vistas: `CanoVista.cs`, `DronVista.cs`.
- Juego:
  - `Game.HopPara` es la boca más cercana para tus tiros e incluye las del caño.
  - `LooseBud` tiene flags nuevos: `boca`, `dron`, `quieto`.
  - Métodos nuevos: `DronBuscar`, `DestinoDron`, `DronEngancha`, `DronSuelta` y `SoltarSuelto` (para las capturas).
- Sonido: `Sfx.Chupon`, `CanoLlega`, `Enganche` y el loop `SetDron`.
- El estado cuenta `canos` y `dronados`.
- Materiales: `M_Cano`, `M_CanoPintura`, `M_CanoMadera`, `M_DronCasco`, `M_DronLuz`, `M_DronCable`.

Verificación:
- 394 tests, entre ellos 19 nuevos en `CanoDronTests`. Se cambió el de la tienda, porque el dron ya entra.
- Capturas con `-autoshot-cano` en `Capturas/cano`:
  - 4 tiros por el caño.
  - El bulto se ve en el tronco.
  - El dron juntó 3 cogollos tirados; metió 2 por el caño y 1 en la tolva.
- Las rutas `-autoshot-tiro` y `-autoshot-tolva` siguen dando bien.
- El exe está en `Build/Cano`.

Falta la opinión del usuario. Sigue la tanda 5: cuotas de la deuda y encargos del Gordo.

### 8.16 Tanda 5 de PROGRESION.md: cuotas de la deuda y encargos del Gordo (15/12, HECHA; falta opinión)
El usuario eligió: la última cuota cierra la chacra (la quebrada salió de la tienda), las cuotas dan historia y un adorno, y los encargos tienen una multa chica. Los textos son de trabajo hasta que el usuario escriba la historia.

**La deuda** (`Deuda.cs`, pizarrón de `deuda.py` → `Pizarron.fbx` y `Recibo.fbx`):
- **Cuánto y en cuántas cuotas**: $750.000 en 8 cuotas: $100 · $200 · $350 · $700 · $2.000 · $8.000 · $30.000 · $708.650. Con el jugador bueno, el sim las da cada 3 min, más o menos.
- **Dónde se paga**: en el mostrador, en la sección «La deuda», que está arriba de todo en Herramientas.
- **Qué no cambia**: la cuota no entra en lo que recomienda el Gordo como «lo próximo», que sigue siendo una compra. No tiene plazo.
- **En el HUD**: debajo del tanque va la píldora «Cuota 3 de 8», con una barra celeste que se llena con tu plata y el monto en chocolate. Si hay multa, el monto se pone rojo.
- **El pizarrón de la deuda**:
  - Está parado al costado del banco de la aspiradora, girado hacia el camino.
  - Arriba dice «Deuda» en tiza y tiene 8 lugares numerados.
  - Cada cuota pagada clava un recibo con el sello rojo y la chinche: entra grande y se bambolea.
- **Qué pasa al pagar**: el texto de la cuota sale en el aviso y el Gordo dice una línea (categoría «cuota»).
- **La última cuota** marca `won`, corta los encargos y muestra «Fin de la chacra». La cueva queda para la tanda 6.

**Los encargos** (`Encargos.cs`):
- **Cuándo aparecen**: el primero al minuto de tener la aspiradora. Después, uno cada 2 min, contados desde que termina el anterior.
- **Qué piden**: una raza abierta al azar (no repite la anterior, salvo que haya una sola).
- **Cuánto piden**:
  - Lo que juntás en 40 s a tu ritmo, medido como media exponencial de 90 s, redondeado a 5.
  - Como mínimo, 10.
  - Nunca más del 60 % de lo que da ese corral en el plazo.
- **Plazo**: 2 min. En la casa, el reloj se frena.
- **Qué cuenta**: los cogollos de esa raza que tirás vos a una tolva o al caño, y los que mete el dron. Los de los peones no cuentan. En un tiro mezclado, cuentan solo los de la raza pedida.
- **Qué pagan**: un premio de 1,5 veces lo que vale lo pedido en la tolva, arriba de lo que cobrás ahí.
- **Si se vence**: la mitad del premio se suma a la cuota en curso, o sea que la deuda crece. No te saca plata.
- **En el HUD**: debajo de la cuota va la foto de la raza, «Traeme 30 de Zorrino Default», 12/30 con una barra verde y el reloj, que se pone rojo en los últimos 20 s.
- **El aviso**: el Gordo lo grita y suena una campanita. Hay sonidos distintos para el cumplido y para el vencido, y el Gordo tiene líneas en «encargo_bien» y «encargo_mal».

**Calibración**: en el sim, solo las cuotas alargaban el juego a 31,7-32 min (bueno) y a 47,5-48,7 (lento). Con los encargos (+20 % de ingreso) vuelve a 28,0-28,2 y 42,8-43,5. La capa de cuotas y encargos del sim no está en `economia.py`: es un script aparte, igual que el ajuste de la multa con el ritmo propio.

**Pruebas**: `DeudaEncargosTests.cs` (20 tests) y dos tests viejos ajustados (la quebrada). En total, 413/413. La ruta de capturas es `-autoshot-deuda` (`Capturas/deuda`, `resumen.png`). Dio: un encargo de 30 cumplido (+$45), uno vencido (multa de $68 sobre un premio de $135) y las 8 cuotas pagadas. La ruta `-autoshot-tiro` sigue bien. El exe está en `Build/Deuda`.

### 8.17 Tanda 6 de PROGRESION.md: la cueva, greybox y montacargas (16/12, HECHA; falta opinión)
El usuario eligió: la cueva va en la misma escena, abajo de la chacra, y el montacargas baja de verdad. Hay moho (para la tanda 4 de la cueva), el capítulo entra en la demo y el NPC lo escribe él después.

**Cómo se entra:**
- Al costado del club, en (-7,4, -13,5), hay una trampilla de dos tapas con un castillete de mina encima: patas en A y rueda de rayos.
- Tiene candado hasta pagar la última cuota (`Deuda.Saldada`). Al saldar la deuda, el aviso dice que la trampilla ya no tiene candado.
- Sin usar, la jaula queda guardada 3 m abajo, con las tapas cerradas: no se ve.
- Con una sola E, la jaula sube, las tapas se abren, te subís y baja. Si te alejás más de 3,5 m, se vuelve a guardar.
- Abajo, E junto a la jaula para subir. Si la dejaste arriba, la misma E la llama.

**El montacargas** (`Cueva.cs`, lógica pura con tests):
- Baja 60 m en 6 s, con aceleración y frenada (velocidad máxima 15 m/s), más 0,45 s para acomodarte en el centro.
- Mientras viajás, mirás para todos lados pero no caminás.
- Las tapas están abiertas solo mientras la jaula pasa por la boca, en sus primeros 6 m.
- Al llegar suena la campana.

**La cueva** (`cueva.py` → `Cueva.fbx`, `Montacargas.fbx`, `Trampilla.fbx`):
- El pozo tiene entibado de madera: dos guías y un anillo octogonal cada 4 m, que pasan rápido al bajar. Tiene 5 focos.
- Abajo está la parada, con su foco y el cartel «Nivel 1».
- Después vienen un paso y una sala grande con 15 macetas vacías en 3 grupos, cada grupo bajo una lámpara de sodio colgante.
- Hay estalactitas y estalagmitas redondeadas, raíces que cuelgan, 12 grupos de hongos celestes que brillan y un rincón con cajones donde va a ir la casa.
- En Unity, la roca y el piso se cortan en trozos de 6 m por el límite de luces por objeto. Ese límite pasó de 4 a 8 en `PC_RPAsset`. Hay 15 luces puntuales, apagadas en la superficie.

**La luz al bajar** (`Cueva.Hundido`):
- Entre la boca y los 14 m bajan el sol, el ambiente y la distancia de dibujado, y entra una niebla azul oscura.
- Abajo el fondo es color liso.
- Al subir vuelve todo.
- Abajo suenan gotas con eco.

**Abajo no anda lo de la superficie**: `Abajo = EnCasa || EnCueva || Montado` apaga tolvas, tienda, cotorras, encargos, el Gordo y el dron.

**Pruebas**: `CuevaTests.cs` (15 tests); en total, 428/428. La ruta de capturas es `-autoshot-cueva` (`Capturas/cueva`, 18 tomas). Dio:
- subido a los 1,7 s y llegada abajo a los 8,2 s;
- al subir otra vez, el sol vuelve a 1,65;
- alejado, la jaula queda guardada y las tapas cerradas.

El exe está en `Build/Cueva`.

**Lo que sigue en la cueva** (CAPITULO2): 2 macetas con lámparas y rebrote por luz · 3 el montacargas como tolva · 4 humedad, moho y ventiladores · 5 casa, cama y NPC (la historia la escribe el usuario).

### 8.18 La cueva, tandas 2 y 3: macetas con lámparas y montacargas que vende (16/12)

Decisiones del usuario (16/12): la raza se elige por grupo; la meta de abajo es abrir los niveles 2 y 3; las compras van en un tablero eléctrico abajo; las tandas 2 y 3 van juntas.

**Las macetas** (`Macetas.cs`, lógica pura con tests):
- Hay 15 macetas en 3 grupos de 5. Cada grupo tiene su lámpara; sin lámpara, abajo no crece nada.
- La lámpara tiene 3 niveles: sodio (rebrote como arriba), LED de cultivo (×2 y +1 cogollo por planta) y sol de bolsillo (×3,5 y +2).
- Cada grupo cultiva una de las razas abiertas, que se elige en el tablero y se puede cambiar. Al cambiarla, la planta arranca de cero. La primera lámpara pone la mejor raza abierta.
- Los grupos se prenden en orden.
- La luz se ve: sodio naranja, LED lila y sol blanco cálido, cada una con su intensidad y alcance. Las bombitas brillan y las palancas del tablero se levantan cuando su grupo tiene lámpara.

**El tablero** (`cueva.py`: caja verde con la puerta abierta, 3 palancas, pilotos y fusibles; al lado de la parada):
- Se abre con E y usa el menú crema del mostrador en modo «Tablero», sin pestañas.
- Tiene dos secciones. «Lámparas»: por grupo, los pips del nivel, las 6 razas como fichas (las cerradas, apagadas) y la compra. «Montacargas»: la capacidad de la jaula y «Abrir el nivel 2» (se ve, pero dice «Próxima tanda»).
- Cuando exista el NPC, el tablero pasa a ser su tienda.

**El montacargas como tolva**:
- Abajo se cosecha con la aspiradora como arriba y se tira a la jaula. Los cogollos entran a la carga (`Carga`) y en la jaula se apilan ladrillos.
- R junto a la jaula la manda arriba sola (no con vos arriba). Llega, vende, avisa «El montacargas vendió n cogollos arriba: +$v» y vuelve.
- Capacidad 40 → 120 → 300 → 800 cogollos por viaje.

**Precios (provisorios, sin pasar por el sim)**:
- Lámparas: grupo 1 $60.000 / $400.000 / $2.000.000; grupo 2 $120.000 / $700.000 / $3.000.000; grupo 3 $240.000 / $1.100.000 / $4.500.000.
- Jaula: $150.000 / $600.000 / $2.000.000.
- Niveles 2 y 3: $12.000.000 y $40.000.000 (todavía no se pueden comprar).

**Arreglos de paso**: el globo del Gordo ya no queda colgado al bajar; el botón de precio se ensancha para los millones; en el modo tablero no aparece la tecla Tab.

**Pruebas**: `MacetasTests.cs` (13 tests); en total, 441/441. La ruta de capturas es `-autoshot-macetas` (`Capturas/macetas`, 16 tomas, resumen en `resumen.png`). Dio:
- primera lámpara: raza 5 y 5 plantas activas; con las tres, 15;
- aspiró 25 cogollos, tiró 55 a la jaula ($31.888), la mandó, cobró $31.888 y la jaula volvió.

El exe está en `Build/Macetas2`. El primero (`Build/Macetas`) tenía un bug: la casa del brujo está a -40 m y por altura contaba como cueva, así que la E no te sacaba de la casa. `Cueva.Dentro` ahora excluye la casa (test `La_casa_del_brujo_no_cuenta_como_cueva`, 442 tests).

**Lo que sigue en la cueva**: 4 humedad, moho y ventiladores · 5 casa, cama y NPC (la historia la escribe el usuario) · construir los niveles 2 y 3.

### 8.19 La cueva, tanda 4: humedad, moho y ventilación (16/12)

Decisiones del usuario (16/12, las tres recomendadas):
- El moho no mata: parte de los cogollos sale con moho y vale la mitad.
- Se combate con un ventilador por grupo, que después se mejora a extractor.
- Los cogollos con moho se venden igual, a la mitad.

**La humedad** (`Humedad.cs`, lógica pura con tests):
- Cada grupo tiene su medidor (`GameState.humedad`). Sube mientras el grupo tiene lámpara y raza, y seca según la ventilación.
- El medidor tiende a un equilibrio = sube[lámpara] / seca[ventilación]. Se calcula con la fórmula exacta, así un paso de 200 s da lo mismo que 400 de 0,5 s (pensado para la cama de la tanda 5). Corre aunque estés arriba.
- Valores: sube 0,004 / 0,006 / 0,009 por segundo (sodio / LED / sol); seca 0,005 / 0,012 / 0,03 (sin nada / ventilador / extractor).
- Cada lámpara nueva pide mejor ventilación:
  - sodio sin nada tiende al 80 % y pasa el umbral recién a los ~4½ min;
  - con ventilador, el sodio queda en 33 % y el LED en 50 %, pero el sol en 75 %;
  - con extractor, el sol queda en 30 %.
- Umbral: 60 %. Pasado el umbral, cada cogollo que madura sale con moho con probabilidad 0,6 × (h − 0,6) / 0,4, hasta 6 de cada 10. La planta madura sin cosechar se sigue mohoseando de a uno (con el medidor lleno, en unos 40 s).
- El cogollo dorado nunca sale con moho.
- Al comprar una lámpara que deja el grupo pasado del umbral, un aviso dice que ventiles.

**El moho en el juego**:
- En la planta, el cogollo con moho se ve gris ceniza (material `M_BudMoho`) y larga esporas que suben lento (`Fx.Espora`).
- Al cosecharlo sale una nube de esporas. La primera vez, un aviso explica que vale la mitad y que en el tablero hay ventiladores.
- En el tanque los cogollos con moho se cuentan aparte, como los dorados (`GameState.moho`, `Humedad.Acotar`). En cada tiro salen al azar y valen ×0,5.
- Un paquete con más de la mitad mohosa se ve gris. La jaula y la tolva pagan con `Humedad.Valor`.

**La ventilación** (`ventilacion.py` → `Ventilacion.fbx`):
- Ventilador de pie verde agua con jaula de alambre, y extractor galvanizado en un caballete amarillo con caño corrugado que sube a la roca. Las aspas son piezas sueltas y giran sobre el eje que da el empty de frente.
- `CuevaVista.ArmarVentilacion` lo ubica al arrancar, al costado de su grupo. Prueba 24 direcciones con rayos y elige la que tiene aire alrededor sin quedar en el medio del paso. Lo gira para que sople a las macetas y le pone un choque.
- Se prende el modelo que compraste y las aspas arrancan y frenan de a poco.

**El HUD**:
- En la cueva, una píldora «Humedad» en la columna izquierda, con un renglón por grupo prendido: barra con la raya del umbral y porcentaje. Pasado el umbral la barra se pone gris moho y dice «moho».
- En el tablero hay una sección nueva, «Ventilación»: una tarjeta por grupo con el efecto («la humedad va a 80 % → 33 %»), el medidor y la compra. El Gordo del tablero avisa qué grupo está pasado.

**Precios (provisorios)**: ventilador / extractor: grupo 1 $90.000 / $600.000; grupo 2 $160.000 / $950.000; grupo 3 $300.000 / $1.500.000.

**Pruebas**: `HumedadTests.cs` (18 tests); en total, 460/460. La ruta de capturas es `-autoshot-humedad` (`Capturas/humedad`, 9 tomas, resumen en `resumen.png`). Dio:
- humedad 42 / 78 / 97 %, con 28 a 30 cogollos con moho en las plantas;
- con ventilación 1 / 1 / 2, los equilibrios quedan en 0,33 / 0,50 / 0,30;
- del grupo del sol se aspiraron 30 cogollos, entre 17 y 20 con moho; se tiraron los 30 a la jaula.

El exe está en `Build/Humedad`.

**Lo que sigue en la cueva**: 5 casa, cama y NPC (la historia la escribe el usuario) · construir los niveles 2 y 3 · pasar los precios de abajo por el sim.

### 8.20 La cueva, tanda 5: el rancho, la cama y los pedidos del pizarrón (16/12)

Decisiones del usuario (16/12, las tres recomendadas):
- Casa y cama ya, NPC después. Los pedidos van en un pizarrón del rancho, que después pasa a ser el mostrador del NPC.
- Dormir pasa una noche fija (5 min de juego de una vez), con fundido a negro.
- Los pedidos vencen por noches dormidas, no por minutos.

**El rancho** (`rancho.py` → `Rancho.fbx`):
- Un rancho de tablas gastadas, con algunas tablas pintadas y techo de chapa (una chapa oxidada, con una cubierta y ladrillos encima).
- Adentro: catre de hierro con frazada a rayas, mesa con mate, termo, radio y vela, estante, cajón, banqueta y felpudo, y una bombita colgada.
- Afuera: el pizarrón verde a la derecha de la puerta, y un farol colgado del alero que lo alumbra y deja ver el rancho desde la galería.
- `cueva.py` busca el lugar con rayos: un rincón con lugar para el rancho, lejos de las macetas y de la sala del montacargas. Se ensanchó el rincón y se sacaron los cajones viejos. Quedó al fondo, mirando a la galería.
- La "Casa" del juego ya era la del brujo, así que en el código esta se llama Rancho (`Rancho`, `RanchoVista`, `HudRancho`).

**Los pedidos** (`Rancho.cs`, lógica pura con tests):
- El pizarrón se abre cuando hay un grupo de macetas prendido. El primer pedido llega solo, con aviso y campanita. Los demás llegan a la mañana: uno por vez.
- Pide una raza de las que tenés prendidas abajo (no repite la anterior si hay otra). Cantidad: lo que dan 2 cosechas de un grupo con la mejor lámpara que tengas, redondeado a 5, mínimo 10.
- Cuenta cada cogollo de esa raza que tirás a la jaula, sin moho (los cogollos con moho no cuentan). Se ve en la píldora «Pedido» del HUD, en el pizarrón y en el cartel frente al pizarrón.
- Al completarlo paga aparte de la jaula 1,5 × la cantidad × el valor del cogollo de esa raza (provisorio).
- Plazo de 2 noches. Si vence, se borra sin multa y a la mañana hay otro.

**La cama**:
- Parado al lado de la cama, E: «Dormir hasta mañana». Fundido a negro con «Pasa la noche en el rancho», y a la mañana aparecés en la puerta mirando a la galería.
- La noche son 300 s de juego en pasos de 1 s (`PlantField.Adelantar`): las plantas de arriba y de abajo crecen y la humedad sube con sus reglas. Si te dormís con lámparas fuertes sin ventilar, a la mañana hay moho.
- Guarda la partida. Un aviso cuenta qué maduró y cuánto moho hay. Los peones, las cotorras y la deuda de arriba no avanzan con la noche.

**Pruebas**: `RanchoTests.cs` (15 tests); en total, 475/475. La ruta de capturas es `-autoshot-rancho` (`Capturas/rancho`, 9 tomas, resumen en `resumen.png`). Dio:
- primer pedido «50 de Volver al Mono», con premio $43.484;
- cada vuelta de aspirar y tirar suma 4, y la última completa el pedido;
- la primera noche maduraron 6 macetas, con 25 cogollos con moho, y trajo un pedido nuevo;
- dos noches después ese pedido venció y llegó otro.

El exe está en `Build/Rancho`.

**Lo que sigue en la cueva**: el NPC (cuando el usuario escriba su historia; el pizarrón ya está donde iría su mostrador) · construir los niveles 2 y 3 · pasar los precios de abajo y el premio de los pedidos por el sim.

### 8.21 Arreglo del agarre: cogollos que quedaban en el piso (23/12)

Lo que reportó el usuario: con el corte justo, y en general, el agarre flaqueaba y quedaban cogollos en el piso, con la aspiradora y con las otras herramientas.

**Lo que medí antes de tocar nada** (`-autoshot-agarre`, Build/Agarre0):
- Aspiradora con corte justo: los 2 cogollos de cada corte al piso, siempre. El corte justo corta al soltar el botón, y la aspiradora solo atraía lo cortado mientras estaba apretado.
- Levantar del pasto: con la mano y las tijeras, nada; con la aspiradora, nada de lo que está a los pies (solo atraía lo que estaba en la mira).
- Además, en el código: lo cortado con la mano o las tijeras que en 3 s no llegaba (trabado contra el club o el mostrador) se caía; a pocos cuadros por segundo un cogollo podía saltar por encima de la boca; y con el tanque lleno, un cogollo del pasto que llegaba a la boca se borraba sin contarse.

**El arreglo** (`Agarre.cs`, lógica pura con tests; aplicado en `Game.cs`):
- Lo que cortás viene siempre a vos, con cualquier herramienta, aunque sueltes el botón o te des vuelta. Si en 2,5 s no llegó, entra igual. No rebota contra el club mientras viene.
- Del pasto: apretando el botón, lo que está a menos de 1,6 m de tus pies viene aunque no lo mires; de más lejos hay que apuntarle, como antes.
- Entra si en el cuadro pasó por la boca, no solo si terminó adentro.
- Con el tanque lleno, lo del pasto no entra ni se borra: queda ahí.

**Después del arreglo** (Build/Agarre): en las 16 pruebas de corte (mano, tijeras, aspiradora y motoaspiradora con rinde, normal y justo, quieto, soltando enseguida y dándose vuelta) entraron al tanque todos los cogollos. Del pasto: a los pies 6 de 6 con las tres herramientas; adelante, 6 de 6 con la aspiradora y 5 de 6 con la mano o las tijeras (el más lejano quedó fuera de su alcance). `AgarreTests.cs` (7 tests); en total, 482/482.

### 8.22 Tres pedidos del 23/12: zona del empleado, dos personas en la casa y manguera más larga

**La zona del empleado.** Pedido: «que le puedas asignar una zona al empleado». El usuario eligió que la zona sean varios corrales.
- En la ficha (Tab, clic en el empleado) el renglón «Zona» tiene «Libre» y un botón por corral abierto. Cada corral se marca y se desmarca por separado; «Libre» los desmarca a todos.
- Con zona, el empleado solo cosecha en sus corrales y elige la planta que más rinde por metro entre esas. Si no hay nada maduro, espera adentro del corral marcado que le queda más cerca.
- La píldora del HUD muestra la foto de cada corral de su zona (más chicas cuando son tres o más).
- La ficha lo dice con nombres: «Fijo en X», o «Su zona: X, Y y Z».
- Se guarda en `GameState.zonaDe` (un bit por corral, 0 = libre). Las partidas con el corral fijo de antes (`corralDe`) pasan solas a una zona de ese corral.
- Código: `Peones.Zona`, `Marcado`, `Alternar`, `Asignar`, `CorralDeEspera`, `ZonaTexto`; `Game.AlternarZona`; `Cuadrilla.Buscar`; ficha y píldoras en `Hud.cs`.

**Dos personas en la casa.** Pedido: «que haya dos personas en la mesa, el Gordo en una y en la otra el primo del Gordo o algo de eso».
- La mesa de los dados es del **primo del Gordo**, el brujo: el mismo cuerpo con túnica y gorro, y colorado, con barba larga (`cosecha-assets/blender/primo.py` → `BarbaBrujo.fbx`; el pelo, las cejas y el bigote toman el mismo color con `M_CasaBarba`).
- La mesa de blackjack es del **Gordo**, tal cual atiende el mostrador (es lo que dice el paño). Está siempre parado detrás de la mesa: ya no hay fundido para cambiarlo de lugar al sentarte.
- Habla uno solo, el del lado de la sala en el que estás (`Casa.Habla`, `Casa.LadoBJ`, con 0,4 m de margen para que la frase no se corte al cruzar el arco). La primera vez que cruzás el arco el Gordo te recibe.
- Frases nuevas, provisorias hasta que el usuario escriba las suyas: `bj_entra` y `bj_quieto` del Gordo, y dos más en `brujo_quieto` donde cada uno habla del otro.
- Código: `Puesto` y `Casa.Atiende` en `Casa.cs`; `Gordo.puesto`; `CasaVista.gordo` y `Quien`; `SceneBuilder.GordoDeCasa` y `Colgar`.

**La manguera.** Pedido: «que el efecto de la manguera se quede activo por un rato, como 1 min o más».
- Lo mojado dura **90 s** (eran 20). El mostrador lo dice con `Riego.DuraTexto` («1 min y medio»).
- `sim/economia.py` sigue con los números de antes para la manguera (rebrote ×0,8 por el 4 % del tiempo): la economía está esperando la opinión del usuario.

**Revisado en el exe (24/12).** Capturas en `Capturas/zona_casa` (`-autoshot-bj`: `dos_0_los_dos`, `dos_1_primo`, `dos_2_gordo_recibe`) y `Capturas/zona_peones` (`-autoshot-peones`: `pe_11b` y `pe_11c`).
- El globo y el subtítulo llevan el nombre del que habla (`Casa.Nombre`): «Gordo» o «El primo». El nombre del primo es provisorio.
- Los textos de la zona cierran con punto.
- El build con todo esto es `Build/Tutorial` (el de `Build/Zona` es de antes de estos dos retoques). Suite: 506/506.
- Falta: que el usuario opine de los tres pedidos.

### 8.23 Los primeros pasos: un tutorial que se saltea (24/12, hecho; falta opinión)
Pedido del usuario: «Tutorial que se pueda skipear».
- **Qué es:** una tarjeta de papel en la columna izquierda del HUD, debajo de la cuota. Dice por cuál paso va («Paso 2 de 6»), qué hay que hacer, la tecla dibujada con una línea de ayuda y, si el paso es de juntar plata, «Te faltan $13».
- **Los seis pasos**, cada uno se cumple jugando:
  1. Arrancá cogollos (clic izquierdo).
  2. Tiralos a la tolva (clic derecho).
  3. Comprá en el mostrador (E).
  4. Comprá las tijeras.
  5. Pagá la primera cuota.
  6. Arreglá la aspiradora.
- **Saltear:** la T, que está siempre dibujada al pie de la tarjeta. Avisa «Salteaste los primeros pasos. Se prenden de nuevo en Opciones.»
- **Volver a verlo:** Opciones › Juego › «Primeros pasos». Vuelve en el paso que toca. Con los seis hechos, la fila dice «Ya hiciste todos los pasos».
- **Al terminar:** la tarjeta se va con el aviso «Ya sabés lo básico. Lo demás se descubre jugando.»
- **Cómo sabe por cuál va:** el paso se lee de la partida (`Tutorial.Paso`), así una partida avanzada de antes no ve la tarjeta y una a medio camino arranca donde le toca. Lo único que se guarda es el salteo (`GameState.tutoFuera`). «Empezar de cero» lo muestra de nuevo.
- El guion sale de «Los primeros diez minutos» del doc de diseño, puesto al día con la deuda y el banco de la aspiradora. Los textos son de trabajo.
- Código: `Runtime/Tutorial.cs` (lógica pura), `Runtime/HudTutorial.cs` (la tarjeta), `Game.SaltearTutorial` y `SetTutorial`, fila en `Hud.BuildOpciones`, estilos `.tuto*` en `Hud.uss`. Tests: `TutorialTests.cs` (10). Suite: 506/506.
- Build en `Build/Tutorial`, capturas en `Capturas/tutorial` (`-autoshot-tutorial`).

### 8.24 Dados de verdad en la mesa del brujo (24/12, hecho; falta opinión)
Pedido del usuario (15/12): «dados de verdad para el brujo: un d20 con las 20 caras numeradas, tirado con física y visto de arriba».
- **Física de verdad.** Los tres d20 (los dos tuyos y el del brujo) son cuerpos rígidos que caen, rebotan en el paño y en los bordes, y chocan entre ellos. El número ya no se sortea antes: sale la cara que queda arriba cuando el dado se apoya.
- **La tirada.** Al apretar, los dados de la tirada anterior se levantan de la bandeja. A los 0,28 s salen los tuyos desde tu borde hacia el brujo y 0,25 s después sale el de él, de enfrente. En 60 tiradas de prueba tardan 1,6 s en promedio y 2,3 s la más larga.
- **Visto de arriba.** La cámara sube sola sobre la bandeja mientras ruedan, se queda 1,6 s con el resultado y vuelve a la vista sentada, donde el brujo comenta. Con **Tab** se queda arriba («quedarte arriba» / «vista sentada» en el pie del panel), igual que en el blackjack.
- **Las caras numeradas se leen.** Los números del modelo estaban espejados desde el 14/12 y en el juego se veía solo el canto. `casa.py` ahora los apoya con un giro (`right = up × n`) y un 30 % más grandes. `casa.py -- d20` exporta solo `D20.fbx`; el anterior quedó en `cosecha-assets/backup/D20_espejado.fbx`.
- **Parejo.** En 1.500 dados simulados cada cara sale entre 58 y 93 veces (se esperan 75); chi² de 16 con 19 grados de libertad. Las chances de `Brujo.cs` siguen valiendo.
- **Casos raros.** Un dado montado sobre un canto, contra el borde o arriba de otro recibe un golpecito (hasta tres). Si a los 6 s sigue sin apoyarse, gira lo que le falta hasta apoyar la cara que ya tiene arriba. En las 1.560 tiradas de los tests no hizo falta ninguna vez.
- **Cómo está armado:**
  - `Runtime/DadoFisico.cs`: `DadoFisico` (pura: la cara de arriba, si está apoyado, la malla de choque sacada de las 20 caras) y `BandejaDados` (el cajón invisible sobre el paño con piso, cuatro paredes y tapa, y los dados con `Rigidbody`).
  - Los dados y el cajón van en la capa 2 y solo chocan entre ellos (`excludeLayers`): la mesa y lo demás de la sala no los tocan.
  - Mientras ruedan, `Physics.bounceThreshold` baja de 2 a 0,6 m/s para que reboten; al terminar vuelve a su valor. Con menos de 0,2 el dado apoyado queda dando saltitos y no se duerme.
  - `CasaVista` arma la bandeja con los empties `CaraNN` del FBX y la avanza en `FixedUpdate`. `Game.BrujoTick` espera a que queden quietos y resuelve con lo que salió. `Game.ArribaTick` maneja la cámara de arriba de las dos mesas.
  - Se fue la animación armada (`Dado` en `Casa.cs`) con sus 3 tests.
- Tests: `DadoFisicoTests.cs` (4) y `BandejaDadosTests.cs` (8, corren la física a mano con `Physics.Simulate`), más uno de la cámara en `CasaTests.cs`. Suite: 516/516.
- Build en `Build/Dados`. Capturas en `Capturas/dados` (`-autoshot-brujo`): `brujo_7_camara_sube`, `brujo_7b_rodando_arriba`, `brujo_8_resultado_arriba`, `brujo_8b_resultado_sentado`, `brujo_8c_arriba_en_el_aire`, `brujo_8f_arriba_numeros`.
- A decidir por el usuario: si la cámara sube sola en cada tirada o solo con Tab, y el ritmo (hoy una tirada entera lleva unos 2 s más los 1,6 s de mirar el resultado).

### 8.25 Personajes rehechos: el Gordo, el primo, los peones y Curri (24/12, hecho; falta opinión)
El punto de «3D y personajes» del pedido del 11/12. Son los mismos personajes, con las mismas piezas y la misma animación; lo que cambia es cómo está hecha la malla.
- **Volúmenes fundidos.** Antes cada personaje era un montón de bolas y tubos apoyados unos contra otros y se veía la junta. Ahora cada pieza es un campo de distancia donde las formas se funden con un radio (la panza con el pecho, el hombro con el brazo, el cachete con la cara) y de ahí sale una sola piel.
- **El Gordo** (`gordo.py`): ojos con blanco, iris, brillo y párpado; cejas y bigote con volumen; orejas con hueco; puño con dedos y nudillos; la mano del mate envuelve la calabaza; la musculosa es una tela de 7 mm sobre la piel, con el borde liso y canto; la cadena cuelga del cuello y la medalla apoya en el pecho; hombros colorados por el sol. 29.600 triángulos (antes 20.400).
- **El primo** usa el mismo modelo, así que cambia con él. La barba (`primo.py`) es nueva: tres mechones gordos en vez de una lengua lisa. El gorro (`casa.py`) calza igual porque el cráneo conserva las medidas de la versión 1.
- **Los peones** (`peones.py`): camisa, cinto y pantalón pintados por zonas sobre una misma forma, sin escalón entre uno y otro; manga arremangada, bombacha metida en la bota, botas con suela; manos con cuatro dedos y pulgar; cara con ojos, cejas, nariz y cachetes colorados; pelo en casquete con patillas; boina, sombrero de paja con cinta y gorra con visera; canasto de mimbre con las vueltas en relieve. 18.800 triángulos el archivo entero, unos 15.000 a la vista (un solo sombrero).
- **Curri**: camiseta sin mangas con ribete en el escote y las sisas, short con elástico, dobladillo y franja al costado, muñequeras, medias, zapatillas con suela, barba recortada con canto, vincha y el 30 apoyado sobre la tela curva. 17.300 triángulos.
- **El retrato del mostrador** (`UI/Gordo.png`) se rehízo desde la captura nueva, a 512 px (antes 256).
- **Cómo está armado:**
  - `cosecha-assets/blender/_sdf.py`, la caja de herramientas: primitivas (`ellip`, `capsule`, `chain`, `torus`), unión fundida (`U(..., k=)`), mallado por «surface nets» con numpy, proyección de los vértices a la superficie, normales sacadas del gradiente del campo, decimado a un presupuesto de triángulos (`tris=`), sombra de recovecos horneada en el color por vértice (`occlusion`) y recorte exacto de triángulos (`clip`, con canto para la tela).
  - `Figure` y `Part`: un personaje y sus piezas animables. `Part.sdf` malla una forma con un material; `Part.multi` pinta una misma forma por zonas (camisa / pantalón, zapatilla / suela) con cortes seguidos.
  - En las juntas que se mueven (hombro, cadera) las normales y la sombra salen del campo fundido con el vecino (`seam_normals`): en reposo no se ve corte ni sombra de contacto, y la bola del brazo tapa la del cuerpo al girar.
  - Borrador rápido con `GORDO_H=2` o `PEON_H=2` (no exporta). Cada script tarda alrededor de medio minuto.
  - En Unity no cambió código: mismos nombres de piezas, pivotes y materiales. Solo se sumó `M_EyeWhite` a `MaterialLibrary.cs`.
- Las versiones anteriores quedaron en `cosecha-assets/backup` (`Gordo_v1.fbx`, `BarbaBrujo_v1.fbx`, `Peon_v1.fbx`, `Curri_v1.fbx`, `Gordo_retrato_v1.png`) y los scripts en `gordo_v1.py`, `primo_v1.py` y `peones_v1.py`.
- Lámina de antes y después: `cosecha-assets/previews/antes_despues_personajes.png`.
- Build en `Build/Personajes`. Capturas del juego en `Capturas/gordo2` (mostrador, casa, menús) y `Capturas/personajes` (`-autoshot-peones`, `-autoshot-remates`). Suite: 516/516.

### 8.26 El plantel con cara propia: cada empleado se parece a su deportista (24/12, hecho; falta opinión)
Pedido del usuario después de ver los personajes nuevos: «los otros players también tienen que ser como ellos en serio, y es Leo Pepsi». Hasta acá solo Curri tenía modelo propio; los otros seis eran el mismo peón teñido.
- **Leo Pepsi** es el nombre del segundo empleado (antes Lionel Pesci), en el plantel, en el mostrador y en los tests.
- **Seis modelos nuevos**, uno por empleado, hechos con el molde de Curri (`cosecha-assets/blender/plantel.py`, función `hacer_atleta`):
  - **Leo Pepsi** (`Pepsi.fbx`): el más petiso, barba castaña rojiza, camiseta a rayas celestes y blancas con la 10, short negro, medias blancas con vuelta celeste y brazalete de capitán.
  - **Diego Porlán** (`Porlan.fbx`): melena rubia con vincha fina negra, celeste con cuello en V blanco y la 10, short y medias negras, botines amarillos.
  - **Edinson Canabbani** (`Canabbani.fbx`): melena negra hasta los hombros con vincha blanca, barba de dos días, celeste con la 21.
  - **Lebrote James** (`Lebrote.fbx`): el más alto y ancho, barba larga, entradas y vincha violeta, musculosa dorada con ribete violeta y la 23, muñequera.
  - **Usain Bong** (`Bong.fbx`): alto y flaco, rapado, musculosa amarilla con ribete verde, calza verde, dorsal blanco con el nombre y clavos dorados.
  - **Novak Porrovic** (`Porrovic.fbx`): chomba blanca con cuello azul, short blanco con franja, muñequeras y la raqueta modelada (marco, cuello en V, encordado y cuerdas), que antes se armaba con cilindros.
- Todos llevan el nombre en la espalda arriba del número, sonríen (los dientes siguen la curva de la boca) y cargan el mismo canasto de mimbre. Cada uno tiene su altura: Pepsi 0,90 de la de Curri y Lebrote 1,09. Entre 18.100 y 20.800 triángulos cada uno.
- **El molde** recibe los rasgos sueltos: ancho, grosor de brazos y piernas, cintura, mangas o sisas, escote redondo o en V, cuello de chomba, rayas, dorsal, peinado (corto con línea de pelo propia, con jopo, o melena con mechones), barba, vincha, medias con vuelta, botines o zapatillas, número, nombre y brazalete.
- **Color.** Blender guarda el color del material en lineal y Unity lo lee como sRGB: en el juego el celeste salía azul fuerte y la piel más oscura. `plantel.py` exporta los materiales de estos seis con el valor sRGB, así se ven como en la lámina. Curri y el peón genérico siguen exportándose como antes.
- **En Unity:**
  - `Aspecto.Modelo` dice qué FBX usa cada empleado; `Cuadrilla.modelos` tiene un prefab por empleado y `Cuadrilla.PrefabDe` cae en el peón genérico (`Peon.fbx`) si a alguno le falta el suyo.
  - La raqueta viene en el modelo y se cuelga del brazo derecho.
  - **Retratos en el HUD:** el punto de color de cada empleado ahora es su cara (`UI/Emp_<Modelo>.png`, clase `emp-pic--<Modelo>` en `Hud.uss`), de 36 px en la lista y 72 px en la ficha.
  - `-autoshot-plantel` forma a los siete en el camino y saca la fila, cada uno de cerca y la fila de espaldas (`Peon.Posar`).
- Tests nuevos en `EquipoTests.cs`: Leo Pepsi en el plantel, un modelo distinto por empleado, cada FBX con las piezas que anima la cuadrilla y el canasto, la raqueta en el modelo, el retrato de cada uno y el prefab de repuesto.
- Láminas en `cosecha-assets/previews`: `plantel_fila.png`, `plantel_dorso.png`, `plantel_caras.png` y `retrato_<id>.png`. Borrador rápido con `PLANTEL_H=2`; uno solo con `PLANTEL_SOLO=pepsi`.
- **Estado:** segunda pasada corrida el 24/12 a las 13 h: `Build/Plantel` (Build Succeeded, 217 MB, 0 errores) y `Capturas/plantel` ya tienen el color corregido, la vincha violeta de Lebrote y los retratos en el HUD. Suite: 521/521. Mirado en `pl_0_fila`, `pl_8_espaldas`, `pl_1_Curri` y `pe_10_cuadrilla_curri`: el celeste es celeste, las pieles salen como en la lámina y las caras se leen a 36 px. La misma corrección de color quedó aplicada a Curri y al peón genérico (`peones.py`, `cerrar`; los FBX anteriores están en `cosecha-assets/backup/*_antes_color.fbx`): Curri sale con la piel y el verde más claros, igual que su retrato. El Gordo y el primo siguen exportando el color sin corregir (ver el último punto).
- Lámina para mostrar: `cosecha-assets/previews/plantel_lamina.png` (frente, espalda y retratos).
- **Curri con la ropa de los Warriors (24/12, 13:55; pedido del usuario: «está perfecto, solo le falta la ropa de los Warriors»).** Camiseta y short azul (`#1d428a`), ribetes, franja, suela y el 30 en dorado (`#ffc72c`), sin escudo ni letras; vincha, muñequeras y medias siguen blancas. Cambios: colores `M_Curri*` en `peones.py` (los dientes pasaron al material blanco, porque usaban el del número), `Aspecto` de Curri en `Peones.cs` y el retrato `UI/Emp_Curri.png` (el `retrato_curri` de Blender sobre el azul, a 256 px). `Build/Warriors` es el build vigente (Build Succeeded, 0 errores; 521/521 tests); capturas en `Capturas/warriors`. Lo anterior quedó en `cosecha-assets/backup/Curri_verde.fbx` y `Emp_Curri_verde.png`. La lámina `plantel_lamina.png` ya lo muestra de azul (24/12, 15:30).
- **El Gordo y el primo, probados con el color corregido y vueltos atrás (24/12, 13:20).** Corregido, el Gordo queda pálido, pierde el bronceado de los hombros y el bigote pasa de casi negro a gris pardo; al primo se le aclara la piel. La lámina con la que se aprobaron los personajes (`antes_despues_personajes.png`) está hecha con capturas del juego, o sea con el color sin corregir: ese es el Gordo aprobado. El proyecto quedó con el FBX de antes (captura `gordo_cerca` idéntica píxel a píxel, 521/521 tests). La prueba se puede ver en `Build/Color` y en `cosecha-assets/previews/color_gordo_antes_despues.png`, `color_primo_antes_despues.png` y `color_mostrador_antes_despues.png` (izquierda el aprobado, derecha el corregido); capturas en `Capturas/color`. El FBX corregido está en `cosecha-assets/backup/Gordo_color_corregido.fbx` y `gordo.py` lo vuelve a sacar con `GORDO_SRGB=1`. `Build/Plantel` sigue siendo el build vigente.

### 8.27 Retoques del 24/12 a la tarde: los codos de Churri, el «noche, noche», la salida con luz y la banqueta del Gordo (hecho; falta opinión)
El usuario escribió «seguí» sin opinar del plantel, así que se hicieron los retoques que el ROADMAP tenía anotados «para después» y que no dependían de su opinión. En el medio pidió una cosa: **el apellido es Churri**.
- **Chef Churri.** Es el nombre a la vista (plantel, HUD, aviso al contratarlo y tests). Por dentro los archivos y el código siguen diciendo `Curri` (`Curri.fbx`, `EsCurri`, `M_Curri*`, `Emp_Curri.png`).
- **Codos.** El brazo de Churri se parte en el codo (`peones.py`, `hacer_curri`): `BrazoL/R` es del hombro al codo y `AnteL/R` trae el antebrazo, la mano y la muñequera, con el origen en el codo. Las dos mitades comparten la bola del codo y las normales salen del brazo entero, así que en reposo se ve un solo brazo. 18.300 triángulos.
- **Párpados.** Una pieza nueva, `Parpados`: un párpado sobre cada ojo con la línea de las pestañas. Unity la cuelga de la cabeza y la prende solo mientras duerme.
- **El «noche, noche».** Las dos palmas juntas contra el cachete izquierdo, la cabeza apoyada encima y los ojos cerrados, de espaldas a la tolva. El brazo derecho cruza el pecho y el izquierdo cierra por afuera.
  - Cuándo: desde la mitad de la cancha, siempre; de más cerca, una de cada cinco (es una de las cinco frases). Si erra, festeja con los brazos en V como antes. La frase se elige al soltar la pelota, porque decide la pose (`Peones.FestejoCurri`, `Peones.Duerme`).
  - Los ángulos están en `Peones.PoseNoche` y se probaron con renders antes de llevarlos a Unity: `peones.py` con `PEON_POSE=noche` hace la misma cuenta que `Cuadrilla.Aplicar` y saca `previews/curri_pose_*.png` (con `PEON_H=2 PEON_SOLO=curri` tarda segundos).
- **Los codos en el resto.** En reposo quedan apenas doblados, al caminar acompañan el paso, al cosechar se doblan, y el tiro sube con el codo cargado y lo estira al soltar.
- **En Unity:**
  - `Peones.Pose` (brazo adelante, al costado, giro sobre su eje, codo y cabeza) con `Pose.Lerp`, y `Peones.Giro`.
  - `Peon.Aplicar(pose)` pone brazos, antebrazos y cabeza; `Animar` suaviza la pose entera y la aplica. Los modelos sin antebrazo ignoran el codo y el giro.
  - `Cuadrilla.Codos` nombra las piezas que trae solo Churri. `Peon.Durmiendo` dice si está en la pose; `Peon.FestejoFijo` es para las capturas.
- **La salida de la casa** tiene un aplique con vela a la izquierda de la puerta (`casa.py`, `rincones`) y su luz (`Luz_Salida` en `SceneBuilder`): antes las otras luces le pegaban de costado y la puerta quedaba casi negra. La casa pasa a 7 luces y 7 llamas.
- **La banqueta del Gordo** en la mesa de blackjack (`casa.py`, `ala_bj`): ancha, con almohadón verde, cuatro patas y aro de metal. De costado y de atrás se lo ve sentado.
- **Tests nuevos** (527/527):
  - `PeonesTests`: desde la mitad de la cancha siempre duerme; de cerca, una de cada cinco.
  - `EquipoTests`: Churri trae codos y párpados y arranca con los ojos abiertos; en la pose las dos manos quedan juntas, contra la cara, del lado donde cae la cabeza y arriba de los hombros (medido sobre el FBX); al que no tiene codos la pose no lo rompe.
  - `CasaTests`: la salida tiene su luz.
- **Build vigente:** `Build/Codos` (Build Succeeded, 217 MB, 0 errores). Capturas en `Capturas/codos`: `pe_7_curri_noche_noche`, `pe_7b_curri_noche_noche_de_cerca`, `brujo_11_salida`. El registro de las capturas dice «Curri durmiendo True».
- **Láminas** en `cosecha-assets/previews`: `curri_noche_noche_lamina.png` (Blender de cerca y de costado, y el juego), `casa_retoques_lamina.png` (la salida antes y después, y el Gordo en su banqueta), `casa_crupier.png` y `casa_salida.png` (las saca `casa.py -- render`).
- **Vuelta atrás:** `cosecha-assets/backup/Curri_warriors_sin_codos.fbx`, `peones_antes_codos.py`, `Casa_antes_retoques.fbx`, `casa_antes_retoques.py` y `plantel_lamina_curri_verde.png`.
- **Para después:** los otros seis del plantel siguen con el brazo rígido (el molde de `plantel.py` es aparte); el gorro del primo tapa un poco las orejas.
- **Revisión del código de la tanda (24/12, 17:30).** Se revisaron `Peones.cs`, `Cuadrilla.cs`, las capturas de peones de `AutoShot.cs` y los tres tests. El festejo, los codos y los párpados quedaron como estaban. Tres arreglos:
  - **El brinco de la valla termina siempre.** Un peón que dejaba de caminar en medio del brinco (le sacaban la planta, o se le cumplían los 2,5 s yendo a esperar a su corral) quedaba congelado en el aire hasta volver a caminar. Ahora cae donde está (`Peon.Brincar`; la altura es `Peones.Brinco`, con su test). Venía de §8.22. Verificado con tests y con las capturas de peones; el caso justo del congelado no se buscó en el juego.
  - **Sin antebrazo no hay giro del brazo sobre su eje**: `Peon.Aplicar` ahora hace lo que decía el comentario (test en `EquipoTests`).
  - Limpieza: dos campos sin uso en `Peon` y `Errado`/`Erra` de vuelta junto a los festejos.
  - 528/528 tests. **Build vigente: `Build/Brinco`** (Build Succeeded, 217 MB, 0 errores); capturas en `Capturas/brinco`, el registro dice «Curri durmiendo True». Las de la casa siguen siendo las de `Capturas/codos`.

### 8.28 Comentarios del 24/12 a la tarde: prueba del hermano del usuario (hecho; falta opinión)
El usuario aprobó todo lo del 24/12 («todo lo de hoy la verdad que es un éxito»; «me encantó este nuevo tipo de animación», por los codos y el «noche, noche»). Su hermano está probando el juego y mandó comentarios. Pedidos, en el orden en que se hacen:
1. **Panel de admin para testear** (pedido del usuario): avanzar el nivel, desbloquear tal cosa, desbloquear tal otra.
2. **Los pistachos que erran Churri y Pepsi no se meten abajo del mostrador.**
3. **Lo que tirás a la tolva no pasa el borde** (o se agranda la barrera).
4. **Dorados:** algo que suba la probabilidad, como un fertilizante; y uno **multicolor que vale ×20**, muy raro.
5. **Auto gomera.**
6. **La deuda más presente:** un reloj para la cuota, o que pase algo si tardás mucho en pagarla.
7. **Otro nombre para «Volver al Mono»** («es medio raro»).

Para más adelante (idea del usuario, sin fecha): **elegir y armar tu personaje** («medio rastafari, en ese sentido») y **tercera persona**.

Los siete están hechos (24/12, noche). Build vigente: `Build/Torreta3` (revisión del 24/12 a las 21 h, §8.30, y limpieza, §8.31; el punto 3 se rehízo a las 18:45 y la gomera automática tiene modelo propio desde las 20:00, ver abajo y §8.29). 583 tests.

Confirmado por el usuario (24/12, 18:30): el nombre queda **«Mono con Navaja»**.

- **1 · Panel de admin (F1).** `Admin.cs` (lógica) + `HudAdmin.cs` (panel crema) + bloque admin en `Game.cs`. Se abre y se cierra con **F1** en cualquier momento del juego. Secciones: Plata (+$100 a +$100.000), Avance (pagar la cuota o saldar todo, reloj de la cuota a 1:05 o vencida, abrir el próximo corral, llenar los corrales, venta por mayor, casa del Gordo, desbloquear todo), En el momento (madurar todo, llamar a las cotorras, plantas doradas o multicolores, llenar el tanque, hallazgos), Herramientas, Mejoras, Aspersores y La cueva. Cada compra del panel pasa por la compra de verdad sin cobrar, así que salen los mismos carteles y cambios que jugando.
- **2 · Errados.** El punto donde cae un tiro errado se elige en pasto libre (`Peones.Errada` gira alrededor del aro hasta salir del club y del mostrador) y el choque de los cogollos sueltos saca al cogollo por la cara por donde entró (`Bloqueos.Sacar`). Prueba en el juego: 60 errados contra el mostrador y el club, de frente, de costado y en globo; metidos adentro, 0.
- **3 · El borde del mapa.** Lo que pedía el hermano no era el borde de la tolva: era el **muro invisible que achica el mapa**. Los pistachos lo cruzaban y no se podían juntar. La causa: la tolva del fondo está a 22 m del centro y el jugador camina hasta 24,5 m, así que un tiro que se pasa de largo (o un errado de un empleado, que cae hasta a 3,4 m del aro) quedaba del otro lado. Ahora:
  - Los cogollos sueltos **rebotan en el borde** (`Bloqueos.Cerco`, una pared redonda sin techo a 24,1 m del centro, `GroundShape.BudLim`, 40 cm más adentro que el tope del jugador, `GroundShape.PlayLim`). Vuelven con el 45 % de lo que traían hacia afuera y sale un soplido de hojas donde pegan. No vale para lo que viene aspirado a la mano ni para la cueva.
  - Los errados de los empleados apuntan siempre adentro del borde (`Peones.Errada` + `Bloqueos.EnCerco`).
  - Prueba en el juego (`-autoshot-admin`, `Capturas/borde`, `ad_4h` y `ad_4i`): 60 tiros desde la tolva del fondo hacia afuera, rasantes y en globo; rebotaron los 60 y del otro lado del borde quedaron 0. Tests: 7 nuevos en `BloqueosTests.cs`.
  - El embudo de abajo se hizo antes, leyendo mal el pedido; queda porque ayuda a embocar.
- **3b · Embudo de la tolva.** Arriba de la boca de cada tolva hay un embudo invisible de 1,1 m de radio y 2,2 m de alto (`Tiro.Embudo`): lo que tirás vos y pasa por ahí cae adentro. Prueba en el juego: 5 tiros desde 9 m pasando un metro por arriba de la boca, entraron los 5; el de control, 3 m al costado, siguió de largo.
- **4 · Dorados y multicolor.** Mejora nueva en el mostrador, **Abono dorado** (5 niveles, desde $400, ×2,5 por nivel): lleva la chance de un cogollo especial de 2,5 % a 10 %. De cada diez especiales, uno sale **multicolor**: vale ×20 (`Economy.ArcoMult`), va cambiando de color en la planta, en el aire y en el piso, y tiene su cartel al aspirarlo. Sin abono es 1 planta cada 400; con todo el abono, 1 cada 100. Precios provisorios (el abono está fuera del sim).
- **5 · Gomera automática.** Ítem nuevo, $5.000, aparece en el mostrador cuando ya tenés la gomera. Es un poste al borde del camino, entre los corrales de adelante y los del medio, con la gomera en grande arriba. Cuando las cotorras se posan, a los 3,5 s estira y tira: la bandada se va igual que con una pedrada tuya y, cuando además le pega, cae la pluma, que juntás vos. Prueba en el juego: 1 tiro, bandada espantada, 0 plantas comidas, 1 pluma. El modelo de primera pasada (la gomera de la mano agrandada sobre un poste de piezas simples) se cambió por uno propio: §8.29.
- **6 · Plazo de la cuota.** Cada cuota tiene reloj (9, 8, 7, 7, 7, 7, 8 y 10 min de juego; más o menos el doble de lo que tarda el jugador bueno del sim). Se ve en la píldora de la deuda, al lado de «Cuota N de 8»; en el último minuto se pone rojo y el Gordo avisa. Vencida, el Gordo le suma el 10 % de la cuota, y otro 10 % cada 2 minutos, hasta 5 veces. Pagar reinicia todo. Números provisorios; el sim de economía quedó como estaba.
- **7 · Nombre.** «Volver al Mono» pasó a **«Mono con Navaja»** (rótulo regenerado con `cosecha-assets/tools/rotulo_mono.py`; el anterior quedó en `cosecha-assets/backup/`). Elección propia; otras opciones en el mismo tono: «Cerebro de Mono», «Mono Tití», «Neurona Solitaria», «King Kongollo».
- Capturas: `Capturas/comentarios` (`-autoshot-admin`).

### 8.29 Gomera automática: modelo propio y el tiro que erra (24/12, 20 h; hecho, falta opinión)
El usuario dejó elegir qué seguía («lo que vos recomiendes»). Se eligió el único modelo provisorio que quedaba de la tanda del hermano.

- **Modelo** (`cosecha-assets/blender/auto_gomera.py` → `AutoGomera.fbx`, 8.180 triángulos, con el kit de piezas de `club.py`): una torreta casera.
  - **Base:** poste de tronco con pie en cruz y cuatro jabalcones, dos flejes, la copa de chapa donde apoya la rótula, el cajón de piedras con algunas caídas en el pasto y un cartel clavado al poste que dice «Cotorras no» y mira al camino.
  - **Torreta** (gira entera desde la rótula): viga con la horqueta grande adelante, en la madera clara de la gomera de mano para que se lea de lejos; ataduras de goma; el gancho que traba la bolsa cuando está estirada; torno con soga, manija y engranaje; una lata de tomates con piedras de contrapeso; y una cola de veleta pintada del verde del club.
  - **Bolsa** y **Piedra** sueltas, y los vacíos `PuntaI`, `PuntaD`, `BolsaI`, `BolsaD`, `GomeraTip` y `Frente`. Las gomas las sigue dibujando Unity con dos líneas.
  - Trampa del FBX: un vacío colgado de una malla que cuelga de otra malla sale girado. Por eso `BolsaI` y `BolsaD` van como hermanos de la Bolsa y `SceneBuilder.BuildAutoGomera` los cuelga de ella al armar la escena.
- **Unity:** `SceneBuilder.BuildAutoGomera` rehecho. Crea el pivote `Cabeza` en la rótula con +Z hacia donde sale la piedra y le cuelga la torreta; `AutoGomeraVista` no cambió. Lámina en `cosecha-assets/previews/auto_gomera_*.png`; capturas en `Capturas/torreta` (`ad_4j` a `ad_4l` con el campo despejado, `ad_10*` tirando).
- **Bug encontrado y arreglado: el tiro que erra no espantaba.** La bandada se iba solo si la piedra *caía* a menos de 1,8 m de una cotorra. El tiro de la torreta es tendido: la piedra que erra por hasta 70 cm sigue de largo y cae entre 4 y 5,5 m más allá, así que no espantaba y las cotorras seguían comiendo (una corrida de la prueba: 2 tiros, 0 sustos, 5 plantas comidas). Ahora la piedra de la torreta espanta cuando *pasa* a menos de un susto (`AutoGomera.Roza`, `CotorrasVista.RozaAlguna`). La gomera de la mano queda igual: ahí errar es errar.
  - Prueba en el juego: 3 tiros errando por lo máximo, 3 bandadas espantadas, ninguna pedrada (dos corridas iguales). Tests: 2 nuevos en `AutoGomeraTests.cs`.
- **Barrido de tiros** (`-autoshot-admin`, con todo desbloqueado): un tiro simulado desde la torreta a cada una de las 96 plantas. Con ángulo, las 96. Tapadas, 2, las dos por un arco del caño de vacío. Queda así.

### 8.30 Revisión de la tanda del borde y la torreta (24/12, 21 h; hecho)
`/code-review` sobre §8.28 punto 3 y §8.29. Dos hallazgos, los dos arreglados con test primero. Build vigente: `Build/Torreta2`. 589 tests.

- **La torreta ya no le pegaba a ninguna cotorra.** El susto «al pasar» (§8.29) saltaba 1,8 m antes de que la piedra llegara; la bandada pasaba a huir y a las que huyen no se les pega, así que no caía nunca una pluma. Ahora el susto del roce se guarda hasta que la piedra pasa de largo o termina (`AutoGomera.Roce` en `Cotorras.cs`, usado en `CotorrasVista.PiedrasTick`); si antes pega, es una pedrada con pluma. Prueba en el juego: apuntada justo, 3 tiros, 2 pedradas y 2 plumas (la tercera dio en el borde de arriba de la valla); errando por lo máximo, 3 tiros, 3 bandadas espantadas. Tests: 4 nuevos en `AutoGomeraTests.cs`.
- **El rebote en el borde tenía un salto.** Un tiro tuyo no veía el borde en sus primeros 0,22 s: tirando hacia afuera desde cerca del borde volaba hasta 3 m del otro lado y aparecía de golpe en el muro. Ahora `Bloqueos.Cerco` recibe dónde estaba el cogollo: lo que cruza queda contra el borde, y lo que ya estaba afuera (parado contra el tope la boquilla asoma) se da vuelta donde está, sin moverse. Ya no hay ventana de tiempo. Prueba en el juego (`Game.saltoBorde`): 40 tiros pegados al borde hacia afuera, 40 rebotes, corrimiento máximo 0,60 m (un cuadro de avance), 0 del otro lado. Tests: 3 nuevos y 1 cambiado en `BloqueosTests.cs`.
- Capturas y log: `Capturas/torreta2`, `Logs/shots_torreta2.log`.
- `/simplify` se aplicó después: §8.31.

### 8.31 Limpieza de la tanda del borde y la torreta (24/12, 22 h; hecho)
Lo que encontró `/simplify` sobre §8.29 y §8.30. Nada de esto cambia lo que se siente al jugar, salvo la pluma (punto 4).
1. **Una sola bolsa de gomera.** El resorte de la bolsa y el afinado de la goma estaban copiados en la gomera de mano y en la automática. Ahora son `Gomera.Resorte` y `Gomera.Afina` (`Cotorras.cs`), con tests; las usan `ViewModel.GomeraTick` y `AutoGomeraVista.Tick`. En `SceneBuilder` las gomas de las dos salen del mismo `Goma(nombre, padre, ancho)`; el ancho de la de mano es `ViewModel.AnchoGoma` y el de la torreta `AutoGomeraVista.anchoGoma` (0,034, un solo lugar).
2. **Las piedras, más cortas** (`CotorrasVista.PiedrasTick`): `Tirable(ave)` y `Pecho(ave)` en vez del mismo filtro cuatro veces; la distancia a la más cercana se mide una vez por choque y decide el susto (se fue `CercaDeAlguna`); el susto se llama desde un solo lugar. `UltimoChoque` arma su texto recién cuando las capturas lo piden.
3. **Fuera `Game.saltoBorde`**: medía lo mismo que ya cubren los tests de `Bloqueos.Cerco`. El registro de las capturas sigue diciendo rebotes y cuántos quedaron del otro lado.
4. **La pluma cae adentro.** La de una cotorra golpeada en vuelo del otro lado del borde quedaba donde no se llega. `Bloqueos.AlCerco(p, margen)` trae el punto adentro sin tocarle la altura; `SoltarPluma` lo usa con medio metro de margen. Test en `BloqueosTests`.
5. Comentarios al día con `AutoGomera.Roce`.
- **Verificación:** 592/592 tests EditMode. `Build/Torreta3` (Build Succeeded, 218 MB, 0 errores). Capturas de admin sin excepciones (`Capturas/torreta3`, `Logs/shots_torreta3.log`): tolva del fondo 60 tiros, 60 rebotes, 0 del otro lado; pegado al borde 40 tiros, 40 rebotes, 0 del otro lado; torreta apuntada justo 3 tiros, 3 pedradas, 3 plumas; errando por lo máximo 3 tiros, 3 bandadas espantadas.
- **Build vigente: `Build/Torreta3`.**
- **Queda una pregunta para el usuario:** hoy la piedra de la gomera de mano espanta solo si cae a menos de 1,8 m de una cotorra, y como tira tendido casi nunca pasa. La torreta además espanta al pasar cerca. ¿La de mano también, o «errar es errar»?
- **Sin tocar, a propósito:** juntar los tres rebotes (cajas, borde, piso) en uno y los cuatro «adentro del círculo»: mucho movimiento para poco, y unificar los rebotes cambia cómo pican.

### 8.32 Panel de admin: «todo el juego» de un toque (24/12, 23 h; hecho, sin publicar)
El usuario bajó la v0.3, usó el panel para probar todo y notó que faltaban cosas. Causa encontrada: «Desbloquear todo» dejaba la deuda como estaba, así que la cueva seguía con candado, y no abría la casa del Gordo; para tener todo había que tocar cuatro botones en orden, y el botón estaba abajo, fuera de la primera pantalla. Falta que confirme si era eso lo que le faltaba.
- `Admin.TodoElJuego`: salda la deuda, abre la casa y compra todo, arriba y abajo. Test en `AdminTests` (593/593).
- El panel abre con una fila nueva arriba de todo, «Desbloquear todo», con dos botones: «Todo el juego» y «Solo la chacra» (lo de antes, sin tocar la deuda).
- **Build: `Build/AdminTodo`** (Build Succeeded, 218 MB, 0 errores). Capturas en `Capturas/admintodo` (`ad_4m_boton_de_todo`, `ad_5_todo`, `ad_7_todo_la_cueva`); el registro dice deuda saldada, cueva abierta y casa abierta con un solo toque.
- **La v0.3 publicada no lo trae.** Publicarlo (v0.3.1) espera el pedido del usuario.

### 8.33 Panel de admin: lo que «Todo el juego» no alcanzaba (24/12, 22:30; hecho, sin publicar)
Repaso del panel contra todo lo que tiene el juego, mientras se espera qué le faltó al usuario. Cinco cosas no se podían probar desde el panel; ahora sí.
- **Papel de armar** (`Admin.Papel`): el Gordo lo tira recién a los 3 minutos de partida, así que en una partida nueva no se podía fumar. Tarjeta «Papel de armar» en Avance; «Todo el juego» y «Solo la chacra» lo dan.
- **Ritmo de la cuadrilla** (`Admin.RitmoAlMaximo`, `RitmoFalta`): «Todo» contrataba a los siete y los dejaba en ritmo 0 de 5. Ahora los sube al tope; tarjeta «Ritmo de la cuadrilla» en Avance.
- **Encargo del Gordo** (`Admin.Encargo`): «Pedir uno» lo arma ya, con su aviso y su grito. Solo aparece con la deuda en pie (con la deuda saldada el juego apaga los encargos): para probarlos va «Solo la chacra».
- **Pedido del pizarrón** (`Admin.Pedido`): «Escribir uno», sin dormir. Aparece con un grupo de macetas prendido.
- **Humedad de la cueva** (`Admin.Humedecer`, `Humedad.Llenar`): medidor al tope en los grupos prendidos. Con la ventilación al máximo la humedad se queda en 0,30 y el moho (umbral 0,60) no salía nunca; con el botón hay unos 28 s por encima del umbral.
- De paso: las tarjetas «Cogollos especiales» y «Hallazgos» pasan a todo el ancho (el título de Hallazgos se partía en dos renglones).
- En `Game`, los avisos del encargo y del pedido quedaron en `AnunciarEncargo` y `AnunciarPedido`, compartidos con el reloj.
- 6 tests nuevos en `AdminTests`: **599/599**. **Build: `Build/AdminTodo2`** (0 errores). Capturas en `Capturas/admintodo2` (`ad_4n` a `ad_4q2`); sin excepciones en el registro.
- Sigue sin publicar: v0.3.1 espera el pedido del usuario.

### 8.34 El admin también se abre desde la pausa (25/12, 0 h; hecho, sin publicar)
El usuario contó que sin el panel de admin no puede avanzar para probar. Lectura sin confirmar: no llega al panel (en muchas notebooks F1 es una tecla de brillo o de volumen y hace falta Fn). Ahora no depende de la tecla.
- **Atajo «[F1] admin» en la pausa y en el inicio**, abajo a la izquierda, espejo del «[Esc] seguir». Es un botón: se cliquea (`Hud.BuildPause`, `.admin-atajo` en `Hud.uss`).
- **F1 también anda desde la pausa y desde el inicio** (antes solo jugando). La regla quedó en `UiStack.ToggleAdmin`: el admin entra en lugar de la pausa, así al cerrarlo volvés derecho a jugar; con otro menú arriba (mostrador, opciones, cuadrilla, mesas) no hace nada.
- 5 tests nuevos en `UiStackTests`: **604/604**. **Build: `Build/AdminPausa`** (0 errores). Capturas en `Capturas/adminpausa` (`ui_1`, `ui_6`, `ui_6d`); el registro dice «admin desde la pausa → admin=True pausa=False» y «Esc en el admin → admin=False pausa=False». El recorrido llama a la misma función que el botón; el clic del mouse en sí no se probó.
- **Publicado el 25/12 como v0.3.1** (pedido del usuario: «dejalo así y subí la versión para probarlo»), con todo lo de §8.32 a §8.34.

### 8.35 El enjambre del 25/12: qué se pidió y cómo se armó
Pedido del usuario (25/12 a la tarde): a la cueva «le falta bastante cosas y bastante entretenimiento»; recolectar más masivo, corrales más grandes y la cueva mucho más grande, «más como el juego de las zanahorias» (después aclaró: *Quadrillion Carrots*); nivel 2 con un set nuevo de cogollos; hongos abajo para recolectar; y todo lo pendiente de este documento. Meta: poder jugar entero el nivel 1 (la chacra) y el nivel 2 (la cueva).
- Se trabajó con cuatro líneas de código en paralelo, cada una en su worktree y su rama (`swarm/chacra`, `swarm/cueva`, `swarm/hongos`, `swarm/movil`), más agentes de arte en `cosecha-assets`. Reglas, dueños de archivos y contrato de contenido: `cosecha-wt/SWARM.md`.
- La sesión principal integra en `main` tanda por tanda (`git merge --no-ff`; la escena se regenera siempre) y corre la cadena tests → escena → build → capturas.
- Todos los números y los nombres nuevos (razas de cueva, hongos, precios) son **provisorios**: los aprueba el usuario.
- Secciones: chacra §8.36, cueva §8.37, hongos §8.38, vehículos §8.39, integración y publicación §8.40.

### 8.36 La chacra, cosecha masiva (25/12, línea chacra; hecho, falta opinión)
- **Corrales de 8 × 8 = 64 plantas** (384 con los seis abiertos; antes 16 y 96). Cada corral mide 10,9 m, a los lados de un camino de 4 m; el campo llega a z = 37,9 y la tolva del fondo queda en z = 40,1. Las plantas se compran de a un surco (8). Las partidas viejas pasan en proporción, a surcos enteros (`GameState.corralV`).
- **Cosechar de a muchas** (`Economy.Alc*`): tijeras 2, tijera de podar 4, **guadaña** 8 en abanico (nueva), aspiradora 6, boquilla 12, turbina 24 y **ciclón** 40 (nuevo). Medido en el build: de 3,2 plantas por segundo con la tijera de podar a 18 con el ciclón.
- Tanque desde 160, +40 por nivel (×3 con el tanque grande); canasto 60 y carretilla 150. Los empleados cortan un manojo de 4 por parada y su canasto lleva 12. Bandada de cotorras: de 5 a 12.
- `Barrido.cs`: en un corte grande cada planta larga menos objetos y cada uno lleva varios cogollos (tope de 96 objetos nuevos por corte y 300 en el aire), con un «+N» flotante por corte.
- `CampoGpu.cs`: plantas y cogollos de los corrales con instancing de GPU y tres niveles de detalle. `Calidad.cs`: resolución automática entre 70 % y 100 % según los cuadros por segundo.
- **Economía a la escala nueva** (`sim/economia.py`, `ECONOMIA.md` sección del 25/12): cada precio de la v0.3.1 por un factor que crece con el precio (×1 hasta $25, cerca de ×2 en los cientos, ×3 en los miles, ×4 a ×5 arriba). Deuda de $4.000.000 con cuotas nuevas. El simulador da 26,7 min para el jugador bueno y 42,5 a 44,3 para el lento. Guadaña $150, ciclón $100.000.
- Rendimiento medido por la línea (1080p, gráfica integrada): 32 fps promedio con las 384 plantas, contra 34,8 de antes con 96. No llega a 60; lo que pesa son los árboles, las sombras y la oclusión ambiental, no las plantas.
- Modos de captura: `-autoshot-chacra`, `-autoshot-chacra-perf`, `-autoshot-barrido`.
- El alambrado del borde, la pasada de rendimiento y el premio por corral barrido entraron después de la v0.4: ver §8.41. El paisaje sigue pendiente.

### 8.37 La cueva grande, sus razas y sus juegos (25/12, línea cueva; hecho, falta opinión)
- La galería pasó de 15 a **96 macetas**: salón ovalado de 28 × 30 m con seis grupos de 16 alrededor de una columna, tablero de seis palancas, nueve faroles y el rancho en un nicho. 59 a 63 fps con todo prendido.
- **Seis razas propias de la cueva** (`Razas.Total = 12`; `Razas.Count` sigue en 6): Murciélago Insomne, Chicle de Sótano, Menta Glacial, Lava Lámpara, Neón de Kiosco y Oro Negro. Se abren en el tablero en orden; tienen modelo, color de tanque, precio, pedidos en el pizarrón y nota de cata. Al fumar, cada una reutiliza el efecto de la de chacra que le toca en orden. Las partidas viejas migran solas a Murciélago.
- **Lava y Chicle rehechos** (25/12 a la noche): en la primera lámina Chicle parecía un chanchito y Lava un bloque rojo; ahora son cálices apilados como las otras diez, con burbujas de chicle y gota de cera. Lámina: `cosecha-assets/previews/razas_cueva_doce_v2.png`. Los retratos `UI/Raza_lava.png` y `Raza_chicle.png` salen de los cuadros nuevos.
- **Vagoneta**: vía cerrada de 66 m por afuera de los seis grupos. E sube y baja, W acelera, S frena o va atrás. Una vuelta: 10,9 s y 370 cogollos aspirados desde arriba. Gratis y desde el principio.
- **Geodas**: 17 en las paredes; se parten con E al tercer golpe, pagan 20 a 60 cogollos de la mejor raza de cueva, una de cada ocho es dorada (×6), vuelve una cada 150 s y se guardan con la partida.
- Números provisorios: `ValorCueva` 180 · 300 · 500 · 850 · 1.400 · 2.400; rebrote 40 a 60 s; semillas 0 · 400k · 1,5M · 5M · 15M · 45M; jaula 80 · 240 · 600 · 1.600.
- Modos de captura: `-autoshot-galeria`, `-autoshot-razascueva`, `-autoshot-vagoneta`.
- Flojo: sin goteras ni murciélagos; una geoda común pagó unos $589.000 con todo mejorado (puede ser mucho); el tanque quedó en 370 de 360 al aspirar desde la vagoneta; los modos viejos de captura (`cueva`, `macetas`, `humedad`, `rancho`) tienen coordenadas de la galería anterior; falta decorar con el kit de arte (`CuevaKit_*.fbx`).

### 8.38 La galería de hongos (25/12, línea hongos; hecho, falta opinión)
- El montacargas tiene **tres paradas**: campo, macetas (60 m) y hongos (95 m). La tercera se abre en el tablero con «Abrir la galería de hongos» ($12.000.000). E hace el viaje de siempre y H va a la otra parada; si la jaula está en otra parada, E la llama.
- Abajo hay una sala de 41 × 35 m sin lámparas, con hongos gigantes que brillan. Se cultivan **seis especies** que se abren en orden (Champiñón Tímido, Gota Azul, Oreja de Gordo, Sombrero Rojo, Melena de Brujo, Rey del Sótano), hasta 4 canteros de 12 por especie: 288 hongos.
- Se juntan con la **canasta**, clic izquierdo apretado (o F) mientras caminás, y se venden por la jaula con R o subiendo al campo con la canasta. Mejoras: riego (rociador, nebulizador, lluvia fina), canasta (60 a 1.000) y abanico (2,2 a 5,2 m). Hay gigantes (×4, 3 %) y dorados (×20, 0,6 %).
- Tablero con sección «Hongos»; panel de admin con sección «Los hongos», y «Todo el juego» los incluye. 101 fps con los 288 a la vista.
- Números provisorios en `Hongos.cs`: valor 4.000 · 7.000 · 11.000 · 18.000 · 30.000 · 55.000; maduran en 20 a 50 s; canteros de $300.000 a $36.000.000.
- Flojo: con todo comprado rinde unos $471.000/s contra $13.000/s de las macetas (desbalance a revisar con la economía); el crecimiento de cada hongo no se guarda (al cargar está todo maduro); `HongosVista`, `HudHongos` y `Game.Hongos` sin tests, solo capturas.

### 8.39 Bici y cuatriciclo (25/12, línea móvil; hecho, falta opinión)
- `Vehiculos.cs` (lógica pura, 39 tests): la **bici** pide la aspiradora y hace el viaje ×1,7; el **cuatriciclo** pide la bici, viaje ×2,5 y tanque ×1,5. La bici no entra a los corrales ni deja cosechar pedaleando; el cuatri entra por la tranquera y aspira y tira a la tolva sin bajarse. Ninguno salta vallas, baja a la cueva ni entra a la casa.
- Se compran en el mostrador y estacionan al costado del club, con bicicletero. E sube y baja; Espacio toca el timbre o la bocina.
- Precios: salieron en $700 y $25.000 (la escala vieja); al integrar pasaron a **$2.000 y $100.000**, que es lo que recomienda el simulador con la economía nueva.
- Panel de admin: «Bici acá» y «Cuatri acá». Modo de captura: `-autoshot-movil`.
- La tanda 2 (personaje rastafari y vista en tercera persona) entró después de la v0.4: ver §8.42.

### 8.40 Integración y publicación de la v0.4 (25/12, 22 h; publicado a pedido)
Pedido del usuario (25/12, 22 h): «Seguí y subí la última versión para que la pruebe, pásame el link».
- En `main` entraron, con `git merge --no-ff` y la escena regenerada después de cada tanda: chacra tandas 1 a 3, cueva tandas 1 a 3 (vagoneta y geodas incluidas), hongos tandas 1 a 3 y móvil tanda 1 (bici y cuatri). Los conflictos de `Game.cs` y `GameState.cs` se resolvieron con los dos lados.
- Al integrar: bici y cuatri a **$2.000 y $100.000**, y los modelos y retratos nuevos de Lava Lámpara y Chicle de Sótano.
- **776 tests** en verde sobre `main`. Build: `Build/Integra3`. Capturas de `admin`, `galeria`, `razascueva`, `vagoneta` y `hongos` en `Capturas/integra3_*`.
- Publicado como **v0.4** en GitHub (`Cosecha-v0.4-windows.zip`).
- **Fuera de la v0.4**: alambrado del borde, pasada de rendimiento y premio por corral barrido (integrados después, §8.41); tercera persona con el personaje rastafari (móvil, tanda 2); paisaje de la chacra; kit de decoración de la cueva; pasada de HUD; mascota Pistaccio dentro del juego.

### 8.41 Chacra, tanda 4 y corral barrido (25/12, 23 h; integrado en `main`, sin publicar)
- **Alambrado**: 77 postes y tres hilos en el borde de la zona de juego, justo afuera del muro invisible (`SceneBuilder.Chacra.cs`; dos mallas combinadas, sin colisión).
- **Rendimiento**: sombras suaves del sol en calidad media; el relleno chico (flores, matas, piedritas) y los árboles de las sierras no proyectan sombra; oclusión ambiental a media resolución y «profundidad primero» en `Assets/Settings/PC_Renderer.asset` (`m_DepthPrimingMode: 1`). Medido en `Build/Chacra4` a 1920×1080 en la gráfica integrada, con 384 plantas: **47,4 fps de promedio** y 43,5 en el peor lugar (antes de la línea, con 96 plantas: 34,8 y 28,3). Con la resolución automática: 60,1 y 51,3.
- Ojo con «profundidad primero»: el asset es compartido y un shader opaco nuevo sin pasada de profundidad no se vería. Los tres shaders del proyecto la tienen. Se vuelve atrás poniendo esa línea en 0.
- **Corral barrido** (idea tomada de Quadrillion Carrots: limpiar el campo entero tiene premio): si en lo que dura un rebrote dejás un corral sin una planta madura y cortaste vos al menos la mitad, sale el cartel «Corral barrido» y una planta cada 32 rebrota dorada seguro (2 en un corral lleno). Los corrales de menos de 32 plantas no cuentan. Lógica pura en `Barrido.cs` (`SigueRacha`, `Limpio`, `Doradas`, `Suerte`) con 4 tests; la racha la lleva `Game.Chacra.cs`. Provisorio: el simulador de economía no lo cuenta.
- Integración: `git merge --no-ff swarm/chacra` en `main`; los conflictos fueron solo de archivos generados (`Chacra.unity`, `Posproceso.asset`) y la cadena los regeneró. **780 tests** en verde, `Build/Integra4`, capturas en `Capturas/integra4_{chacra,barrido,galeria,vagoneta,hongos}` con 0 excepciones. Revisadas: el alambrado y el cartel se ven, y en la cueva y en la galería de hongos no falta nada con «profundidad primero».
- Quedó anotado por la línea, sin hacer: contador de maduras por corral en el HUD, llamar a la cuadrilla, bonus permanente por corral y el paisaje.

### 8.42 Tercera persona con el rastafari (25/12, 23 h; integrado en `main`, sin publicar)
- **Cambio de vista** con V; queda guardado en Opciones (interruptor «Tercera persona» y la tecla en la lista de controles). Admin: fila «Vista».
- **Cámara** detrás del hombro, orbita con el mouse y choca contra paredes, piso y techo. Arriba de un vehículo se aleja a 4,36 m. Los números están juntos en `Tercera.cs` y son provisorios.
- **Cuerpo**: `Rasta.fbx` (gorro tricolor, rastas, remera con franja, bermuda y ojotas), con `Peon.fbx` teñido de respaldo. Se lo ve parado, caminando, saltando y en la bici y el cuatri, con las manos en los puños y los pies en pedales o estribos. La aspiradora va en la mano; arriba de un vehículo viaja parada en el cajón.
- **Apuntar**: cosechar, aspirar, tirar y la gomera usan la cruz de la cámara. Las manos de primera persona se apagan.
- **Primera persona forzada** dentro de la casa del Gordo y en sus mesas, en el montacargas, fumando y durmiendo: la V avisa por qué y al salir vuelve la tercera sola. En la cueva sí hay tercera.
- Lógica en `Tercera.cs` (34 tests), vista en `CuerpoVista.cs`, modo de captura `-autoshot-tercera`.
- Integración: `git merge --no-ff swarm/movil`; el único conflicto fue la escena generada. **814 tests** en verde, `Build/Integra5`, capturas en `Capturas/integra5_{movil,tercera,chacra,galeria,hongos}` con 0 excepciones. Revisadas: el rastafari se ve bien de frente, cosechando, en el cuatri y en la cueva.
- Flojo: el Gordo no tiene frases para los vehículos (las escribe el usuario); en tercera, la gomera y la manguera no tienen modelo en la mano; recién salido de la casa la cámara queda pegada a la pared (0,78 m) y el cuerpo se oculta hasta alejarse; el braceo con la aspiradora se ve duro; no se probó cargar una partida vieja.

### 8.43 La radio del mostrador (25 y 26/12; en `main`, sin publicar, falta opinión)
Pedido del usuario (25/12, 23 h): «Para la música estaría bueno tener como una radio ahí en el mostrador y que vos puedas ir cambiando el tema […] agregar alguno de reggae por el momento y después yo te voy a pasar el soundtrack oficial».
- **La radio** está sobre la tapa del mostrador, a la izquierda de la balanza, entre el cajón de cogollos y el Gordo (`Radio.Lugar`). Parado enfrente y mirándola: **E pasa al tema siguiente** (o la prende si estaba apagada) y **R la apaga o la prende**. Frente al Gordo la E sigue siendo del mostrador: la radio solo responde a menos de 2,3 m y dentro de un cono de unos 35° (`Radio.Apuntada`). La N sigue cambiando de tema desde cualquier lado.
- **Los temas pasan solos** con fundido cruzado; uno corto se repite hasta completar 150 s al aire (`MusicaLogic.TocaCambiar`, `Cruce`, `MinimoAlAire`). Cada cambio lo anuncia un aviso «Radio: tema · autor (n de 11)». El tema y si quedó apagada se recuerdan entre partidas (`PlayerPrefs`).
- **Cuatro temas de reggae** de Kevin MacLeod (incompetech.com, CC BY 4.0): Montego, Maccary Bay, Gonna Start y Easy Jam, del 08 al 11 en `Assets/Cosecha/Audio/Musica/`. Arranca en Montego. La licencia pide nombrarlo: está en `LICENCIAS.md`, en el `README.md`, en `CREDITOS.txt` (el build lo copia al lado del `.exe`) y en el rótulo del tema. Todo provisorio hasta que llegue el soundtrack oficial: sumar un tema es dejar un `.ogg` numerado en esa carpeta y agregar su nombre en `SceneBuilder.TemasNombre`.
- **El modelo** (`Radio.fbx`, `radio.py`, 5.602 triángulos): portátil crema con frente chocolate, parlante con aro frambuesa, dial, dos perillas, piloto, manija con cinta roja, amarilla y verde, y antena torcida con un bollo de aluminio. `RadioVista.cs`: el parlante late con la música, la antena se hamaca, la aguja y la perilla del dial van a la «emisora» del tema, el piloto se prende y salen notas flotando (`Nota.fbx`, `Nota2.fbx`). Apagada queda quieta y oscura.
- La música sigue sonando en toda la chacra: la radio es el control y el adorno, no una fuente con distancia.
- Lógica pura en `Radio.cs` (10 tests) y `MusicaLogic.cs` (8 tests nuevos); enganche en `Game.Radio.cs` y `HudRadio.cs`; modo de captura `-autoshot-radio`. **832 tests** en verde, `Build/Radio2`, capturas en `Capturas/radio2_radio`.
- Flojo: el «gastado» del plástico casi no se nota de lejos; las notas se ven poligonales de muy cerca; el volumen de la música todavía no tiene control propio en Opciones (lo trae la pasada del HUD).

### 8.44 Cueva, vuelta 2 (26/12, línea cueva; integrado en `main`, sin publicar, falta opinión)
- **Tanda 0, seis bugs de abajo con su test:** el tanque se pasaba del tope desde la vagoneta, el crecimiento de los hongos y la carga de la jaula no se guardaban, la E te subía a la vagoneta desde la galería de hongos, al dormir crecían las plantas y no los hongos, y el punto para apuntar a una planta de la cueva caía 23 m arriba.
- **Tanda 1, las dos galerías vestidas** con el kit de cueva (149 piezas fundidas en 99 mallas): rincón de cristales, desvío viejo con una vagoneta abandonada y la gotera grande arriba; cristales celestes, columnas y raíces del pozo abajo. Piso con manchas de tono y tierra pisada, 10 goteras con sonido y 25 murciélagos en cinco colonias que se largan cuando pasás por debajo o pasa la vagoneta (tarjeta «Murciélagos» en el admin). Los cuadros por segundo no bajaron: 89 contra 90 en macetas, 115 en hongos.
- **Tanda 2, economía de abajo rehecha** con simulador propio (`sim/cueva.py`, explicada en `ECONOMIA_CUEVA.md`). Antes los hongos eran decorado (0 % del ingreso contando el tiempo del jugador). Ahora la ronda es de un minuto y medio entre macetas y hongos: razas de cueva de 3.000 a 9.200, hongos de $60.000 a $220.000 que tardan 84 a 104 s, abajo no cuenta el abono de arriba, las lámparas dan cogollos de más en vez de apurar, y después de dormir hay **5 minutos sin sueño**. El total de compras de abajo pasa de 466 M a 1.177 M; el jugador bueno termina el nivel 2 en 38:37 y el lento en 59:37, sin huecos de más de 3 minutos ahorrando. **Todo provisorio.**
- Al integrar: la cama, recién levantado, ya no ofrece la E: dice «Recién te levantaste. En N minutos te vuelve el sueño.» (`Rancho.PromptCama`, con test).
- Flojo: los murciélagos son planos y lilas (necesitan modelo); la variación del piso de los hongos casi no se ve; el charco de la gotera grande es un disco chato; sonidos sin escuchar; nadie caminó las galerías a mano; los tiempos del simulador son a ojo. Bugs vistos sin arreglar: los paquetes que vuelven al tanque entran enteros, `Hongos.Guardar` suma desde el admin, las macetas no guardan su crecimiento y la jaula puede tragarse un cogollo cortado cerca.

### 8.45 Chacra, vuelta 2 (26/12, línea chacra; integrado en `main`, sin publicar, falta opinión)
- **Tanda 0:** el corral barrido no se premiaba si la última planta la cortaba un empleado; la racha usaba el rebrote sin regar; las partidas viejas conservaban el reloj de la cuota contra los montos nuevos. Los tres con test.
- **Gráficos:** shader `Cosecha/Suelo` (camellones con relieve, pasillos claros, tierra oscura al pie de cada planta), camino con huellas, lomo con pasto ralo y charcos después de regar, pasto en matas con manchas secas, lozanas y de trébol. De fondo, cada uno en su rumbo: molino con tanque australiano, tajamar con juncos y vacas, monte de eucaliptos, un cerro chato y tres anillos de sierras con bruma. El monte del borde quedó raleado en grupos (de 89 árboles a 61): 55,6 fps de promedio contra 54,1 antes, y el peor lugar sube de 49,6 a 52,1.
- **Guadaña y ciclón con modelo propio** (`Herramientas.cs`): en la mano, en el rastafari de la tercera persona y una de cada una en exhibición en el mostrador hasta que las comprás. Modo de captura `-autoshot-herramientas`.
- **Tierra curtida:** barrer el mismo corral lo curte. A los 4, 10, 20, 35 y 55 barridos sube un nivel, +4 % de valor por nivel con tope de +20 % (`GameState.barridos`, con migración).
- **Llamar a la cuadrilla con C:** parado en un corral abierto vienen todos 45 segundos; después hay 90 de espera.
- **Corral 2 a $100** (era $150): el hueco más largo del jugador lento en los primeros diez minutos baja de 206 a 137 segundos.
- Para decidir (`ECONOMIA.md` de la línea): nombre y escala de la tierra curtida, si el llamado queda gratis con tecla y el precio del corral 2. Todo provisorio.
- Flojo: la guadaña en reposo deja el puño fuera de cuadro y en tercera persona queda chica; el ciclón de exhibición está parado sobre su mango; charcos planos; el agua del tajamar casi no se ve desde la zona de juego; una vaca con una raya rara; el llamado se probó llamando al método, no con la tecla; su sonido es prestado. Un crash nativo de Unity en una corrida de rendimiento que no se repitió.
- Pendiente para el HUD: contador de plantas listas por corral, nivel de la tierra en el cartel, indicador del llamado.

### 8.46 Mascota, vuelta 2: Pistaccio en el mundo (26/12, línea móvil; integrado en `main`, sin publicar, falta opinión)
- **Pistaccio vive en el cartel «Vendé acá»**, al lado de la tolva del club: respira, te sigue con la mirada y reacciona (habla, festeja la carga, se asusta con las cotorras, la bocina y el apuro de la cuota, se duerme si no pasás). Tarjeta en el admin y `-autoshot-pistaccio`.
- **Tercera persona:** cámara en dos tramos (ya no se pega con una pared en la espalda), gomera y manguera en la mano, braceo con la aspiradora.
- **Tanda 0:** cuatro bugs de bici, cuatri y tercera persona con su test. Las partidas de la v0.3.1 quedan cubiertas por cinco tests.
- Flojo: los ojos de «contento» quedan lisos de cerca; sonidos sin escuchar; en tercera el cuerpo tapa la horqueta de la gomera; el tiro libre a la tolva de lejos en tercera no está bien probado.
- Pendiente para el HUD: globo de frases sobre Pistaccio y su retrato (`Game.Pista`, `Pistaccio.Estado`). Las caras para la interfaz ya están dibujadas (`cosecha-assets/export/ui/Pistaccio_cara_*.png`).

### 8.47 Pasada de HUD, tandas 1, 2 y 6 (25 y 26/12, línea hud; integrado en `main`, sin publicar, falta opinión)
- **Tanda 1, cimientos de lectura:** letra en seis tamaños con piso de 20 px, tres recetas (ficha, carga, marca), tokens de estado, plata abreviada desde el millón (`Cifras.cs`) y una sola tabla de teclas (`Teclas.cs`).
- **Tanda 2, la columna:** arriba a la izquierda, hasta cinco piezas: plata con los estados al lado, una carga (tanque o canasta) y hasta tres pendientes ordenados por apuro (cuota en cuatro estados, encargo, pedido, moho). La humedad aparece solo si hay un grupo en problemas y la cuadrilla va plegada.
- **Tanda 6, opciones y pausa:** Opciones en cinco pestañas (volúmenes general, música y efectos; sensibilidad e invertir; mantener o alternar para cosechar; pantalla y calidad; campo de visión; tamaño de interfaz 100/115/130 %; siglas por raza; menos movimiento) y pausa con cuota, deuda y tiempo de partida. Modo de captura `-autoshot-hud`.
- Al integrar: **la perilla «Música» ya baja la radio** (`MusicaLogic.Objetivo` la multiplica, con test).
- Sin probar con mouse y teclado de verdad: deslizadores, Tab entre pestañas, sensibilidad, invertir y cosechar alternando; tampoco el modo de pantalla ni la calidad «Nítida».
- Flojo: los avisos de arriba se enciman con la ficha de un empleado abierta y con el globo del Gordo; la plata abreviada redondea para abajo; el admin «Todo pendiente a la vez» vuelve a deber la última cuota.
- Quedan las tandas 3 (tarjeta «Ahora» con Pistaccio, zona única de avisos, subtítulos), 4 (la cosecha que se siente) y 5 (mostrador y tablero: sacar las flechas de las descripciones, nombres largos, teclado). Reasignar teclas, después de la demo.

### 8.48 Integración de la vuelta 2 (26/12; en `main`, sin publicar)
- Cueva, chacra, mascota y hud mergeadas en ese orden; escena regenerada. **1216 tests en verde** y 13 recorridos de captura con 0 excepciones (`Build/Integra6`; `movil` y `pistaccio`, en `Build/Integra7`).
- **Cruces arreglados:** la C («Llamar a la cuadrilla») no estaba en la tabla de teclas, y el test de partidas v0.3.1 esperaba la cuota sin la migración de chacra.
- **Aviso de la cueva:** decía «Las macetas esperan sus lámparas» en cada sesión, aunque ya estuvieran prendidas (`Macetas.AvisoLlegada`, con test).
- **Pistaccio contento:** el párpado tapaba el ojo entero y festejaba sin cara; ahora asoma medio ojo (`ParpadoContento` -115, con test).
- **Enganches:** la perilla «Música» baja la radio, y la cama desvelada tiene su cartel.
- **Mirado en capturas:** la radio y el ciclón de exhibición quedan uno a cada lado del Gordo; la lista de controles entra con sus 19 filas, también con la interfaz al 130 %.
- **Recorrido `movil`:** arrancaba con la plata de los precios viejos, no podía comprar los vehículos y seguía a pie sin avisar. Ahora toma el precio de `Vehiculos` y deja «RECORRIDO ROTO» en el log, que la cadena cuenta.
- **Flojos vistos, para la próxima pasada:** las frases de la cuadrilla se enciman entre sí cuando trabajan juntos; el globo del Gordo tapa la tarjeta de primeros pasos frente a la tolva, y el del primo tapa los avisos en la casa.

### 8.49 Pistaccios en vez de tolvas (26/12; hecho y mirado en capturas, sin publicar, falta opinión)
- **Pedido:** «quizás en vez de la tolva que sean pistaccios donde depositás el cogollo». El usuario dijo «seguí y después publicamos» (26/12).
- **Comer** (`Comilon.cs`, puro, `ComilonTests.cs`): abre la boca cuando llegás cargado (6 m) o le viene algo volando, traga mientras entra, y cuando deja de entrar mastica y festeja según lo que le diste vos. Lo de los empleados y lo que llega por el caño lo mastica sin festejar.
- **Club:** el grande (×2,9) en un cajón, en el lugar de la tolva; se fue el chiquito del cartel. **Fondo:** uno tostado con la hoja seca, dormido hasta que lo despertás con E por los mismos $7.500 (`Tolvas.Costo`; los $2.500 de notas viejas están desactualizados). **Caño:** uno verde chico (×1,5) en una repisa en cada boca. La cueva sigue con el montacargas.
- **No cambia:** precios, alcance del tiro, a dónde van los empleados y el dron, ni la clave guardada (`tolva2`). `TolvaGolpe.cs` se borró.
- Los labios quedan justo en el eje de `HopperMouth` (`Pistaccio.Pies`). El párpado de contento quedó en -132 porque ahora se lo mira de frente (con -140 casi no se le veía el negro del ojo).
- Medido en `Pista1`: 66 cuadros por segundo con él o sin él. Los cogollos entran por la boca; no tapa el cartel «Vendé acá» ni toca la pared.
- Dos frases del Gordo decían «tolva» y se cambió solo esa palabra: que el usuario las revise.

## 9. Rumbo: un mapa más grande, primero en cajas (propuesta del 26/12; el usuario dijo «seguí y después publicamos»: va con las recomendaciones)

Pedido del usuario (26/12, charla de rumbo): «todo está chico y limitado», el cuatriciclo «queda chico y no es muy útil», falta visibilidad en la tienda y que sea «una tienda para cada cosa», más armable («ir armando las cañerías de a poco»), objetivos de levantar X cogollos al estilo de Quadrillion Carrots, ver dónde queda mejor la timba «si se hace un mundo más grande», flojos en animaciones (fumar, manejar) y una repasada de modelado y gráficos del primer nivel con buen balance entre pesado y lindo.

### 9.1 Cómo es hoy, en números
- La zona jugable es un círculo de **34 m de radio** (`GroundShape.PlayR`). Los seis corrales (10,9 m de lado) van de a pares sobre un camino de 38 m; del club al corral más lejano hay unos 45 m.
- A pie (4 m/s con las primeras zapatillas) se cruza todo en unos 11 segundos. El cuatri va a 2,5 veces eso: llega en 4. Por eso no sirve.
- Todo se compra en un solo mostrador, con cuatro pestañas (`Tienda.Pestana`: herramientas, razas, venta, timba).

### 9.2 Qué propongo
1. **Un solo mapa continuo, sin pantallas de carga**, alargado: un camino de unos **240 m** con el pueblo en una punta y la casa de juego en la otra. A pie son 60 segundos de punta a punta, en bici 35 y en cuatri 24: el vehículo pasa a ser la compra que cambia el día.
2. **Parcelas que se compran a lo largo del camino.** Los mismos seis corrales y las mismas seis razas, pero cada uno en su parcela, separadas entre 30 y 40 m, con tranquera cerrada hasta comprarla. La economía no se toca en esta etapa: cambia solo la distancia, y la tolva del fondo, el caño y el dron pasan a valer lo que cuestan.
3. **Un pueblito con locales**, cada uno con su cartel y su mostrador, que abre la pestaña de su rubro: club del Gordo (venta, deuda, encargos), ferretería (herramientas), vivero (razas, plantas, abono), taller (bici, cuatri), riego (manguera, aspersores, caño). La casa de juego (brujo y blackjack) va al fondo del camino. La entrada de la cueva queda donde está respecto del club.
4. **Metas de cogollos** en escalones (1.000, 10.000, 100.000, 1 millón…), en un cartel grande de la plaza y en el HUD. Cuentan lo vendido (`GameState.sold`, ya existe) y **conviven con la deuda**: la deuda apura, las metas abren parcelas y locales.
5. **El cuatri con acoplado**: lleva una carga grande hasta la tolva, para que manejar sea parte del circuito y no un paseo.
6. **Piso de rendimiento:** gráfica integrada a 1080p en calidad «Liviana»; «Nítida» para máquinas mejores. Cada tanda se mide con `-autoshot-chacra-perf`.

Todo en **cajas con cartel** (greybox), sin modelar nada, para jugarlo y decidir tamaños antes de gastar en arte.

### 9.3 Tandas del greybox
- **G1 · el terreno y las parcelas.** La zona jugable deja de ser un círculo (hoy lo asumen 12 archivos: `GroundShape`, `Bloqueos`, `PlayerController`, `Paisaje` y sus constructores) y pasa a un contorno alargado; los corrales salen de una tabla de parcelas en vez de la fórmula de pares (`Corrales.cs`, que usan 24 archivos). Tests de `Corrales`, `Bloqueos` y `GroundShape` rehechos con el mapa nuevo.
- **G2 · el pueblo.** Cinco cajas con cartel y mostrador; cada una abre su pestaña. El mostrador del Gordo se queda con venta y deuda.
- **G3 · metas.** Lógica pura con tests (`Metas.cs`), cartel de la plaza, línea en la columna del HUD y lo que abre cada escalón.
- **G4 · vehículos.** Acoplado del cuatri, velocidades y tanque revisados con el mapa largo, lugares para dejarlos en cada parcela.
- **G5 · medir.** Bot de punta a punta a pie, en bici y en cuatri; simulador con las distancias nuevas (bueno y lento); fps en el peor lugar; un plano de arriba para mirar el tamaño.

**Cómo encarar G1 (leído el 26/12, sin empezar):** el círculo se puede estirar a un estadio (un segmento sobre el camino, con radio) sin reescribir todo: casi todo pasa por `GroundShape.Radio(x, z)`. Falta cambiar los que usan `PlayC` como centro: `Bloqueos.EnCerco`, `AlCerco` y `Cerco`, `PlayerController` (~113), `Game.cs` (~1162 y ~1251), `Game.Movil.cs:120`, el alambrado de `SceneBuilder.Chacra.cs:63`, las grillas de `SceneBuilder.cs:206` y `SceneBuilder.Paisaje.cs:73`, y los hitos polares de `Paisaje.cs`. La idea es una función «punto del eje más cercano» en lugar de `PlayC`.

**G1 en código (26/12, 18 h; 1241 tests en verde, FALTA mirarlo y medirlo):** la zona de juego es una franja de 34 m a cada lado del camino (`GroundShape.Eje` y `Radio`, `Mapa.cs`), el camino va de z = -8 a 222 con un claro al final, y hay una parcela cada 36 m, alternadas. El pistaccio dormido pasó al costado del camino, entre el cuarto corral y el quinto. La torreta se muda al corral que atacan. Para G5: los empleados descargan solo en los dos pistaccios y ahora caminan hasta 50 m por viaje.

**Tamaño aprobado (26/12):** el mapa de 230 m queda («me cierra el tamaño»), con corrales más grandes: 16 × 16 plantas, 21,3 m de lado (números en `ECONOMIA.md`, al final). Medido a 1920×1080 con las 1.536 plantas: 41,0 cuadros por segundo de promedio y 37,3 en el peor lugar (el fondo); con los corrales de 8 × 8 daba 51,5 y 46,7. Lo más caro: sombras 7,0 ms, campo 4,7, vegetación 4,3, vallas 3,2.

**Entradas y carteles de los corrales (26/12, a pedido: «los carteles, las entradas y eso se podrían mejorar»; hecho, sin publicar, falta opinión):** cada raza tiene su entrada, con el nombre en relieve de los dos lados, portón de dos hojas y una bandera redonda que asoma sobre el camino. Al lado, un pizarrón dice el precio, cuál corral va antes o cuántas plantas hay; los cerrados llevan cadena y candado. El hueco pasó de 1,7 a 3,2 m. El portón espera a que se cierre la tarjeta de raza nueva: antes se abría detrás y no se veía. Los nombres claros tienen algo de luz propia (`M_Ent_Letra`) para leerse a contraluz. Rendimiento: 40,6 cuadros por segundo de promedio y 37,0 en el fondo (sin las entradas, 41,0 y 37,3). Código: `Entradas.cs`, `CorralesVista.cs`, `SceneBuilder.Entradas.cs`; modelos: `cosecha-assets/blender/entradas.py`; capturas: `-autoshot-entradas`.

**Arranque sin interfaz (26/12):** una corrida en unas cien arrancó sin HUD, por una carrera interna de UI Toolkit al cargar la escena. `ArranqueUi.cs` inicializa esas clases antes. Es tan raro que no se pudo comprobar que lo resuelva: si vuelve, buscar «type initializer for 'UnityEngine.UIElements.UIDocument'» en el log.

**G2, el pueblo (26/12, 21 h; hecho, sin publicar, falta opinión):** una plaza frente al primer corral, del lado este del camino, con cuatro locales en cajas con cartel (`Pueblo.cs`, `PuebloVista.cs`, `SceneBuilder.Pueblo.cs`). El club se queda con la cuota, la venta por mayor, el tostadero, los empleados y la timba.
- **Qué vende cada uno** (`Tienda.LocalDe` y `Tienda.Vende`; un test comprueba que cada cosa esté en un solo local): ferretería, las herramientas, las gomeras y las zapatillas; vivero, las razas, los surcos, el fertilizante, el abono y el rinde; riego, la manguera, los aspersores y el caño; taller, la bici, el cuatri y el dron. La manguera, los aspersores y los surcos se siguen comprando también en la canilla y en los corrales.
- **El cartel dice cuántas cosas te alcanzan** ahí; si no te alcanza ninguna, dice el rubro. El Gordo te manda al local que vende lo próximo.
- **A pie desde el club** (4 m/s): ferretería 3,5 s, vivero 4,8, riego 6,5, taller 7,8.
- La bici y el cuatri ahora se estacionan al lado del taller; la guadaña y el ciclón de muestra están en el mostrador de la ferretería. Los empleados rodean los locales (`Pueblo.Rumbo`).
- El cantero del medio de la plaza (`Pueblo.Isla`) lleva el cartel de las metas (G3).
- Rendimiento: 41,8 cuadros por segundo de promedio y 37,4 en el fondo; el pueblo no se nota. Capturas y comprobaciones: `-autoshot-pueblo`.
- **Falta:** quién atienda en cada local (sin personaje ni frases: las escribe el usuario). Los modelos se hicieron el 27/12 (§9.4, punto 2).
- De paso: jugando en primera persona se veía una boquilla de aspiradora suelta en el origen del mapa (`Herramientas.Kit` prendía una malla del cuerpo escondido). Arreglado, con test.

**G3, las metas (26/12, 22 h; hecho, sin publicar, falta opinión):** 100, 250, 500, 1.000, 2.500… hasta mil millones de cogollos vendidos (`Metas.cs`). Cuentan también los que venden los empleados; los hongos no.
- **Por qué esos escalones y no de ×10:** en la chacra entera se venden unos 72.000 cogollos. De a ×10 habría 9 minutos entre una meta y otra; así cae una cada 2 o 3 minutos (bueno: 1:57, 3:47, 5:31, 7:31, 10:08, 13:04, 15:42, 18:42, 21:05). La de 100.000 y las que siguen quedan para la cueva.
- **Premio:** el 10 % de todo lo que ganaste hasta ahí, redondeado a dos cifras. No abren ni bloquean nada (lo de abrir parcelas y locales sigue en 9.5). Números en `ECONOMIA.md`, al final.
- **El cartel de la plaza** (`MetasVista.cs`, `SceneBuilder.Metas.cs`): lo vendido, la barra y la próxima meta, de los dos lados; arriba, un cogollo de oro que crece con cada una (de 0,85 a 3 m).
- **En el HUD** es una ficha más de lo pendiente (`Pendientes.Tipo.Meta`): aparece con la primera venta, va última y deja su lugar si hay otras tres cosas.
- Las partidas viejas dan por cumplidas las que ya habían pasado, sin cobrarlas. En el admin, «Metas de cogollos» deja lo vendido justo en la próxima.
- El cantero se corrió un metro: el zócalo cortaba la línea recta del club al local de riego, y los empleados ahora también lo rodean.
- Rendimiento: 41,2 cuadros por segundo de promedio y 36,7 en el fondo. Capturas y comprobaciones: `-autoshot-metas`.
- **Falta:** qué dice el Gordo al llegar a una meta (la frase la escribe el usuario). El modelo del cartel se hizo el 27/12 (§9.4, punto 2).

**G4, los vehículos (26/12, 24 h; hecho, sin publicar, falta opinión):** el acoplado del cuatri y un lugar para dejar los vehículos en cada parcela.
- **Lo que se encontró:** el simulador les contaba a los empleados el caño de vacío, que no usan. Corregido, y con eso se vio por qué el cuatri no servía: costaba $100.000 y llegaba medio minuto después que el caño, que ya te deja descargar en la entrada del corral.
- **El acoplado** (`Acoplado.cs`, $50.000 en el taller, pide el cuatri): lleva 5.000 cogollos. Estacionado es una boca más: los empleados descargan ahí si les queda más cerca que un pistaccio, y vos también, de a pie. Arriba del cuatri, el tanque lleno pasa solo al acoplado y seguís aspirando. La plata llega recién al volcarlo en un pistaccio (clic derecho cerca), que paga 20 % más. En los caños no entra.
- **El cuatri bajó a $20.000:** el jugador bueno lo compra en el minuto 15 (antes 18), el acoplado en el 16:30 y el caño en el 17:30. La duración no cambia. Números en `ECONOMIA.md`, al final.
- **Los lugares** (`Bahias.cs`): enfrente de la entrada de cada corral, del segundo en adelante, aparecen al abrirlo. Parado ahí, con E traés la bici o el cuatri desde donde estén; el cuatri con el acoplado cargado no, hay que ir a buscarlo.
- **HUD:** una ficha más de lo pendiente (`Pendientes.Tipo.Acoplado`), que lleno dice «volcalo». En el admin, «Acoplado: cargado acá».
- **Velocidades y tanque:** se revisaron y quedan igual (bici ×1,7, cuatri ×2,5, tanque ×1,5).
- En tercera persona, con el acoplado la cámara va más lejos y más alta.
- Modelo: `cosecha-assets/blender/vehiculos.py only=acoplado`. Rendimiento: 41,2 cuadros por segundo de promedio y 36,8 en el fondo. Capturas y comprobaciones: `-autoshot-acoplado`.

**G5, medido (26/12, 24 h; hecho, sin publicar, falta opinión):** tres corridas nuevas (`AutoShot.Mapa.cs`): `-autoshot-mapa` (viajes y plano), `-autoshot-mapa-peones` y `-autoshot-mapa-fps`. Los números y lo que cambió en los precios están en `ECONOMIA.md`, al final. Lámina: `Capturas/laminas/mapa_lamina.png`.
- **De punta a punta** (228 m, primeras zapatillas): 57 s a pie, 34 en bici, 24 en cuatri. Es lo que se había calculado.
- **Del corral al pistaccio y vuelta**, cada viaje tarda 3 s más que la distancia a pie, 6 en bici y 5 en cuatri (salir por la entrada, frenar, dar la vuelta). Por eso en los corrales 1, 4 y 5 la bici no gana nada.
- **El acoplado:** volcar y volver a dejarlo en su lugar suma 13,5 s, no los 8 que se suponían.
- **Los empleados** cortaban menos de lo que creía el simulador: el Chef Churri, un tercio menos por planta, por el festejo. En un corral lejos de un pistaccio rinden entre 3 y 6 veces menos que al lado: despertar al del camino o dejarles el acoplado es lo que los hace servir.
- **Cuadros por segundo** (1920×1080, 1.536 plantas, siete empleados y todo comprado): 44,8 de promedio en 45 lugares; el peor, 34,7, en el corral 6 mirando al sur. Ningún lugar promedia menos de 30.
- **Precios:** el corral 3 pasa de $6.000 a $4.000 y el 4 de $60.000 a $45.000, porque con los tiempos de verdad la chacra se alargaba tres minutos.
- **Arreglado de paso:** a menos de 60 cuadros por segundo la aspiradora tiraba al pistaccio más lento (a 40, 20 tiros por segundo en vez de 30). El cartel de las metas subió 1,3 m: desde el club tapaba el del taller, que ahora dice «Vehículos y dron».
- **Sombras en 2 cascadas:** no se aplicó; se ahorraban 2,85 ms a cambio de sombras peores, y no hace falta.

### 9.4 Lo que viene después del greybox (en este orden)
1. **Personajes con esqueleto y clips.** HECHO (27/12, falta opinión): jugador, Gordo y los siete empleados.
   - **El jugador** (`rasta.py`, `Rasta.fbx`): una sola piel de 11.000 triángulos y 64 huesos, modelada en A, con dedos, párpados, boca de soplar y nueve rastas de dos huesos. Las piezas rígidas quedaron en `rasta_v1.py` y `backup/Rasta_v1.fbx`.
   - **Clips:** quieto, caminar, trotar, correr, saltar, aire, caer y sentado, de la Universal Animation Library de Quaternius (CC0, `cosecha-assets/ual`), pasados a nuestro esqueleto por `_esqueleto.py`. El ritmo del paso sale de lo que avanza cada clip («PISADA» al exportar, `Paso.cs`), así el pie no patina.
   - **Arriba del clip** (`CuerpoVista.cs`, `Miembro.cs`): IK de manos y pies, torso con inercia al acelerar, frenar y doblar, subirse y bajarse pasando la pierna, la izquierda sosteniendo la herramienta, rastas con resortes, parpadeo.
   - **Fumar en tercera persona** (`CuerpoVista.Fumar.cs`): lo arma, lo prende, pita, larga anillos, tose y tira la colilla, con las mismas curvas de `Fumar.cs`. Fumar ya no fuerza la primera persona.
   - **Manejar en primera persona:** se ven los brazos al manubrio y las piernas. El ojo de la bici va más atrás (0,5 m) para que el manubrio entre en cuadro. La mano de siempre tiene la piel y la remera del rasta (antes, piel clara y manga a cuadros: `backup/Sleeve_cuadros.png`).
   - **El Gordo, su primo y el crupier** (`gordo.py`, `Gordo.cs`, `Gordo.Cuerpo.cs`, `GestosGordo.cs`): la misma forma aprobada, con codos, muñecas, bigote y una panza que rebota. Puño, golpe en la mesa, señalar o revolear la mano según la frase, y toma mate cuando está callado. La versión rígida, en `gordo_v2.py` y `backup/Gordo_v2_rigido.fbx`.
   - **El plantel** (`plantel.py`, los siete FBX): el mismo molde y las mismas caras, ahora de una sola piel de 15.000 a 17.000 triángulos, con codos, rodillas, dedos, párpados y, en los de pelo largo, una melena que se hamaca. Curri salió de `peones.py` y va en el mismo molde. Las piezas rígidas quedaron en `plantel_v1.py` y `backup/plantel_rigido/`; el peón genérico (`Peon.fbx`) se sacó del proyecto.
   - **Cómo se mueven** (`PosesPeon.cs`, `CuerpoPeon.cs`, `Peon.Cuerpo.cs`): caminan y trotan con los clips; arriba van las poses de cada fase, escritas como funciones del tiempo (manos, pies, cadera, torso). Cortan un cogollo tras otro, apoyan el canasto en el piso mientras cosechan, lo llevan con las dos manos y lo vuelcan. Remates: tiro en suspensión, patada con carrera, volea, saque con la raqueta que sale de la espalda, volcada, el rayo y sentarse. Esperan el resultado y recién ahí festejan, o se agarran la cabeza. Sin nada que hacer cruzan los brazos y te miran si pasás cerca. La volcada salta 0,9 m (antes 1,35) por la altura del pistaccio.
   - 1436 tests: uno comprueba que en el momento del golpe el pie o el encordado estén en la pelota. Tiras: `-autoshot-equipo` (y `-quien Bong`). Cuadros por segundo con los siete trabajando: 44,5 (antes 44,9).
   - Capturas en tiras: `-autoshot-cuerpo` y `-autoshot-gordo`. Cuadros por segundo en primera persona: 44,7 (antes 44,8); en tercera no se midió.
   - **Flojo:** el ruedo de la remera deja ver un poco de bermuda en la zancada más larga; el puño del Gordo no abre los dedos; el golpe en la mesa no tiene sonido; en una bajada los pies no siguen la pendiente; las capturas no reemplazan jugarlo un rato.
2. **Pasada de arte del nivel 1** sobre el mapa ya fijo, por orden de tiempo en pantalla, con fps medido por tanda.
   - **Los locales de la plaza** (27/12, hecho, sin publicar, falta opinión): los cuatro dejaron de ser cajas. Cada uno tiene su silueta y un objeto gigante en el techo que dice qué vende: la ferretería, un martillo sobre un pretil escalonado con alero de chapa; el vivero, una maceta con su planta sobre un invernadero de vidrio; riego, un tanque de agua y una canilla que gotea; el taller, una rueda y el portón levantado que hace de alero. Adentro se ve la mercadería y el mostrador tiene cosas arriba.
   - **Referencias:** el almacén de ramos generales uruguayo (pretil alto, zócalo pintado, chapa), la arquitectura «pato» de la ruta (el objeto gigante) y Nook's Cranny, de Animal Crossing (cada comercio con su silueta y la mercadería afuera).
   - **De paso:** el cartel de las metas es un marcador de kermés con bombitas en el marco y un cantero de piedra; el estacionamiento de cada parcela tiene su tabla y troncos de verdad. En la plaza no queda nada en cajas.
   - **Cómo están hechos** (`cosecha-assets/blender/locales.py`, un `_local_*.py` por local y `_locales_kit.py`): una sola malla por local, 32.000 a 42.000 triángulos, con el color y la oclusión en los vértices, así son 3 a 5 materiales cada uno (`M_Local*`). Lo verde se hamaca según la UV. Previews: `ver_locales.sh <locales|todos> frente,tres,cerca,fondo`.
   - El renglón de abajo del cartel lo sigue escribiendo el juego; el nombre va en relieve en el modelo. El choque del mostrador ocupa todo el frente (5,4 m), porque a los costados hay barriles, latas y bolsas.
   - Cuadros por segundo: 43,9 de promedio (antes 44,6, medido el mismo rato). Mirando a la plaza se pierden entre 2 y 4; el peor lugar sigue siendo el corral 6 (34).
   - 1461 tests; los de `LocalesTests.cs` comparan los modelos con las medidas de `Pueblo.cs`. Lámina: `Capturas/laminas/locales_lamina.png`.
   - **El club del Gordo** (27/12, hecho, sin publicar, falta opinión): rehecho con el mismo kit y las mismas medidas. Pretil con frontón y el bigote del Gordo en relieve, cartel vino y dorado, y arriba un frasco gigante de cogollos: es el edificio más alto de la plaza. Atrás del Gordo, estantes llenos y dos lámparas; en el mostrador, balanza, frasco, la libreta del fiado, una bandeja y el termo. Las dos vidrieras tienen cosas adentro.
   - `_local_club.py` y `_club_kit.py` (cogollos, frascos, muro con huecos, tejas, toldo): 71.800 triángulos en 5 materiales y una malla (antes eran 16 mallas). La boca que come, el mostrador y la puerta de la casa son marcas del modelo. Las piezas viejas quedaron en `club_v1.py` y `backup/Club_v1.fbx`; se borraron la tolva de metal que venía apagada y cuatro materiales. El retrato del panel (`UI/Gordo.png`) sale de `-autoshot-gordo`.
   - Cuadros por segundo con el club nuevo: 43,4 de promedio (antes 43,9, medido el mismo rato); el peor lugar, el corral 6, 33 (antes 34). 1469 tests. Lámina: `Capturas/laminas/club_lamina.png`.
   - **Falta:** quién atienda en cada local (personaje y frases: las escribe el usuario).
   - **Los menús, «el local»** (28/12, hecho, sin publicar, falta opinión): fuera los paneles de crema de pistacho («siento que no queda bien»). Cada local abre su mueble con su cartel, sus colores y las cosas en 3D en los estantes; la cámara se corre para ver el negocio y, en el club, al Gordo con su globo. La deuda es la libreta del fiado; la pausa y el inicio, carteles colgados. 35 dibujos nuevos (`blender/iconos_tienda.py`, `tools/menu_piezas.py`). Lógica en `Vidriera.cs` y `CamaraLocal.cs`, dibujo en `HudTienda.cs` y `HudMueble.cs`; reglas en `UI_DESIGN.md`. 1.506 tests, capturas y compras de verdad con `-autoshot-menus` a 1920 × 1080, 1366 × 768 y en los tres tamaños de interfaz.
     - **Flojo:** nadie lo usó con el mouse; al 130 % el vivero y la ferretería se bajan; en los locales del pueblo no atiende nadie.
3. **Cañerías por tramos** que se colocan en grilla, y una animación de compra o uso en cada objeto.

### 9.5 Para decidir
- ¿240 m de camino está bien, o más chico o más grande?
- ¿Los cinco locales, o algunos juntos (ferretería con riego, por ejemplo)?
- ¿La casa de juego al fondo del camino, o en el pueblo?
- ¿Las metas abren parcelas y locales, o solo dan premio? (Hoy solo dan premio.)
- ¿La integración de la vuelta 2 se publica como v0.5 antes de arrancar esto?

### 9.6 Ideas del usuario del 28/12 (sin diseñar ni aprobar en detalle)
Sus palabras: «cuando le pagás la deuda al Gordo le puedas tirar el paquete de billetes en la cara y te salga a buscar tipo Hello Neighbor y te saque plata o los pistaccios que llevás arriba»; «construirle una casa a nuestro personaje full canábica, hawaiana, hippie»; «vas en bote, ahí arrancás el juego, en realidad es una isla»; «van pasando los días»; «clave que les puedas dar de fumar a los empleados».
Orden propuesto (mío, falta su sí): 1) fumar con los empleados; 2) tirarle los billetes al Gordo y la persecución; 3) la isla y la llegada en bote; 4) los días; 5) la casa, por etapas.
- **1) Fumar con los empleados: HECHO (28/12), falta su opinión.** Con el porro en la mano (G) y un empleado adelante, E: deja lo que hace, viene, lo agarra, pita, larga el humo para el costado y te lo devuelve. Gasta una de tus tres pitadas; con la última se lo queda y tira él la colilla. Si te vas mientras lo tiene, se lo queda.
  - **Lo que le hace, por raza** (las de cueva, por `Razas.Efecto`; 90 s): Zorrino, camina ×1,15 y corta ×1,3; Gasolina, ×1,6 y ×1,8 pero erra ×2,5; Mandarina, su carga paga ×1,4; Frutilla, corta el doble por parada y frena a toser; Abuelo, camina ×0,8, no erra y paga ×1,7; Mono, corta ×1,3 y contagia ×1,3 a los que tiene a menos de 9 m. La segunda pitada pega la mitad más y dura 120 s; la tercera lo sienta 16 s, pálido. Números y textos provisorios, míos.
  - **Se ve:** ojos, cabeza y cuerpo distintos con cada pegue (el del Mono baila), una nubecita cada tanto, la raza y los segundos en su píldora de Tab y un renglón en su ficha.
  - **Código:** `Convite.cs` (reglas), `Fumada.Convidar` en `Fumar.cs` (el tiempo del pase), `Peon.Fuma.cs`, `PosesPeon.Fuma.cs`, `Game.Convite.cs`; tests en `ConviteTests.cs` y `CuerpoPeonTests.cs`; capturas con `-autoshot-convite`.
  - **Medido** (siete empleados, 40 s de juego, plantas siempre maduras, una corrida): sin nada, 408 plantas y 360 de plata; Zorrino 486 y 464; Gasolina 618 y 416; Mandarina 414 y 528; Frutilla 675 y 611. Abuelo y Mono solo se midieron en una corrida de 25 s, a la par de Mandarina. La primera vuelta de cada corrida sale baja: no sirve para comparar.
  - **Flojo:** nadie lo jugó a mano; los sonidos (son los tuyos de fumar) sin escuchar; el pegue no se guarda con la partida.
- **2) La cuota en la cara y la persecución: HECHO (28/12), falta su opinión.** En la libreta, debajo de «Pagar», el botón «Tirársela en la cara» (solo si te alcanza) te deja el fajo en la mano: clic lo tira a la cruz, clic derecho lo guarda. La cuota queda paga pegue donde pegue; si le da en la cara, sale a correrte.
  - **La cadena:** golpe, se enoja (colorado, humo por las orejas), se tira de panza por arriba del mostrador, corre, bufa, te busca, te agarra o se cansa, y vuelve a entrar de panza. Mientras tanto no atiende nadie, los encargos quedan en pausa y la casa está cerrada.
  - **Cómo se zafa:** corre a 1,3 veces tu velocidad pero dobla mal y tiene cuatro tirones de aire (9; 7,5; 6 y 4,5 s) con 2,6 s de bufido en el medio. Corriendo derecho apenas le pegás, no llega; si te demorás un segundo, te alcanza en el primer tirón. También lo perdés con un local en el medio o entre plantas crecidas (te ve a menos de 3,2 m): va hasta donde te vio, busca 10 s y se vuelve. En la cueva estás a salvo.
  - **Si te agarra:** su cara contra la tuya y se lleva todo el bolso; sin nada encima, 12 % de tu plata con tope de media cuota. Quedan 8 billetes en el piso (12 % de la cuota entre todos) que se juntan caminando.
  - **En pantalla:** una medalla con su cara dice dónde está; el aro es el aire que le queda (roja te ve, amarilla te busca, celeste bufa) y no se pisa con lo que dice.
  - **Arte:** `Gordo.fbx` versión 4 con piernas en malla aparte (short azul, alpargatas rojas), que se prenden solo cuando sale, y siete clips; `Fajo.fbx`, `Billete.fbx` y `Billete.png`, con Pistaccio en el óvalo.
  - **Código:** `Billetazo.cs` (fajo, tiro, botín, textos), `Corrida.cs` (la persecución), `Camino.cs` (rodear locales), `Gordo.Corre.cs`, `BilletesVista.cs`, `Game.Billetazo.cs`, `HudCorrida.cs`, `Sfx.Corrida.cs`; tests en `BilletazoTests.cs` y `GestosGordoTests.cs`; capturas con `-autoshot-billetazo`; en el admin (F1), «La cuota en la cara · Dársela».
  - **Provisorio, mío:** todos los números, las frases del Gordo (`b_*` en `Gordo.cs`) y los textos de `Billetazo.cs`.
  - **Flojo:** nadie lo jugó a mano; los sonidos de la corrida sin escuchar.
- **3) La isla y la llegada en bote: HECHO (28/12), falta su opinión.** Diseño mío, con sus «tomá vos las decisiones».
  - **Lo que no cambió:** la franja de juego, los corrales, el pueblo, los precios y los tiempos (de punta a punta, 56,7 s a pie). Cambió todo lo que está del alambrado para afuera.
  - **La forma** (`Isla.cs`): al este y al sur, palmeras, playa y mar abierto; al oeste, una loma verde (los eucaliptos, el tajamar y las vacas siguen ahí, corridos unos metros al norte); al norte, donde estaba el cerro chato, un volcán que se ve desde todo el camino y cada 52 s larga tres anillos de humo (`VolcanFuma.cs`). En lugar de las sierras del fondo hay mar y seis islas lejanas.
  - **La caleta:** al suroeste, a 12 s a pie del club. Sendero con arco, playa para caminar y muelle. Con ruedas se llega a la playa, no al muelle. El lote plano para la casa del punto 5 ya está reservado (`Isla.Lote`). El Gordo, si te corre, también va.
  - **La llegada** (`Bote.cs`, `Game.Bote.cs`, `BoteVista.cs`): una partida nueva arranca arriba del bote, con el inicio colgado encima. W acelera, S frena, A y D lo corren, T saltea; se mira para todos lados y anda en las dos vistas. Llega solo en unos 25 s, atraca y saltás al muelle. En el viaje no corren la cuota ni los encargos.
  - **Partidas guardadas:** arrancan donde siempre, con el bote amarrado (`GameState.llego`). «Empezar de cero» vuelve al bote.
  - **Arte** (`cosecha-assets/blender/isla.py`, previews con `ver_isla.sh`): el bote, que se maneja con un manubrio de bici, con motor amarillo, mochila, ukelele y una planta; el muelle, el arco con la tabla de surf y tres palmeras. El agua es `CosechaMar.shader`: transparente en la orilla, con espuma, destellos y la estela; `CosechaTapa.shader` evita que se vea adentro del bote.
  - **Referencias:** la montaña que se ve siempre, de A Short Hike; el muelle con la playa chica, de Animal Crossing: New Horizons; las rayas de espuma y los destellos, de Wind Waker.
  - **Medido:** 46,1 cuadros por segundo de promedio y 35,8 en el peor lugar (con el club nuevo daba 43,4 y 33, medido otro día). En el bote y en la caleta no se midió. 1.580 tests; capturas con `-autoshot-isla`.
  - **Flojo:** nadie lo jugó a mano; los sonidos (mar, motor, golpe contra el muelle) sin escuchar; el bote amarrado no se puede usar. Provisorios, míos: los textos «Llevá el bote al muelle» y «Seguí el sendero: termina en el club».
- **Ya hay de qué agarrarse para lo que sigue:** Fumar y Pegue (el pegue por raza), los siete empleados con esqueleto, el Gordo que camina, corre y busca camino, y la cama de la cueva, que ya hace pasar una noche (`Rancho.Dormir`). No hay día y noche en la superficie.
- **Para decidir con él:** si el plazo de las cuotas pasa a contarse en días; y si el Gordo, cuando te agarra, te saca los pistaccios, la plata o las dos cosas (hoy, los pistaccios; si no llevás, plata).
