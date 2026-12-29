# Cosecha

Te endeudaste con el club. El Gordo dice que la deuda se paga cosechando.

Prototipo en Unity, solo para Windows.

## Jugar

1. En **Releases**, a la derecha de esta página, bajá el `.zip` de la última versión.
2. Descomprimilo entero en una carpeta. Si abrís el juego desde adentro del zip, no anda.
3. Abrí `Cosecha.exe`. La primera vez Windows puede mostrar «Windows protegió tu PC»: tocá **Más información** y después **Ejecutar de todas formas**.

### Actualizar

El juego no se actualiza solo. Bajá el `.zip` de la versión nueva, borrá la carpeta vieja del juego y descomprimí la nueva en su lugar (no la descomprimas encima de la anterior).

La partida se conserva: está guardada aparte, en `%USERPROFILE%\AppData\LocalLow\Chelabs\Cosecha`. Para empezar de cero, borrá `cosecha-v1.json` de esa carpeta.

### Controles

| Acción | Tecla |
|---|---|
| Caminar | W A S D |
| Manejar el bote al llegar (acelerar, frenar, correrlo) | W S · A D |
| Primera o tercera persona | V |
| Mirar | Mouse |
| Saltar | Espacio |
| Cosechar | Clic izquierdo |
| Tirar a la tolva | Clic derecho |
| Mostrador, locales, tablero, pasarle el porro a un empleado, subir y bajar de la bici, el cuatri o la vagoneta, partir geodas | E |
| Timbre o bocina (arriba de la bici o del cuatri) | Espacio |
| Montacargas: ir a la otra parada | H |
| Juntar hongos con la canasta | Clic izquierdo apretado, o F |
| Vender por la jaula del montacargas | R |
| Fumar | G |
| Llamar a los empleados · ver la cuadrilla | C · Tab |
| Sonido (música y efectos) | M |
| Radio del mostrador: otro tema · apagarla o prenderla (parado enfrente, mirándola) | E · R |
| Otro tema desde cualquier lado | N |
| Herramienta, manguera, gomera (cuando las tenés) | 1 2 3 |
| Saltear el viaje en bote o el tutorial | T |
| Panel de pruebas (desbloquear cosas para testear) | F1, o «admin» en la pausa |
| Pausa | Esc |

## Proyecto

- Unity, versión en `ProjectSettings/ProjectVersion.txt`.
- Código en `Assets/Cosecha/Scripts` y tests en `Assets/Cosecha/Tests`.
- Documentos de diseño: `ROADMAP.md`, `ECONOMIA.md`, `PROGRESION.md`, `UI_DESIGN.md`, `CAPITULO2.md`.
- Licencias de la música en `Assets/Cosecha/Audio/Musica/LICENCIAS.md`.
- Música provisoria. El reggae de la radio es de Kevin MacLeod (incompetech.com): "Montego", "Maccary Bay", "Gonna Start" y "Easy Jam", con licencia [Creative Commons Atribución 4.0](https://creativecommons.org/licenses/by/4.0/). El resto es de dominio público (CC0) o propio. La lista entera está en `CREDITOS.txt`.
