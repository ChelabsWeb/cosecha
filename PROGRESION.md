# Cosecha · progresión del medio (propuesta, 15/12/26)

Pedido del usuario: «la aspiradora se consigue muy rápido y después no avanzás por mucho rato. Faltan herramientas y cosas; queda medio lento y sin motivos para conseguir cosas». También: empezar el nivel 2 (la cueva). El nivel 3 (abrir tu propio club) queda para más adelante.

## Decidido por el usuario (15/12)
- **Las cuatro líneas de cosas nuevas:** manguera y aspersores, bici y cuatriciclo, cotorras y gomera, caño de vacío y dron.
- **Metas:** cuotas de la deuda y encargos, las dos.
- **Cueva:** se abre al terminar la chacra y arranca con un greybox.
- **Blackjack:** hecho el tope de $100.000, la ficha de $25.000 y la vista de arriba con Tab (ROADMAP §8.12).

## Diagnóstico (con `sim/economia.py`, jugador bueno, seed 1)
Las compras no frenan: el bot compra algo cada 10 a 80 s. El problema es que casi todas son **números** (más plantas, Succión 3, Tanque 4, Fertilizante 5) y no **cosas nuevas**.

Cosas nuevas que cambian cómo se juega, en el orden en que llegan:

| Min | Cosa nueva |
|---|---|
| 0:39 | Tijeras |
| 3:17 | Corral de Gasolina |
| 3:49 | Tijera de podar |
| 6:43 | **Aspiradora** |
| 8:44 | Boquilla ancha |
| 12:15 | Corral de Mandarina |
| 16:10 | Curri |
| 16:16 | Zapatillas con resorte |
| 23:02 | Turbina (la única herramienta nueva después de la aspiradora) |

- De 8:44 a 16:10 (más de 7 minutos) entra una sola cosa nueva: el corral de Mandarina. Una persona juega más lento que el bot, así que ese pozo le cae entre el min 12 y el 22, más o menos.
- Después de la aspiradora no aparece ninguna herramienta en la mano hasta la Turbina, que llega 16 min después.
- Justo después de comprar la aspiradora el jugador queda **28 % del tiempo sin nada que cosechar**: las plantas no rebrotan tan rápido como la aspiradora las limpia. Es el momento en que se siente que «no hay nada que hacer».
- Además no hay ningún objetivo a la vista: el único es la segunda zona, de $750.000, que queda lejísimos.

## Propuesta: una cosa nueva cada 2 a 3 minutos
Cada cosa nueva tiene que **verse en el mundo** o **cambiar lo que hacés con las manos**, no solo subir un número. Como pasó con la aspiradora rota en el banco y la tolva del fondo (que gustaron), varias se arreglan o se instalan en el lugar.

| Min (bueno) | Qué | Qué cambia en el juego |
|---|---|---|
| ~8 | **Manguera** (segunda herramienta, tecla 2) | Regás un corral y rebrota el doble de rápido por un minuto y medio (20 s hasta el 23/12). Llena el hueco del 28 % en que hoy no hay nada que hacer. |
| ~10 | **Bicicleta** apoyada en el club (F para subirte) | ×2 de velocidad en el camino; en los corrales te bajás. Es la primera cosa del juego que se maneja. |
| ~12 | **Aspersor** por corral (se instala con E en el corral) | Gira y moja; ese corral rebrota un 30 % más rápido para siempre. Es el Fertilizante con un objeto a la vista. |
| ~15 | **Cotorras y gomera** | Cada tanto baja una bandada a un corral maduro y se come las plantas si no la espantás. Con la gomera (o la aspiradora en reversa) las espantás, y alguna suelta una pluma que vale. Es un evento con apuro, y cotorras hay en cualquier chacra. |
| ~18 | **Caño de vacío** del corral a la tolva | Descargás en la boca del caño, al lado del corral, y no caminás hasta la tolva. Se ve el caño cruzando el campo. |
| ~21 | **Cuatriciclo con zorra** (reemplaza a la bici) | Más rápido y entra a los corrales; la zorra suma tanque. |
| ~23 | **Turbina** (ya existe), con modelo nuevo | La aspiradora cambia de forma: más grande, con la turbina a la vista. |
| ~25 | **Dron** (ya existe, falta el modelo) | Vuela solo y junta los cogollos sueltos y los ladrillos de Curri. |

Para que la aspiradora pese más, se puede correr al min 9 o 10 (sube de $300 a unos $700). La manguera entra en el min 6 o 7, en su lugar, para que no se abra un hueco antes.

### Objetivos a la vista
Hoy la única meta lejana es la segunda zona. Hay dos formas de dar metas, y se pueden combinar:
1. **La deuda con el Gordo en cuotas.** La deuda es el hilo de la historia, así que se puede mostrar como 8 cuotas. Siempre se ve la próxima en el HUD («Cuota 3 de 8 · $4.000»). Cada cuota paga algo: el papel de armar, la llave de la casa, la bici o la bajada a la cueva. La última cuota cierra el nivel 1 y abre la cueva. La historia la escribe el usuario; el mecanismo anda con textos de trabajo.
2. **Encargos del Gordo.** Pedidos cortos con plazo («Traeme 40 de Gasolina en 3 min») que pagan más que la tolva y a veces dan una cosa. Llenan los ratos de números. `CAPITULO2.md` ya los tenía pensados para la cueva; acá se estrenan.

## El nivel 2: la cueva
`CAPITULO2.md` tiene las mecánicas: luz en vez de sol, humedad y moho, ascensor como tolva, encargos y cama. Se propone así:
- **Se abre al terminar el nivel 1**, en reemplazo de «la quebrada» de $750.000 (o con la última cuota de la deuda).
- Tanda 1: un greybox de la cueva y el ascensor de ida y vuelta, para probar escala, recorrido y luz. Para esto no hace falta la historia ni el NPC.

## Orden propuesto
1. Pasar la propuesta a la simulación y ajustar precios, para que la duración siga en ~30 min (bueno) y ~42 (lento).
2. Implementar por tandas, de a dos cosas nuevas por tanda, empezando por manguera y bici, que tapan el pozo del min 8 a 12.
3. Objetivos (cuotas y/o encargos).
4. Cueva: greybox.

## Precios simulados (15/12, `sim/economia.py` con `nuevas=True`; `sim/cosas.py` lista solo las cosas nuevas)
| Compra | Precio | Pide | Efecto en la simulación |
|---|---|---|---|
| Manguera | $150 | tijeras | Rebrote ×0,8 en todo, a cambio del 4 % de tu tiempo (regar) |
| Aspersor del corral *n* | $150 × 3^(n−1): $150 · $450 · $1.350 · $4.050 · $12.150 · $36.450 | manguera | Rebrote ×0,75 en ese corral |
| Bici | $700 | aspiradora | Viaje a la tolva ×1,7 |
| Gomera | $1.500 | corral 3 | Sin ella, desde el corral 3 las cotorras se comen el 15 %; con ella, el 2 %, y las plumas suman un 1,5 % |
| Caño de vacío | $9.000 | corral 4 | Descargás a 5 m de cualquier corral |
| Cuatriciclo | $25.000 | bici | Viaje ×2,5 y tanque ×1,5 |
| Dron | $9.000 | un empleado | Vuelve a la demo; mismo efecto que antes |

La aspiradora sigue en $300; llega más tarde porque antes aparecen la manguera y el primer aspersor. Ningún otro precio cambió.

| | Antes | Ahora |
|---|---|---|
| Fin, jugador bueno | 28,9-29,2 min | 28,1-28,2 min |
| Fin, jugador lento | 42,0-42,2 min | 42,1-43,0 min |
| Pozo sin cosas nuevas, bueno | 304 s (y 211 s en el medio) | 144 s (al final, ahorrando) |
| Pozo sin cosas nuevas, lento | 340 s | 298 s |
| Aspiradora, bueno | 6:43 | 8:35 |

Orden del jugador bueno: tijeras 0:39 · Gasolina 3:17 · podar 3:49 · manguera 4:57 · aspersor 1 5:58 · bolsita 7:22 · aspiradora 8:35 · boquilla 9:48 · bici 11:19 · aspersor 2 13:17 · Mandarina 14:32 · gomera 15:29 · Tostadero 15:51 · Curri 16:30 · paquete 17:23 · resorte 18:10 · Frutilla 18:59 · tanque grande 19:40 · caño 20:22 · turbina 21:05 · Sigma 22:08 · cuatriciclo 22:43 · ladrillo 23:03 · Mono 24:03 · fardo 24:53 · dron 25:44 · fin 28:08.

## Tandas
1. Manguera y aspersores. **Hecha el 15/12** (ROADMAP §8.13, `Build/Riego`).
2. Bici y cuatriciclo. **Postergada** el 15/12, a pedido del usuario. Sin la bici, el sim da fin a los 27 min para el jugador bueno y la gomera a los 14:37.
3. Cotorras y gomera. **Hecha el 15/12** (ROADMAP §8.14, `Build/Cotorras`).
4. Caño de vacío y dron. **Hecha el 15/12** (ROADMAP §8.15, `Build/Cano`).
5. Cuotas de la deuda y encargos del Gordo. **Hecha el 15/12** (ROADMAP §8.16, `Build/Deuda`). Decisiones del usuario: la última cuota cierra la chacra; las cuotas dan historia y el pizarrón; los encargos tienen multa (la mitad del premio, sumada a la cuota).
6. La cueva: greybox y ascensor. **Hecha el 16/12** (ROADMAP §8.17, `Build/Cueva`). Decisiones del usuario: misma escena, abajo de la chacra; hay moho; entra en la demo; el NPC lo escribe él.

## Tanda 5: cuotas y encargos (propuesta del 15/12, implementada: ROADMAP §8.16)
Las dos cosas se equilibran entre sí. Las cuotas sacan plata del medio del juego y los encargos la devuelven, así que el largo total no cambia. Medido con el sim (`economia.py` más una capa de cuotas y encargos, seeds 1 a 5):

| | Fin, jugador bueno | Fin, jugador lento |
|---|---|---|
| Hoy (la quebrada a $750.000) | 28,1-28,2 min | 42,1-43,0 min |
| Solo cuotas | 31,7-32,0 min | 47,5-48,7 min |
| Cuotas y encargos (+20 % de ingreso) | 28,0-28,2 min | 42,8-43,5 min |

### Cuotas de la deuda
- **La deuda es de $750.000**, el precio que hoy tiene la quebrada. La quebrada sale de la tienda y la última cuota cierra la chacra.
- **Son 8 cuotas:** $100 · $200 · $350 · $700 · $2.000 · $8.000 · $30.000 · y el resto, $708.650.
- **Cuándo se pagan:** el jugador bueno paga una cada 3 minutos, más o menos (4:38 · 8:50 · 11:36 · 15:03 · 18:01 · 20:59 · 24:19 · 28:00). El lento, una cada 4 o 5 minutos (9:19 · 15:33 · 19:52 · 24:43 · 30:00 · 34:28 · 38:35 · 43).
- **Cómo se paga:** en el mostrador del Gordo con una tecla, o desde una fila fija arriba de todo en la tienda. Las cuotas no tienen plazo ni castigo: el Gordo apura con frases, nada más.
- **En el HUD** se ve siempre la próxima, con una barra que se llena con la plata que tenés: «Cuota 3 de 8 · $350».
- **Qué da cada cuota:** un texto de historia (de trabajo hasta que escribas los tuyos) y algo a la vista en el club, como una foto o un cuadro en la pared, para que la deuda pagada se vea. Las cuotas 1 a 7 no dan plata ni mejoras, así no tocan la economía. La 8 abre la cueva.

### Encargos del Gordo
- **Qué piden:** una raza que ya tenés y una cantidad que se junta en unos 40 s («Traeme 30 de Gasolina en 2 min»). Se cuentan los cogollos de esa raza que entran a la tolva (o al caño) mientras corre el plazo.
- **Cuándo aparecen:** el primero, después de la aspiradora. Después, uno cada 2 minutos, más o menos. El Gordo lo grita desde el mostrador y queda en el HUD, debajo de la cuota, con el reloj.
- **Qué pagan:** lo de la tolva más un premio que, en el promedio del juego, da el +20 % de ingreso. Esto lo dejé calibrado para que cuotas y encargos sumen cero.
- **Si no llegás:** no perdés nada, solo el premio. El Gordo te lo hace notar.
- Ninguno sale si no tenés la raza ni mientras estás en la casa.

### Lo que tiene que decidir el usuario
1. Si la quebrada se reemplaza por la última cuota, o si se mantiene aparte.
2. Qué da cada cuota: textos y cosas en el club, o también cosas que se usan.
3. Si los encargos tienen castigo cuando no llegás.

## Para el blackjack (pedido del mismo día)
- **Tope más alto:** hoy la mesa va de $10 a $25.000 y la ficha más grande es de $5.000. Al final de la chacra se gana unos $5.000 por segundo, así que el tope queda corto. Propuesta: subir el tope a $100.000 y sumar una ficha de $25.000.
- **Ver bien las cartas:** una vista de arriba con una tecla (Tab), que acerca la cámara sobre el paño.
- Dados de verdad para el brujo (d20 con las 20 caras numeradas, tirados con física y vistos de arriba): para después.
