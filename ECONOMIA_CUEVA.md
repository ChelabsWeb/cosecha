# Economía de abajo · macetas, geodas y hongos

Vuelta 2 del enjambre, línea cueva, 26/12. Todo lo que hay acá es provisorio: son los números que dejan al nivel 2 jugable de punta a punta, medidos con un simulador, para que después se afinen jugando.

- El simulador es `sim/cueva.py` (hermano de `sim/economia.py`, que sigue siendo el de la chacra).
- Los números viven en el código, juntos y comentados: `Macetas.cs`, `Humedad.cs`, `Geodas.cs`, `Hongos.cs` y `Rancho.cs`.
- `EconomiaCuevaTests.cs` lee esas constantes y cuida las relaciones de este documento. Si se toca un número, se corre el simulador y los tests avisan si se rompió alguna.

## El objetivo

Que el nivel 2 entero le lleve al jugador bueno entre 35 y 50 minutos, sin huecos de más de 3 minutos ahorrando, que las macetas sigan valiendo la pena cuando ya hay hongos y que las geodas sean un premio lindo y no la mejor fuente de plata.

## Qué pasaba antes

Medido con el mismo simulador y los números de la v0.4 (`python cueva.py --cfg antes`):

| | Antes (v0.4) |
|---|---|
| Jugador bueno, todo comprado | 41 min |
| Jugador lento | 67 min |
| Hueco más largo ahorrando | 4,0 min (lento: 6,7 min, con tres de más de 3) |
| Qué hace el jugador al final | Vueltas a las macetas, una cada 23 segundos |
| Parte de los hongos en el ingreso final | 0 % |
| Parte de las geodas | 0 % |

La duración no estaba lejos. El problema era de forma:

1. **El fertilizante de la chacra también apuraba las macetas.** Con el abono al máximo y el sol de bolsillo rebrotaban en 6,5 segundos. La vuelta en vagoneta tarda más que eso, así que las macetas solas ocupaban todo el tiempo del jugador.
2. **Los hongos quedaban de decorado.** Por cantero rendían mucho, pero bajar a buscarlos significaba dejar de dar vueltas arriba, y eso costaba más de lo que traían. El simulador los compra al final y no los cosecha nunca. (El dato de «los hongos rinden 36 veces más» salía de comparar un cantero contra una maceta sin contar el tiempo del jugador: contándolo, era al revés.)
3. **La cama no tenía descanso.** Cada vez que dormías maduraba todo y llegaba un pedido nuevo. Doce segundos de cama valían una cosecha entera.
4. **Las geodas no valían el rato de partirlas.** Una pagaba unos $56.000 al bajar por primera vez, menos que esos cinco segundos de chacra, y al final seguía pagando menos de la mitad de lo que rendía ese tiempo en las macetas.

## La idea nueva

**Una ronda de un minuto y medio.** Macetas y hongos tardan lo mismo en madurar, entre 75 y 100 segundos. Mientras crecen unas se cosechan los otros: la ronda que más rinde es bajar a las macetas, dar la vuelta, seguir a los hongos, juntar y volver. Quedarse en una sola galería es esperar parado.

De ahí sale todo lo demás:

- **Abajo el fertilizante de arriba no cuenta.** El rebrote de una maceta depende de la raza y de la lámpara.
- **La lámpara mejor suma cogollos, no apuro.** Sodio, LED y sol rebrotan ×1, ×1,1 y ×1,2; pero dan 4, 6 y 8 cogollos por planta.
- **Las razas de cueva arrancan altas y la escalera es corta.** La primera vale 3.000 (la mejor de arriba, 120) y la última 9.200. Lo que más sube el ingreso son los grupos y las lámparas; la semilla acompaña.
- **El hongo se vende tal cual**, sin los multiplicadores del mostrador, a entre $60.000 y $220.000. El primer cantero rinde lo mismo que un grupo de macetas con sodio, así que abrir la galería de hongos se nota desde el primer viaje.
- **Las geodas crecen con la galería.** Traen de 6 a 16 cogollos de tu mejor raza, y cada nivel de lámpara prendido les suma la mitad de eso (con las dieciocho lámparas pagan diez veces más). Partir una siempre rinde más que ese rato de trabajo, y como la pared suelta una cada dos minutos y medio nunca pasan del 5 al 8 % de lo que ganás.
- **Después de dormir no tenés sueño por 5 minutos** (`Rancho.Desvelo`). Dormir sigue rindiendo (una cosecha de regalo y el pedido del pizarrón), una vez cada tanto.

## Los números

Rebrote y valor:

| | Antes | Ahora |
|---|---|---|
| Valor de las razas de cueva (antes del mostrador) | 180 · 300 · 500 · 850 · 1.400 · 2.400 | 3.000 · 3.900 · 5.000 · 6.200 · 7.600 · 9.200 |
| Rebrote con sodio (s) | 40 a 60, por el abono de arriba (×0,38 al máximo) | 90 a 100, sin abono |
| Lámparas: rebrote | ×1 · ×2 · ×3,5 | ×1 · ×1,1 · ×1,2 |
| Lámparas: cogollos de más por planta | 0 · 1 · 2 | 0 · 2 · 4 |
| Hongos: valor ($) | 4.000 · 7.000 · 11.000 · 18.000 · 30.000 · 55.000 | 60.000 · 78.000 · 100.000 · 130.000 · 170.000 · 220.000 |
| Hongos: lo que tardan (s) | 20 a 50 | 84 a 104 |
| Riego: crecen | ×1 · ×1,4 · ×1,9 · ×2,5 | ×1 · ×1,1 · ×1,2 · ×1,3 |
| Geoda: cogollos de tu mejor raza | 20 a 60 | 6 a 16, más la mitad por cada nivel de lámpara prendido |
| Cama | Sin descanso | 5 minutos sin sueño después de dormir |

Sin cambios: la jaula (80, 240, 600 y 1.600 cogollos), la humedad y el moho, la canasta (60 a 1.000), el abanico, los hongos gigantes y dorados, la dorada de las geodas (una de cada ocho, ×6) y cada cuánto vuelve una (150 s), el pizarrón (dos cosechas de un grupo, paga 1,5 veces, plazo de dos noches).

Precios, en millones salvo donde dice «k»:

| Compra | Antes | Ahora |
|---|---|---|
| Lámparas del grupo 1 (sodio · LED · sol) | 60 k · 400 k · 2 | 400 k · 6 · 24 |
| Grupo 2 | 120 k · 700 k · 3 | 1,2 · 8 · 28 |
| Grupo 3 | 240 k · 1,1 · 4,5 | 2 · 10 · 32 |
| Grupo 4 | 480 k · 1,8 · 7 | 3 · 12 · 36 |
| Grupo 5 | 900 k · 3 · 11 | 4 · 14 · 40 |
| Grupo 6 | 1,6 · 5 · 18 | 5 · 16 · 44 |
| Ventilación del grupo 1 (ventilador · extractor) | 90 k · 600 k | 1,5 · 6 |
| Grupos 2 a 6 | de 160 k · 950 k a 1,5 · 6 | de 2 · 7 a 4 · 11 (medio millón y un millón más por grupo) |
| Semillas de las razas 2 a 6 | 400 k · 1,5 · 5 · 15 · 45 | 8 · 16 · 28 · 44 · 64 |
| Jaula más grande | 150 k · 600 k · 2 | 600 k · 4 · 12 |
| Abrir la galería de hongos | 12 | 20 |
| Canteros de Champiñón Tímido | gratis · 300 k · 600 k · 1,2 | gratis · 3 · 3,5 · 4 |
| Gota Azul | 1,2 · 1,5 · 2 · 2,5 | 8 · 8,5 · 9 · 10 |
| Oreja de Gordo | 3 · 3,5 · 4 · 5 | 13 · 13,5 · 14 · 16 |
| Sombrero Rojo | 6 · 7 · 8 · 9 | 20 · 21 · 22 · 24 |
| Melena de Brujo | 12 · 13 · 15 · 17 | 28 · 29 · 31 · 34 |
| Rey del Sótano | 25 · 28 · 32 · 36 | 38 · 40 · 42 · 46 |
| Riego | 1,5 · 8 · 30 | 12 · 24 · 45 |
| Canasta | 400 k · 2,5 · 10 | 2 · 8 · 18 |
| Abanico | 600 k · 4 · 15 | 5 · 12 · 24 |
| **Todo** | **466** | **1.177** |

Cómo salen los precios: cada compra cuesta más o menos lo que su mejora deja en un minuto y medio a dos minutos y medio de juego. El primer grupo casi se regala porque uno solo no paga el viaje; con tres prendidos (dos minutos de chacra) bajar ya conviene.

## Qué da el simulador

`python cueva.py --resumen`:

| | Antes, bueno | Antes, lento | Ahora, bueno | Ahora, lento |
|---|---|---|---|---|
| Todo comprado | 41:03 | 66:56 | 38:37 | 59:37 |
| Hueco más largo ahorrando | 4,0 min | 6,7 min | 1,9 min | 2,7 min |
| Huecos de más de 3 min | 1 | 3 | 0 | 0 |
| Ingreso al final | $336.000/s | $200.000/s | $1.144.000/s | $697.000/s |
| Si no cosechara las macetas | 41 % menos | 40 % menos | 48 % menos | 28 % menos |
| Si no cosechara los hongos | igual | igual | 41 % menos | 36 % menos |
| Parte de las geodas | 0 % | 0 % | 5 % | 8 % |

Cómo se juega ahora (jugador bueno, `python cueva.py --todo`):

- **Minuto 0 a 2.** Baja, parte las diecisiete geodas que lo esperan ($4,4 millones entre todas) y prende tres grupos.
- **Minuto 2 a 15.** Va y viene: un rato de chacra, una vuelta abajo. Prende los seis grupos, abre razas y pasa a LED con ventilador. El ingreso sube de $38.000 a $310.000 por segundo.
- **Minuto 15.** Abre la galería de hongos y deja la chacra: desde acá la ronda es macetas, hongos, geodas y la cama cuando hay sueño.
- **Minuto 15 a 38.** Canteros, especies y las últimas lámparas se compran intercalados, porque rinden parecido.
- **Al final** las macetas dejan el 48 %, los hongos el 44 %, las geodas el 5 % y el pizarrón el 3 %. La ronda dura 88 segundos.

Cuánto cambia si los tiempos supuestos están mal (jugador bueno):

| Si en el juego… | Termina en |
|---|---|
| La vuelta en vagoneta tarda 20 s en vez de 11 | 40 min |
| Juntar hongos lleva una vez y media más | 40 min |
| El montacargas tarda una vez y media más | 39 min |
| No duerme nunca | 47 min |

En todos los casos sigue sin huecos de más de 3 minutos y con las dos galerías pesando parecido.

## Cómo funciona el simulador

- El jugador repite una **ronda**: un rato en la chacra (o nada), una pasada por las macetas, una por los hongos, y los viajes en montacargas entre medio. Cada lugar le da lo que maduró desde la visita anterior, nunca más de una cosecha entera.
- De todas las rondas posibles hace la que más plata por segundo le deja. Arriba los empleados siguen cosechando solos.
- Compra lo que antes se paga solo (espera más costo sobre aumento de ingreso). Para lo que rinde acompañado, como abrir los hongos o el primer cantero de una especie, mira una cadena de hasta cuatro compras.
- Arranca con la chacra terminada: $37.600 por segundo el bueno y $31.800 el lento, medidos con `economia.py`.

Supuestos (están en `TIEMPOS` y `PERFILES`, y se cambian con `--tiempos`):

- **Tiempos del jugador, medidos a ojo en las capturas:** montacargas 8,5 s del campo a las macetas, 6,5 s de las macetas a los hongos y 11 s directo; 4 s de la parada al salón; una vuelta en vagoneta 11 s más 4 de subirse; 3 s para volcar el tanque; 13 s de espera si la jaula tiene que hacer otro viaje; un cantero de hongos entre 2,2 y 1 s según el abanico; 5 s por geoda; 12,5 s para dormir.
- **Moho:** la humedad de cada grupo se toma en su equilibrio (lo que marca `Humedad.Equilibrio`). Sodio sin ventilar pierde el 15 % del valor.
- **Dorados y multicolores:** 0,82 cogollos de más por planta, lo que dan con el abono dorado al máximo.
- **Razas:** todos los grupos cultivan la mejor que haya abierta. El pedido del pizarrón pide una cualquiera de las abiertas.
- **Jugador lento:** rinde el 60 %, se le escapa el 15 % de lo maduro, tarda 10 segundos en decidir cada compra y no usa la cama.

## Lo que conviene mirar jugando

- **Un grupo solo no paga el viaje.** El primero cuesta $400.000 y el simulador prende tres casi juntos. Si alguien prende uno y se queda mirando, lo que lo empuja a bajar es el pedido del pizarrón.
- **La cama pesa:** al jugador que duerme el nivel le dura 38 minutos y al que no, 47. Cada cinco minutos dormir regala una cosecha entera de macetas (más o menos una de cada cuatro) y trae el pedido del pizarrón, que al principio es grande: $2,8 millones cuando abajo se ganan $50.000 por segundo. Si se siente obligatorio, alargar `Rancho.Desvelo`.
- **El jugador lento tarda una hora.** No había objetivo para él; si es mucho, lo más directo es bajar los precios de los canteros de las tres últimas especies.
- **Los tiempos son a ojo.** Si la vagoneta o la canasta se sienten más lentas que lo supuesto, corregir `TIEMPOS` y volver a correr antes de tocar precios.
- **El tablero muestra el rebrote como «×1,1»:** al lado del «+2 cogollos por planta» se entiende, pero conviene confirmar que la lámpara nueva se sienta como una mejora.
