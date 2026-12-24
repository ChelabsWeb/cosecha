# Cosecha · capítulo 2: la cueva (propuesta)

Propuesta del 10/12/26 para el punto 7 del ROADMAP. Cubre mecánicas, espacio y ambiente. La historia (por qué se baja a la cueva, quién es el NPC y qué quiere) la escribe el usuario: los nombres de abajo son de trabajo.

## La idea en una línea
Afuera se cosecha a cielo abierto y se vende en la tolva. Abajo se cultiva bajo luces: la luz manda cuánto rinde cada maceta, el aire húmedo amenaza la cosecha y todo sube a la superficie por un ascensor.

## El espacio
- **Entrada**: una trampilla al costado del club que baja en ascensor. Es el único camino entre los dos capítulos, así se puede ir y volver.
- **La cueva**: tres niveles que se abren de a uno, como los corrales. Cada nivel es una galería con macetas en fila, conectada por el mismo ascensor.
- **La casa**: una casita armada adentro de la cueva, con cama, mesa y un tablero. Es el lugar seguro: ahí no corre el reloj de la humedad.
- **El NPC**: vive en la casa o al lado. Es el vendedor de lo que se usa abajo (luces, ventiladores, macetas) y el que hace encargos. Su forma, su nombre y su relación con el Gordo quedan para el usuario.

## Mecánicas nuevas (cada una se apoya en algo que ya existe)
1. **Luz en vez de sol.** Cada lámpara ilumina un grupo de macetas, y el rebrote depende de cuánta luz les llega. Mejorar la luz es la nueva línea de compras: lámpara de sodio, LED y un «sol de bolsillo» final. Cada nivel de luz cambia el color de la cueva (naranja, violeta, blanco), y eso se ve de lejos como progreso.
2. **Humedad y moho.** Un medidor por galería sube mientras hay plantas creciendo. Pasado un umbral, algunos cogollos salen con moho y valen menos (la contracara del dorado). Ventiladores y extractores lo bajan. Agrega algo para administrar que afuera no existe, sin castigar fuerte.
3. **El ascensor como tolva.** Abajo no hay tolva: se carga el montacargas y se manda arriba. Su capacidad se mejora, y cada viaje tarda unos segundos, así la venta pasa a ser por tandas. Mejorar el ascensor reemplaza a la venta por mayor de afuera.
4. **Encargos del NPC.** Pedidos concretos con plazo («20 de Mandarina Tóxica antes de que se apague la lámpara») que pagan más que la tolva. Usan las 6 razas del capítulo 1 y obligan a plantar con plan.
5. **La cama.** Dormir guarda la partida y hace pasar el tiempo: las plantas crecen, pero la humedad también sube. Es una decisión, no un botón de esperar.

Fumar y la timba siguen igual: el papel sirve abajo y la timba sigue en el club, arriba.

## Ambiente
- **Luz**: sin sol. Luces puntuales cálidas de las lámparas, hongos que brillan apenas en las paredes y raíces del cerro colgando del techo. Las galerías sin lámpara quedan en penumbra azul.
- **Formas**: estalactitas redondeadas, piedra con capas de color tierra, todo en el mismo toon de la chacra (`Cosecha/Toon`), para que se sienta el mismo juego.
- **Sonido**: goteo con eco, zumbido de lámparas que cambia con el nivel de luz, el ascensor con chirrido y campanita al llegar. La música de abajo puede ser la misma milonga del usuario, más lenta o con reverb.
- **Referencias**: las minas de Stardew Valley (pisos que se abren), la base de Slime Rancher 2 (decorar un lugar propio) y las cuevas de A Short Hike (calidez con poca luz).

## Cómo se construiría
- **Decidido el 16/12:** va en la misma escena, 60 m abajo de la chacra. Se baja por una trampilla al costado del club, con un montacargas que baja de verdad. Se abre al pagar la última cuota de la deuda. Hay moho. Entra en la demo. El NPC y su historia los escribe el usuario.
- (Idea original, descartada: una escena nueva `Cueva.unity` armada por código como la chacra, con su propio `SceneBuilder`.) Reusa `PlantField`, `Economy`, `Razas`, el HUD y el sistema de diseño.
- Lógica nueva pura y con tests, como en el capítulo 1: `Luz` (rebrote por luz), `Humedad` (medidor y moho), `Ascensor` (capacidad y viaje) y `Encargos`.
- Modelos nuevos en Blender: ascensor, lámparas (tres niveles), maceta, ventilador, casa y estalactitas.

## Por tandas
1. Greybox de la cueva y el ascensor de ida y vuelta: probar escala, recorrido y luz. **Hecha el 16/12** (ROADMAP §8.17).
2. Macetas con lámparas y rebrote por luz. **Hecha el 16/12, junto con la 3** (ROADMAP §8.18).
3. Ascensor como tolva, con mejoras. **Hecha el 16/12** (ROADMAP §8.18): se carga la jaula y R la manda arriba a vender.
4. Humedad, moho y ventiladores. **Hecha el 16/12** (ROADMAP §8.19): el moho no mata, deja cogollos que valen la mitad; ventilador y después extractor por grupo, en el tablero.
5. Casa, cama y NPC con encargos (acá entra la historia del usuario). **Casa y cama hechas el 16/12** (ROADMAP §8.20): el rancho, la cama que pasa una noche y los pedidos en un pizarrón. El NPC queda para cuando el usuario escriba su historia; el pizarrón pasa a ser su mostrador.

## Lo que tiene que decidir el usuario
- Cuándo se abre la cueva: al pagar la deuda, al abrir los 6 corrales o en un momento de la historia.
- Si el capítulo 2 entra en la demo o queda para después.
- Quién es el NPC y qué relación tiene con el Gordo. **Sigue abierto** (16/12): mientras tanto los pedidos están escritos en el pizarrón del rancho.
- Si el moho le parece divertido o prefiere una cueva sin riesgo. **Decidido el 16/12:** hay moho, suave (vale la mitad, no mata).
