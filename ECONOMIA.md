# Cosecha · economía de la chacra (propuesta, 10/12/26)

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
| 5:08 | Venta por puñado |
| 6:30 | Aspiradora |
| 11:46 | Corral 3: Mandarina Tóxica |
| 14:43 | Venta por bolsita |
| 17:12 | Corral 4: Cof Cof Frutilla |
| 19:32 | Corral 5: Abuelo Sigma |
| 21:14 | Venta por paquete |
| 21:26 | Turbina |
| 23:09 | Corral 6: Volver al Mono |
| 24:41 | Venta por frasco |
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
| Volver al Mono | $120 | 40 s | 24 m | $60.000 | $8.000 → $44.992 |

Cada raza vale entre 2,4 y 3 veces más que la anterior, pero rebrota más lento y queda más lejos de la tolva. Así el corral nuevo siempre conviene, pero los viejos no quedan en cero.

### Venta por mayor
| Escalón | Junta | Precio | Costo |
|---|---|---|---|
| De a uno | 1 | ×1 | (inicio) |
| Puñado | 5 | ×1,2 | $150 |
| Bolsita | 25 | ×1,5 | $2.500 |
| Paquete | 100 | ×2 | $20.000 |
| Frasco | 500 | ×3 | $100.000 |

- **Qué da cada escalón: las dos cosas.**
  - **Más precio.** Multiplica todas las razas a la vez. Reemplaza a la Genética de hoy y le da cuerda al tramo final.
  - **Tiros más rápidos.** Cada tiro a la tolva lleva un paquete entero.
- **Por qué hace falta el segundo efecto:**
  - al final, con el tanque grande de 360, vaciarlo de a un cogollo tarda 12 s, el 41 % del ciclo;
  - con la aspiradora recién comprada, en cambio, la descarga es apenas 1,3 s;
  - la descarga lenta se vuelve tediosa justo cuando el escalón grande se puede pagar.
- **El tiro lleva el paquete visible.** Una bolsita o un frasco que vuelan a la tolva se leen mejor que un chorro de cogollos sueltos.
- **Sin venta por mayor, la chacra pasa de 28,6 a 43 min.** Si el escalón diera solo precio, sin tiros más rápidos, duraría 2 min más.

### Herramientas y mejoras
| Compra | Precio | Cambio |
|---|---|---|
| Tijeras · podar · corte justo · carretilla | $25 · $60 · $40 · $90 | igual |
| Filo (4) | $15 ×1,6 | igual |
| Arreglo de la aspiradora | $300 | antes $400 |
| Succión (8) · Tanque (8) · Boquilla ancha | $30 ×1,6 · $45 ×1,7 · $150 | igual |
| Tanque grande | $1.800 | antes $600 |
| Turbina | $4.000 | antes $2.000 |
| Zapatillas (5) | $25 ×1,8 | igual |
| Fertilizante (6) | $60 ×1,8 | antes $40 ×1,7 |
| Rinde (3, con la aspiradora) | $700 ×4 | antes $250 ×3 |
| Empleados (6) · Dron | $1.200 ×1,7 · $9.000 | antes $300 ×1,6 · $2.500 |
| Segunda zona | $500.000 | antes $15.000 |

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
2. **Empleados en la demo.**
   - Con ellos o sin ellos, la chacra dura lo mismo (28,5 contra 28,6 min). El jugador cosecha casi todo, y el primero recién se compra en el min 21 o 22.
   - La propuesta: dejarlos para el punto 6 del roadmap (empleados con personaje), junto con el ingreso offline, que depende de ellos.
3. **Duración:** 28,6 min para el bueno y 42 para el lento. Para alargar o acortar se mueve el precio de la segunda zona y de los corrales 3 a 6.
