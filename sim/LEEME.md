# Simulación de economía · corrales, razas y venta por mayor

`economia.py` es Python puro (matplotlib solo para el gráfico). Determinista: misma seed, mismo resultado.

```
python economia.py                    # jugador bueno, seed 1: hitos y huecos
python economia.py --todo             # cada compra, con el ingreso y cuánto tiempo sobra al jugador
python economia.py --perfil lento
python economia.py --resumen          # bueno y lento, seeds 1 a 5
python economia.py --grafico curva.png
python economia.py --sin-empleados --resumen
python economia.py --cfg '{"justo_aspi": false, "campo": 300000}' --resumen
```

Si la consola tira `UnicodeEncodeError`, usar `PYTHONIOENCODING=utf-8`.

## Cómo funciona
- **Ingreso en régimen.** Entre compra y compra el ingreso por segundo es constante, así que el reloj salta a la próxima compra.
- **Cada corral rinde** `plantas / rebrote` plantas por segundo. El rebrote es el de la raza × 0,85 por nivel de Fertilizante.
- **El jugador** tiene un ritmo propio en cada corral, en cogollos por segundo. Se calcula con el ciclo completo: cortar o aspirar, moverse entre plantas, ir y volver de la tolva (más lejos en cada corral nuevo) y descargar.
- **Reparto del tiempo:** el jugador lo reparte entre corrales por valor por segundo (mochila fraccional). Si sobra tiempo es porque no hay plantas maduras («ocioso» en `--todo`).
- **Empleados:** cosechan lo que el jugador no llega a levantar, empezando por lo que más vale. No sacan dorado ni corte justo.
- **Cómo compra:** el jugador elige la compra con repago más corto (espera + costo / aumento de ingreso). Mira un paso más adelante para ver si dos compras juntas rinden: más plantas y más ritmo. Las herramientas nuevas y las razas se compran con ganas. La seed agrega ruido a esa decisión.
- **Fin:** la segunda zona se compra apenas alcanza la plata, o cuando esperar por ella es lo más corto.

## Supuestos
- **Plantas por corte (25/12, corrales de 64):** lo nominal de cada escalón (`CORTE_N`: tijeras 2, de podar 4, guadaña 8, aspiradora 6, boquilla 12, turbina 24, ciclón 40) por la parte que entra de verdad (`CORTE_EF`, de 0,5 a 0,9). Medido con `-autoshot-barrido`: un bot que cruza un corral lleno caminando derecho corta de 3,2 plantas por segundo (tijera de podar) a 18 (ciclón). Detalle en la sección del 25/12 de `ECONOMIA.md`.
- **Corte justo:** el bueno acierta el 60 % de las veces y el lento el 30 %. Con `justo_aspi` también vale para la aspiradora: es una propuesta.
- **Venta por mayor:** cada escalón multiplica el precio. Con `mayor_rapido`, que es el valor por defecto, además cada tiro a la tolva lleva un paquete entero, así que la descarga se divide por el tamaño del paquete.
- **Dorado:** 2,5 % ×8, o sea +17,5 % en promedio sobre lo que cosecha el jugador.
- **Lento:** rinde la mitad (eficiencia 0,5), acierta menos y elige peor sus compras.
- **Fuera del modelo:** ganancia offline (solo existe con empleados), fumar (sin premio) y el tiempo de leer la tienda.

## Huecos
- **Entre compras:** cuánto pasa de una compra a la siguiente.
- **Sin nada pagable:** cuánto tiempo no alcanza la plata ni para lo más barato. Es el que importa para la regla de ≤ 90 s en los primeros 10 min y ≤ 3 min después.

## La economía de abajo · `cueva.py`

Línea cueva, 26/12. Simula el nivel 2 (macetas, geodas, vagoneta y hongos) desde que se abre la trampilla, con la chacra ya terminada, hasta tener todo. No toca `economia.py`: toma de ahí el ingreso final de la chacra.

```
python cueva.py                     # jugador bueno con los números de ahora
python cueva.py --todo              # cada compra, con el ingreso y la ronda que hace el jugador
python cueva.py --perfil lento
python cueva.py --cfg antes         # los números de la v0.4
python cueva.py --resumen           # antes y ahora, bueno y lento
python cueva.py --cfg '{"desvelo": 600}'
python cueva.py --tiempos '{"vuelta": 20}'
```

El modelo, los supuestos y los resultados están en `ECONOMIA_CUEVA.md`. Los números de `AHORA` son los de `Macetas.cs`, `Humedad.cs`, `Geodas.cs`, `Hongos.cs` y `Rancho.cs`: si se toca uno, tocar el otro.
