# Pistaccio · concepto de marca (propuesta, 11/12/26)

Pedido del usuario (11/12, noche): que el juego se llame **Pistaccio**, más family friendly. «Pistacho» es como le dicen con los amigos a los cogollos. Fumar pasa a ser **armarte un cigarrillo Dubai**, con humor. Branding completo: botones, ambientación, una fuente más especial y única.

## La idea en una línea
Una chacra de pistachos donde pagás la deuda con el club del Gordo. El chiste queda para los que lo entienden; para el resto es un juego de pistachos y chocolate Dubai.

## Por qué la paleta ya sirve
El pistacho trae los colores que el juego ya usa:

| Parte del pistacho | Token | Color |
|---|---|---|
| Semilla verde | `pistacho` (nuevo) | `#9cc65e` |
| Piel violácea de la semilla | `tomato` (frambuesa) | `#c42e6a` |
| Cáscara | `paper` / `paper-3` | `#fcf3ea` / `#ecd4c2` |
| Chocolate del Dubai | `wood` | `#5c3c20` |
| Hoja y cuero | `cuero` | `#2f6a4a` |

No hay que repintar nada: solo sumar el verde pistacho para los toques de marca (logo, barra del bolso, la semilla de la mascota).

## Qué cambia de nombre (en pantalla; el código sigue diciendo Cosecha)
| Hoy | Pistaccio |
|---|---|
| Cosecha | Pistaccio |
| cogollo(s) | pistacho(s) |
| Fumar · porro · papel de armar | Dubai · cigarrillo Dubai · papel de chocolate |
| Pegue | Subidón |
| «Te endeudaste con el club. El Gordo dice que la deuda se paga cosechando.» | «Te endeudaste con el club. El Gordo dice que la deuda se paga en pistachos.» |
| Opción «Fumar» | Opción «Dubai» |

Las seis variedades conservan su nombre (Zorrino Default, Dame Más Gasolina, Mandarina Tóxica, Cof Cof Frutilla, Abuelo Sigma, Mono con Navaja): son chistes que funcionan igual para un pistacho. Queda a decisión del usuario.

## El cigarrillo Dubai
El chocolate Dubai es una barra de chocolate con crema de pistacho y kataifi (masa crocante en hebras). El cigarrillo Dubai es eso armado como un cigarrillo: papel de chocolate con leche, relleno verde que asoma en la punta, hebras doradas de kataifi y una brasa que igual se prende, porque el chiste es que no tiene sentido. El humo sale con un tinte verde pistacho y los anillos siguen.

Se reutiliza toda la animación de la fumada (pinza, encendedor, tres pitadas, colilla con física); cambian el modelo, los materiales y los textos.

**Hecho (11/12, noche):** modelo en `cosecha-assets/blender/dubai.py` (exporta `Porro.fbx` con los mismos nombres de objeto, así que el código no cambió): chocolate con leche, boquilla de papel dorado, dos hilos de crema de pistacho en zigzag, banda de crema que asoma antes de la ceniza, mechones de kataifi y pistacho picado. Materiales nuevos `M_Porro_Crema` y `M_Porro_Kataifi` en `MaterialLibrary`. Humo y anillos con tinte verde pistacho (`Fx.cs`). Build en `Build/Pistaccio`, capturas en `Capturas/dubai` (`L_dubai_zoom.png`). `porro.py` queda como estaba, por si se quiere volver. Faltan los textos.

## Las plantas
Hoy las plantas y lo que arrancás parecen cogollos. Para que sea family friendly de verdad pasan a ser **arbustos de pistacho con racimos**, y lo que arrancás es un **pistacho con la cáscara abierta**, con la semilla del color de su variedad. Es trabajo de arte en Blender (`cosecha-assets/blender`), así que va en una tanda aparte.

## La mascota y el logo
Un pistacho con la cáscara entreabierta: la abertura es una sonrisa y la semilla verde asoma como la lengua. Va al lado del nombre en la pantalla de carga y en la pausa, y sirve de ícono del juego.

## Fuente
El display cambia; el texto corrido sigue en Baloo 2, que se lee bien a 16 px. Opciones (todas OFL, se pueden meter en Unity y en la web):
1. **Bagel Fat One**: gorda y redonda, de golosina o sticker.
2. **Shrikhand**: itálica retro de heladería, con algo de paquete de dulce árabe. La que más dice «Dubai».
3. **DynaPuff**: inflada y tierna, la más family friendly.
4. **Modak**: chorreada, como crema de pistacho derretida. La más rara.

Se muestran en el artifact del sistema de diseño (tarjeta «Marca Pistaccio»). Falta que el usuario elija.

## Orden de trabajo (propuesto)
1. Marca: elegir fuente (artifact).
2. Salto de valla (mejora que se compra) y guante visible.
3. Economía: mejoras de precio del pistacho (tostado, salado), rebalanceadas con `sim/`.
4. Empleados, con el Chef Curri como empleado estrella.
5. Aplicar la marca al juego: textos, fuente, logo, Dubai, plantas y pistachos.
