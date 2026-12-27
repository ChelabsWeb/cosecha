# Cosecha · economía de la chacra (propuesta, 10/12/26; rehecha el 14/12/26)

## Rehecha el 14/12: qué cambió en la simulación
Desde el 10/12 se sumaron al juego la tolva del fondo, los 7 empleados con remate y su ritmo, Curri como primer empleado y los bultos. La simulación ahora modela todo eso:
- **Distancias reales** de los corrales a la tolva del club: 12,5 · 20,1 · 27,8 m por par (antes 9 a 24). Y a la del fondo: 21,3 · 13,7 · 6,7 m.
- **Empleados como en `Peones.cs`:** uno por nivel (máx. 7, $250 ×2, Novak el séptimo en $16.000). Curri tira cada planta desde donde está; los demás juntan 3 plantas y caminan hasta el alcance de su remate (Pesci 16 m, Porlán 20, Canabbani 12, Novak 24; James y Bong hasta la tolva, Bong ×1,4). La mejora de ritmo por empleado ($120 × 2^i × 2,2^nivel) entra en las compras.
- **Tolva del fondo:** se probó de $1.500 a $9.000. No mueve el final (±10 s): sirve para caminar menos, no para ganar más. Con **$2.500** el bot la arregla a los 21 min, apenas abre Abuelo Sigma, que es cuando el viaje a la tolva del club se hace largo (27,8 m). Con $6.000 la dejaba para el min 24, con los dos corrales del fondo ya abiertos.

**Resultado:** la duración sigue en objetivo, sin tocar ningún otro precio.

| Perfil | Fin | Entre compras, máx. | Sin nada pagable, máx. |
|---|---|---|---|
| Bueno | 28,9-29,2 min | 83 s antes del min 10 · 124 s después | 12 s · 124 s |
| Lento | 41,9-42,2 min | 233 s · 154 s | 17 s · 3 s |

Hitos del jugador bueno: tijeras 0:39 · Gasolina 3:17 · bolsita 5:20 · aspiradora 7:00 · Mandarina 12:20 · Tostadero 1 13:20 · paquete 15:20 · Curri 16:15 · Frutilla 17:40 · Pepsi 20:00 · Abuelo Sigma 20:00 · tolva del fondo 21:30 · ladrillo 21:20 · Mono con Navaja 22:45 · fardo 24:00 · Novak 25:15 · segunda zona 29:00.

Lo que se ve de nuevo: con las distancias reales, el jugador lento tarda más en arrancar (aspiradora en el min 13). El hueco de 233 s es esperando la aspiradora, pero siempre tiene algo barato para comprar (17 s como mucho sin nada pagable). Si se quiere acortar ese arranque, la palanca es la aspiradora ($300) o acercar el par 1.

Las tablas de abajo siguen siendo las del 10/12 (los precios no cambiaron), salvo la tolva del fondo.

La simulación está en `sim/economia.py` (cómo correrla en `sim/LEEME.md`) y la curva en `sim/curva.png`. Aprobados el 10/12/26 y ya pasados a `Economy.cs` (tests en `Assets/Cosecha/Tests/EditMode/EconomyTests.cs`). En el juego los corrales quedan un poco más lejos de la tolva que en la simulación (12,5 a 27,8 m en vez de 9 a 24).

## Duración
| Perfil | Fin de la chacra | Entre compras, máx. | Sin nada pagable, máx. |
|---|---|---|---|
| Bueno | 28,6 min | 90 s antes del min 10 · 134 s después | 12 s · 134 s (ahorrar para la segunda zona) |
| Lento (rinde la mitad) | 42 min | 146 s · 154 s | 15 s · 3 s |

El objetivo propuesto: unos 30 min para un jugador bueno y unos 42 para uno lento. Las cifras son de las seeds 1 a 5, que varían ±20 s.

## Ritmo (jugador bueno)
| Min | Hito |
|---|---|
| 0:45 | Tijeras |
| 3:15 | Corral 2: Dame Más Gasolina |
| 5:08 | Venta por bolsita |
| 6:30 | Aspiradora |
| 11:46 | Corral 3: Mandarina Tóxica |
| 14:43 | Venta por paquete |
| 17:12 | Corral 4: Cof Cof Frutilla |
| 19:32 | Corral 5: Abuelo Sigma |
| 21:14 | Venta por ladrillo |
| 21:26 | Turbina |
| 23:09 | Corral 6: Mono con Navaja |
| 24:41 | Venta por fardo |
| 28:37 | Segunda zona (fin de la demo) |

Un corral nuevo cada 3 a 6 minutos. Entre corral y corral se compran plantas, mejoras de la herramienta y escalones de venta. Son unas 120 compras en total.

## Precios propuestos
### Razas y corrales
El corral 1 arranca con 8 plantas. Cada corral nuevo viene con 4 y llega hasta 16. Cada planta del mismo corral sale un 17 % más cara que la anterior.

| Raza | Cogollo | Rebrote | Distancia a la tolva | Desbloqueo | Plantas |
|---|---|---|---|---|---|
| Zorrino Default | $1 | 15 s | 9 m | (inicio) | $6 → $18 |
| Dame Más Gasolina | $3 | 22 s | 12 m | $100 | $25 → $141 |
| Mandarina Tóxica | $8 | 28 s | 15 m | $1.200 | $160 → $900 |
| Cof Cof Frutilla | $20 | 32 s | 18 m | $5.000 | $650 → $3.656 |
| Abuelo Sigma | $50 | 36 s | 21 m | $18.000 | $2.400 → $13.498 |
| Mono con Navaja | $120 | 40 s | 24 m | $60.000 | $8.000 → $44.992 |

Cada raza vale entre 2,4 y 3 veces más que la anterior, pero rebrota más lento y queda más lejos de la tolva. Así el corral nuevo siempre conviene, pero los viejos no quedan en cero.

### Venta por mayor
| Escalón | Junta | Precio | Costo |
|---|---|---|---|
| Cogollo | 1 | ×1 | (inicio) |
| Bolsita | 5 | ×1,2 | $150 |
| Paquete | 25 | ×1,5 | $2.500 |
| Ladrillo | 100 | ×2 | $20.000 |
| Fardo | 500 | ×3 | $100.000 |

- **Qué da cada escalón: las dos cosas.**
  - **Más precio.** Multiplica todas las razas a la vez. Reemplaza a la Genética de hoy y le da cuerda al tramo final.
  - **Tiros más rápidos.** Cada tiro a la tolva lleva un paquete entero.
- **Por qué hace falta el segundo efecto:**
  - al final, con el tanque grande de 360, vaciarlo de a un cogollo tarda 12 s, el 41 % del ciclo;
  - con la aspiradora recién comprada, en cambio, la descarga es apenas 1,3 s;
  - la descarga lenta se vuelve tediosa justo cuando el escalón grande se puede pagar.
- **El tiro lleva el paquete visible.** Una bolsita o un fardo que vuelan a la tolva se leen mejor que un chorro de cogollos sueltos.
- **Sin venta por mayor, la chacra pasa de 28,6 a 43 min.** Si el escalón diera solo precio, sin tiros más rápidos, duraría 2 min más.

### Herramientas y mejoras
| Compra | Precio | Cambio |
|---|---|---|
| Tijeras · podar · corte justo · carretilla | $25 · $60 · $40 · $90 | igual |
| Filo (4) | $15 ×1,6 | igual |
| Arreglo de la aspiradora | $300 | antes $400. Desde el 12/12 se paga con E en el banco al costado del club, no en el mostrador |
| Succión (8) · Tanque (8) · Boquilla ancha | $30 ×1,6 · $45 ×1,7 · $150 | igual |
| Tanque grande | $1.800 | antes $600 |
| Turbina | $4.000 | antes $2.000 |
| Zapatillas (5) | $25 ×1,8 | igual |
| Fertilizante (6) | $60 ×1,8 | antes $40 ×1,7 |
| Rinde (3, con la aspiradora) | $700 ×4 | antes $250 ×3 |
| Zapatillas con resorte (pide Zapatillas 1) | $450 | nuevo 11/12: saltás las vallas y caés con envión |
| Tostadero (5) | $500 ×3,2 | nuevo 11/12: +10 % al precio de todas las razas por nivel |
| Empleados (6) | $250 ×2 | 11/12: antes $1.200 ×1,7. Uno por nivel, con nombre |
| Chef Curri (pide 2 empleados) | $5.000 | nuevo 11/12 |
| Dron | $9.000 | fuera de la demo (no tiene modelo) |
| Arreglo de la tolva del fondo | $2.500 | nuevo 12/12, precio fijado el 14/12: se paga con E al lado de la tolva rota, no está en el mostrador. Los corrales del medio y del fondo quedan a 6,7-13,7 m en vez de 20-28 |
| Segunda zona | $750.000 | 11/12: antes $500.000, sube por el Tostadero |

## Qué cambia respecto de `Economy.cs`
- **El precio del cogollo sale de la raza** ($1 a $120), no de la Genética. La Genética desaparece, y con ella `Economy.Varieties` y sus nombres de antes.
- **Rebrote por raza** (de 15 a 40 s), con el Fertilizante encima.
- **Nuevo:** corrales con compra de plantas, desbloqueo de razas y los 4 escalones de venta por mayor.
- **Cambian de precio:** aspiradora, tanque grande, turbina, fertilizante, rinde, empleados, dron y segunda zona (ver la tabla de arriba).
- **Guantes y bolso:** la simulación no los compra, porque la etapa de la mano dura 45 s y conviene ir directo a las tijeras. Sirven como primera compra de práctica.
- **Dorado:** queda igual (2,5 %, ×8).

## Lo que tiene que decidir el usuario
1. **La aspiradora necesita un empujón.**
   - Con el cono de hoy (el bot midió de 1,4 a 2 plantas por aspirada) y con el corte justo solo para las tijeras, comprar la aspiradora baja el ingreso: de $4,18/s a $2,67/s.
   - La propuesta tiene dos partes:
     - que el corte justo también valga con la aspiradora (el anillo ya está);
     - agrandar el cono ×1,5 (la variante que probó el bot).
   - Sin esto, la chacra dura 35,5 min (bueno) y 48 (lento), con un hueco de casi 3 min antes de la aspiradora.
2. **Empleados en la demo** (resuelto el 11/12: entran, a pedido del usuario).
   - La simulación los modela como en `Cuadrilla.cs`: un peón cosecha 3 plantas (3 s cada una, más 0,8 s de caminata) y las lleva a la tolva a 2,4 m/s; Curri cosecha al doble y tira desde donde está.
   - Rinden poco al lado del jugador, porque cosechan lo que el jugador deja. Por eso son baratos: $250 el primero y $5.000 Curri. El bot que compra por rendimiento igual los deja para el final (primer empleado entre el min 16 y el 18 para el bueno; Curri en el 24), pero una persona los compra antes por gusto, y no adelantan el final.
   - Con todo esto la chacra dura **26,6 min (bueno) y 39,5 (lento)**.
3. **Duración:** 28,6 min para el bueno y 42 para el lento. Para alargar o acortar se mueve el precio de la segunda zona y de los corrales 3 a 6.

## 25/12/26 · La chacra a escala grande (todo provisorio)

Los corrales pasaron de 16 a 64 plantas (8 surcos de 8; 384 con los seis abiertos) y las herramientas cortan de a muchas. Con la misma tabla de precios la chacra se terminaba en 11 minutos, así que los precios se reescalaron. **Todos los números de esta sección son provisorios**: salen de `sim/economia.py`, sin probar con gente. En el código están juntos y con nombre en `Economy.cs`, `Deuda.cs`, `Riego.cs`, `Cano.cs`, `Cotorras.cs`, `Peones.cs` y `Tolvas.cs`.

### Qué cambió de escala
| | v0.3.1 | Ahora |
|---|---|---|
| Plantas por corral | 16 (arranca con 8, corral nuevo con 4) | 64 (arranca con 32, corral nuevo con 16) |
| Se compran | de a una planta | de a un surco de 8 |
| Tijeras · de podar · guadaña | 1 · 2 plantas por corte | 2 · 4 · 8 (la guadaña es nueva y corta en abanico) |
| Aspiradora · boquilla · turbina · ciclón | 3 · 5 · 8 plantas por aspirada | 6 · 12 · 24 · 40 (el ciclón es nuevo) |
| Tanque | 40 + 10 por nivel | 160 + 40 por nivel (×3 con el tanque grande: 1.440 al tope) |
| Canasto · carretilla | 30 · 60 | 60 · 150 |
| Empleado | de a una planta, 3 por viaje | manojo de 4, 12 por viaje |
| Bandada de cotorras | 5 | 12 |

Partidas guardadas: las plantas de una partida vieja se pasan en proporción (4 de 16 quedan en 16 de 64). La plata y lo comprado quedan como estaban.

### La regla de los precios
Cada precio de v0.3.1 se multiplicó por un factor que crece con el precio: ×1 hasta $25, cerca de ×2 en los cientos, ×3 en los miles y ×4 a ×5 arriba de $50.000. Después se redondeó a números redondos. El factor se ajustó con un calibrador que busca que cada hito caiga cerca de donde caía en v0.3.1.

| Cosa | v0.3.1 | Ahora |
|---|---|---|
| Guantes · bolso · tijeras | $5 · $12 · $25 | igual |
| Corte justo · tijera de podar · carretilla | $40 · $60 · $90 | $60 · $120 · $180 |
| Guadaña (pide la tijera de podar) | nueva | $150 |
| Arreglo de la aspiradora · boquilla | $300 · $150 | $750 · $300 |
| Tanque grande · turbina | $1.800 · $4.000 | $5.000 · $12.000 |
| Ciclón (pide la turbina) | nuevo | $100.000 |
| Zapatillas con resorte · dron | $450 · $9.000 | $1.200 · $30.000 |
| Manguera · aspersor (×3 por corral) | $150 · $150 | $300 · $300 |
| Gomera · gomera automática | $1.500 · $5.000 | $4.500 · $15.000 |
| Caño de vacío · tolva del fondo | $9.000 · $2.500 | $30.000 · $7.500 |
| Filo (4) | $15 ×1,6 | $15 ×2 |
| Succión (8) · Tanque (8) | $30 ×1,6 · $45 ×1,7 | $35 ×1,8 · $70 ×1,85 |
| Zapatillas (5) | $25 ×1,8 | $25 ×2,25 |
| Fertilizante (6) | $60 ×1,8 | $120 ×1,95 |
| Rinde (3) | $700 ×4 | $2.000 ×4,3 |
| Abono dorado (5) | $400 ×2,5 | $1.000 ×2,7 |
| Tostadero (5) | $500 ×3,2 | $1.500 ×3,5 |
| Empleados (7) | $250 ×2 | $600 ×2,1 |
| Ritmo de un empleado | $120 de base | $250 de base |
| Abrir corral 2 a 6 | $100 · $1.200 · $5.000 · $18.000 · $60.000 | $150 · $4.500 · $20.000 · $90.000 · $300.000 |
| Plantas, corral 1 a 6 | la planta $6 · $25 · $160 · $650 · $2.400 · $8.000 (×1,17) | el surco $13 · $80 · $1.200 · $5.000 · $22.000 · $70.000 (×1,37) |
| Bolsita · paquete · ladrillo · fardo | $150 · $2.500 · $20.000 · $100.000 | $300 · $7.500 · $75.000 · $450.000 |
| La deuda | $750.000 | $4.000.000 |
| Cuotas 1 a 7 (la 8 es el resto) | $100 · $200 · $350 · $700 · $2.000 · $8.000 · $30.000 | $200 · $450 · $900 · $2.000 · $6.000 · $25.000 · $120.000 |

El valor de cada cogollo ($1 a $120), los rebrotes y los multiplicadores de la venta por mayor quedan igual. Los precios de la bici y el cuatriciclo en la simulación son $2.000 y $100.000 (los fija la línea que los hace).

### Duración (seeds 1 a 5)
| Perfil | Fin de la chacra | Entre compras, máx. | Referencia v0.3.1 con el mismo modelo |
|---|---|---|---|
| Bueno | 26,7 min · 139 compras | 74 s antes del min 10 · 106 s después | 28,1 min |
| Lento (rinde la mitad) | 42,5 a 44,3 min · 137 compras | 206 s antes del min 10 · 137 s después | 42,9 min |

El hueco de 206 s del lento es el ahorro para el corral 2 con las tijeras recién compradas; con $150 quedó más corto que con $200 (275 s).

### Ritmo (jugador bueno)
| Min | Hito |
|---|---|
| 0:41 | Tijeras |
| 2:36 | Corral 2: Dame Más Gasolina |
| 3:32 | Tijera de podar |
| 4:06 | Manguera |
| 5:04 | Guadaña |
| 5:20 | Venta por bolsita |
| 6:51 | Aspiradora |
| 7:13 | Boquilla ancha |
| 10:24 | Primer empleado |
| 11:47 | Corral 3: Mandarina Tóxica |
| 15:13 | Venta por paquete |
| 17:26 | Corral 4: Cof Cof Frutilla |
| 17:54 | Turbina |
| 20:20 | Corral 5: Abuelo Sigma |
| 21:02 | Venta por ladrillo |
| 22:28 | Corral 6: Mono con Navaja |
| 23:25 | Venta por fardo |
| 23:36 | Ciclón |
| 26:40 | La última cuota (fin de la chacra) |

Al final de la chacra el jugador bueno gana unos $37.600 por segundo (antes $9.860). Los precios de la cueva se pensaron para el ingreso de antes: quedan 3,8 veces más baratos en proporción.

### Supuestos del modelo
- **Plantas por corte:** de lo nominal entra una parte: tijeras 0,9 · de podar 0,8 · guadaña 0,65 · aspiradora y boquilla 0,5 · turbina 0,55 · ciclón 0,6.
- **Medición del 25/12** (`-autoshot-barrido`, un bot que cruza un corral lleno caminando derecho): tijera de podar 3,2 plantas por segundo · guadaña 4,7 · aspiradora 3,7 · boquilla 5,3 · turbina 10,4 · ciclón 18. El modelo da entre 1,2 y 2 veces eso, porque el jugador barre girando y el bot va derecho.
- **Entre corte y corte** el jugador camina hasta plantas maduras: lo que cortó ocupa un cuadrado de raíz de n plantas de lado, a 1,3 m entre plantas.
- **Empleados:** 3 plantas por parada en promedio (el manojo es de 4) y 12 por viaje.

### Lo que tiene que decidir el usuario
1. **La escala de los números:** deuda de $4.000.000 y cuotas de $200 a $120.000. Si prefiere los números de antes, la otra vía es bajar el valor del cogollo en vez de subir los precios.
2. **La duración:** 26,7 min el bueno y 43 el lento. Para alargarla se suben los corrales 3 a 6: un 30 % más en los cuatro suma un minuto y medio.
3. **Los dos escalones nuevos:** la guadaña ($150, entre la tijera de podar y la aspiradora) y el ciclón ($100.000, al final). Comparten modelo con las tijeras y la aspiradora.
4. **La cueva:** multiplicar sus precios por 3,8 para que pesen lo mismo que antes, o dejarla más accesible.

## 26/12/26 · Vuelta 2 de la chacra: tierra curtida, llamar a la cuadrilla y el corral 2 (todo provisorio)

### Tierra curtida: el premio que queda
Cada corral barrido (dejarlo sin una planta madura, como hasta ahora) suma uno en ese corral y se guarda en la partida. Al pasar cada umbral la tierra de ese corral queda curtida un nivel más y sus cogollos valen un poco más, para siempre.

| Nivel | Barridos en ese corral | Valor de sus cogollos |
|---|---|---|
| 1 | 4 | +4 % |
| 2 | 10 | +8 % |
| 3 | 20 | +12 % |
| 4 | 35 | +16 % |
| 5 (tope) | 55 | +20 % |

- Constantes: `Barrido.CurtidoUmbral` y `Barrido.CurtidoPaso` (las mismas en `sim/economia.py`: `CURTIDO_UMBRAL`, `CURTIDO_PASO`).
- Se multiplica con la venta por mayor y el tostadero. Las razas de la cueva no tienen corral: no cambian.
- El premio de siempre (plantas doradas en el rebrote) sigue igual; este se suma.
- En el simulador el jugador bueno termina con los corrales entre el nivel 2 y el 3 y gana unos 40 segundos (25,8 min contra 26,5 sin el premio). El lento barre poco: llega al nivel 1 en casi todos y gana unos 10 segundos. Es un premio para el que barre, no un atajo.

### Llamar a la cuadrilla
Con **C**, parado en un corral abierto (o pegado a su valla), todos los empleados dejan su zona y vienen a ese corral por 45 segundos. Cuando se van hay que esperar 90 segundos para volver a llamarlos. Constantes: `Llamado.Dura`, `Llamado.Espera`, `Llamado.Cerca`. No cuesta plata. El simulador no lo cuenta: mueve dónde cosechan los empleados, no cuánto.

### El corral 2 sale $100 (salía $150)
El jugador lento pasaba 206 segundos seguidos juntando para el corral 2, el hueco más largo de los primeros diez minutos. Con $100 el hueco más largo del lento queda en 137 segundos (que ya no es el corral 2: es el mismo de después del minuto 10) y el del bueno en 69. La duración casi no cambia: bueno 25,4 a 25,8 min · lento 41,0 a 43,2 min (seeds 1 a 5, ya con la tierra curtida).

### Lo que tiene que decidir el usuario
1. El nombre «tierra curtida» y la escala del premio (+4 % por nivel, tope +20 %).
2. Si llamar a la cuadrilla queda gratis y con tecla, o pasa a ser un objeto del mundo (una campana en la tranquera) o algo que se compra.
3. Si el corral 2 a $100 le cierra, o prefiere bajar el hueco de otra manera.

## 26/12/26 · Corrales de 16 × 16 sobre el mapa de 230 m (todo provisorio)
El usuario aprobó el mapa de 230 m y pidió corrales más grandes. Pasaron de 8 × 8 (64 plantas, 10,9 m) a **16 × 16 (256 plantas, 21,3 m)**, uno cada 36 m.

- **Compra:** de a dos surcos (32 plantas). El corral 1 arranca con 128 y los nuevos con 64: seis compras llenan un corral nuevo.
- **Abrir corral 2 a 6:** $100 · $6.000 · $60.000 · $400.000 · $1.500.000.
- **Primeros dos surcos, corral 1 a 6:** $20 · $130 · $2.000 · $16.000 · $100.000 · $400.000 (×1,37 cada compra).
- **Alcances:** aspiradora 8 plantas, boquilla 16, turbina 32, ciclón 64 (un cuarto de corral).
- **Duración en el simulador:** bueno 24,3 a 24,4 min · lento 41,5 a 42,7 min. Con el mapa anterior daba 25,4 a 25,8 y 41,0 a 43,2. Al final el jugador compró entre 900 y 1.000 de las 1.536 plantas.
- **Partidas viejas:** `GameState.MigrarPlantas` pasa en proporción las de 16 y las de 64 plantas por corral.

## 26/12/26 · Las metas de cogollos (todo provisorio)
Cada meta paga el **10 % de todo lo que ganaste hasta ahí** (`Metas.Parte`; en el simulador, `METAS_PARTE`).

| Meta | Jugador bueno | Premio | Jugador lento | Premio |
|---|---|---|---|---|
| 100 | 1:57 | $12 | 3:55 | $12 |
| 250 | 3:47 | $64 | 7:51 | $64 |
| 500 | 5:31 | $159 | 10:54 | $163 |
| 1.000 | 7:31 | $385 | 15:15 | $386 |
| 2.500 | 10:08 | $1.056 | 19:34 | $1.018 |
| 5.000 | 13:04 | $3.011 | 24:42 | $3.100 |
| 10.000 | 15:42 | $11.582 | 29:02 | $11.184 |
| 25.000 | 18:42 | $80.281 | 33:28 | $79.582 |
| 50.000 | 21:05 | $453.669 | 36:58 | $500.312 |

(Seed 1. En el juego el premio va redondeado a dos cifras.)

- **Duración con las metas** (seeds 1 a 5): bueno 22,9 a 23,1 min · lento 39,3 a 40,4. Sin metas daba 24,3 a 24,4 y 41,5 a 42,7: la chacra se acorta 1,3 y 2,2 minutos. Para volver a lo de antes, bajar el premio al 5 % recupera la mitad, o subir los corrales 3 a 6.
- **Lo que se probó y no va:** pagar una parte de los cogollos del tramo al precio de la mejor raza. Con el 25 %, la meta de 50.000 pagaba $3,6 M, casi la última cuota entera.

## 26/12/26 · El acoplado y el precio del cuatri (todo provisorio)
- **Corrección del simulador:** a los empleados les contaba el caño de vacío, que es solo tuyo (y del dron). Sin eso el jugador bueno tarda 23,2 a 23,3 min (daba 22,9 a 23,1) y el lento 39,3 a 40,3 (39,2 a 40,4).
- **Cuatriciclo: de $100.000 a $20.000.** Con el precio viejo llegaba después que el caño y casi no cambiaba nada.
- **Acoplado: $50.000**, 5.000 cogollos, y lo que se vuelca paga ×1,2 (`Acoplado.Costo`, `Cap`, `Premio`; en el simulador, `aco_cap`, `aco_premio` y el precio en `UNICAS`).

| | Bueno | Lento |
|---|---|---|
| Cuatriciclo | 14:49 a 15:03 | 27:31 a 28:52 |
| Acoplado | 16:29 a 16:44 | 32:09 a 33:07 |
| Caño de vacío | 17:31 a 17:38 | 31:39 a 32:36 |
| Fin de la chacra | 23,2 a 23,3 min | 39,6 a 40,6 min |

- **Cuánto rinde tenerlo:** en el minuto 16 del bueno, unos 28 % más por segundo; con el caño ya comprado, entre 2 y 16 %. En el lento, entre 26 y 43 % antes del caño y entre 4 y 15 % después.
- **Supuestos sin medir con gente:** 8 segundos entre estacionar y volcar, y que el acoplado está siempre en el corral que más rinde.
- **Lo que se probó y no va:** sin el premio del 20 %, después del caño no servía para nada (×1,00).

## 26/12/26 · Los tiempos medidos y los corrales 3 y 4 más baratos (todo provisorio)
Hasta acá el simulador contaba los viajes en línea recta y sin demoras. Se midió en el juego con un bot (`-autoshot-mapa` y `-autoshot-mapa-peones`) y se corrigió `sim/economia.py`:

| | Se suponía | Medido |
|---|---|---|
| Lo que un viaje tarda de más que la distancia: a pie, bici, cuatri | 0 s | 3,0 · 6,3 · 5,4 s (`man_pie`, `man_bici`, `man_cuatri`) |
| Volcar el acoplado y volver a estacionarlo | 8 s | 13,5 s (`aco_maniobra`) |
| El tiro del Chef Churri, con el festejo | 0,62 s | 3,2 s |
| El remate de los demás, con el festejo | 0,7 s | de 3,1 a 5,8 s (`REMATE`) |
| Caminata de un empleado entre dos paradas | 0,8 s | 1,25 s |

Con eso el simulador da lo mismo que el juego: los empleados, con menos de 15 % de diferencia en casi todos los corrales (en el 1, 17 %; en el 6 sin el pistaccio del camino, 30 %); los viajes, a menos de 2 segundos. El resorte de las zapatillas ahora acorta solo el viaje a pie: arriba de un vehículo no se salta.

- **Qué pasaba con los precios de antes:** la chacra duraba 26,1 a 26,2 min (bueno) y 46,1 a 47,2 (lento), y el lento pasaba 7 minutos y medio sin nada nuevo antes del corral 3.
- **Corral 3: de $6.000 a $4.000. Corral 4: de $60.000 a $45.000** (`Economy.Desbloqueo`).

| | Bueno | Lento |
|---|---|---|
| Corral 3 | 11:37 a 12:14 | 23:18 a 25:00 |
| Cuatriciclo | 16:16 a 16:22 | 31:20 a 33:07 |
| Corral 4 | 18:01 a 18:13 | 34:41 a 35:51 |
| Caño de vacío | 18:24 a 18:36 | 35:14 a 36:16 |
| Acoplado | 18:47 a 19:00 | 36:09 a 37:11 |
| Fin de la chacra | 24,9 a 25,1 min | 44,1 a 45,1 min |
| Lo más largo sin nada nuevo | 164 s | 333 s |

- **Cuánto rinde cada cosa al comprarla:** acoplado 39 % más por segundo, caño entre 31 y 47 %, cuatri entre 10 y 19 %, bici 2 %. La bici es comodidad: recién le gana a caminar cuando el pistaccio está a más de 20 metros.
- **Las zapatillas con resorte ya no las compra el simulador** ($1.200): con la bici, ir a pie casi nunca conviene. Quedan como gusto.
- **Lo que se probó y casi no cambia:** el pistaccio del camino a $4.000, y los empleados caminando a 3,2 m/s (0,1 a 0,3 min).
- **Supuesto sin medir con gente:** el bot maneja derecho y no se distrae; una persona va a tardar algo más.
