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
