# Música provisoria · licencias

Música temporal hasta que esté la definitiva, que compone el autor del juego. Del 01 al 07: todo es CC0 (dominio público), salvo la 01, que es propia. Ninguna pide atribución; igual se nombra a cada autor por cortesía. La licencia se verificó en la página de OpenGameArt el 11/12/26.

Del 08 al 11 (reggae, agregados el 25/12/26 a pedido): son de Kevin MacLeod y están bajo **CC BY 4.0, que sí pide atribución**. El crédito va abajo, en el `README.md` del repositorio y en `CREDITOS.txt`, que viaja al lado del ejecutable; en el juego, la radio nombra tema y autor cada vez que cambia. La licencia se verificó el 25/12/26 en el catálogo de incompetech.com (`pieces.json`, campo `license`).

| Archivo | Tema | Autor | Licencia | Fuente |
|---|---|---|---|---|
| 01_milonga_cosecha.ogg | Milonga de Cosecha | hecha para el juego (`cosecha-assets/musica/milonga.py`, guitarra sintetizada) | propia | — |
| 02_etirwer.ogg | Etirwer (Looped) | Kistol | CC0 | https://opengameart.org/content/etirwer |
| 03_a_small_fire_will_do.ogg | A Small Fire Will Do (Calming Loop) | Trex0n | CC0 | https://opengameart.org/content/a-small-fire-will-do-calming-loop |
| 04_aimless_autumn.ogg | Aimless Autumn | Icerider007 | CC0 (o OGA-BY 4.0) | https://opengameart.org/node/157961 |
| 05_sunset_plains.ogg | Sunset Plains | Yoiyami | CC0 | https://opengameart.org/node/182253 |
| 06_balance.ogg | Balance | Komiku (Loyalty Freak Music) | CC0 | https://opengameart.org/node/82431 |
| 07_wooden_inn.ogg | Wooden Inn | Indieteur | CC0 | https://opengameart.org/node/91973 |
| 08_montego.ogg | Montego | Kevin MacLeod | CC BY 4.0 | https://incompetech.com/music/royalty-free/music.html (ISRC USUAN1100808) |
| 09_maccary_bay.ogg | Maccary Bay | Kevin MacLeod | CC BY 4.0 | https://incompetech.com/music/royalty-free/music.html (ISRC USUAN1500019) |
| 10_gonna_start.ogg | Gonna Start | Kevin MacLeod | CC BY 4.0 | https://incompetech.com/music/royalty-free/music.html (ISRC USUAN1400001) |
| 11_easy_jam.ogg | Easy Jam | Kevin MacLeod | CC BY 4.0 | https://incompetech.com/music/royalty-free/music.html (ISRC USUAN1100245) |

## Créditos que pide la licencia (CC BY 4.0)

"Montego", "Maccary Bay", "Gonna Start" y "Easy Jam", de Kevin MacLeod (incompetech.com).
Con licencia Creative Commons: Atribución 4.0. https://creativecommons.org/licenses/by/4.0/

Cambios sobre los originales: pasados de MP3 a Ogg Vorbis y con el volumen bajado para emparejarlos con el resto (Montego −5,8 dB, Maccary Bay −2,7 dB, Gonna Start −4,9 dB, Easy Jam sin cambio).

## Cómo se suma un tema

Un `.ogg` en esta carpeta con un número adelante (`12_nombre.ogg`): la radio los toma en orden de nombre de archivo al armar la escena. El nombre que se muestra sale de la tabla `TemasNombre` de `SceneBuilder.cs`; si el tema no figura ahí, se muestra el nombre del archivo. Conviene que queden cerca de −18 LUFS, como los demás.
