# Informe de entrega

**Crónicas del Rey Demonio**, RPG isekai para Android de Mao Castillo.

- [Portal de GitHub Pages](https://maucastillo.github.io/cronicas-del-rey-demonio/)
- [Repositorio](https://github.com/MauCastillo/cronicas-del-rey-demonio)
- [Versión 1.0.0](https://github.com/MauCastillo/cronicas-del-rey-demonio/releases/tag/v1.0.0)

## Juego y arquitectura

Una partida empieza con tres fobias y tres posibles compañeros iniciales. Las rutas recorren cuatro reinos 3D. El soberano se fija al crear la travesía y cambia el contenido de cada encuentro y epitafio. Las decisiones alteran la confianza, la dificultad efectiva de las negociaciones y los diálogos de entrada en combate. El sistema conserva los capítulos, insignias y registros del bestiario entre partidas.

El juego usa 280 vestigios originales, 90 linajes de tres etapas y diez soberanos. Incluye 840 líneas base distintas, 2.800 reacciones específicas ante soberanos, ocho categorías de respuestas del jugador con diez versiones cada una y 40 epitafios de hasta 124 caracteres. La geometría 3D facetada se genera localmente con seis siluetas, variaciones por especie, texturas nativas URP y dos paletas. Los retratos dibujados se empaquetan en 28 atlas. El catálogo, el audio y los recursos visuales se incluyen en el APK.

- `Ceniza.Domain` contiene las reglas, el estado de expedición, el generador reproducible y el motor de combate. El ensamblado se compila como C# puro.
- `Ceniza.Data` carga el catálogo JSON local y guarda la travesía, el equipo, la tirada pendiente y el perfil en `Application.persistentDataPath`.
- `Ceniza.Presentation` integra Cinemachine, TextMeshPro, Safe Area, el diorama, los combatientes, niebla y partículas URP, el icosaedro numerado y el AudioMixer.
- El portal estático enlaza al APK, muestra capturas de PlayMode, publica el prompt maestro en HTML y Markdown y enlaza a las redes del autor.

## Pruebas en Unity 6000.6.10f1

| Suite | Correctas | Fallidas |
| --- | ---: | ---: |
| EditMode | 24 | 0 |
| PlayMode | 3 | 0 |

EditMode comprobó estructuras de datos, tabla elemental, daño por fobia, probabilidades discretas, tiradas d20, experiencia, evolución, guardado con copia, checkpoints y códice. PlayMode comprobó pulsaciones mediante el raycast de la interfaz, el dado con 20 caras, la niebla, texturas `_BaseMap`, anclaje al suelo, ejecución de un turno y ajustes de audio. Se revisaron cinco capturas a 1600 × 900.

### Monte Carlo de combate

El simulador ejecuta el mismo cálculo de daño, tabla de impacto e intercambio de turnos que el juego. Cada prueba muestrea tres aliados, rivales del bioma y fobias. Ambos bandos seleccionan su mejor movimiento por daño esperado. Las vidas consumidas suman las fracciones de PV perdidas en los tres aliados, incluso en derrotas.

| Reino | Objetivo | Vidas consumidas | Victorias |
| --- | ---: | ---: | ---: |
| Bosque de los Susurros Marchitos | ≥ 1,50 | 1,5451 | 18.147 / 20.000 |
| Páramo de Escarcha Silenciosa | ≈ 2,00 | 2,0515 | 13.686 / 20.000 |
| Ciudadela de Ceniza y Obsidiana | ≈ 2,33 | 2,3163 | 10.527 / 20.000 |

En una simulación adicional desde el prólogo, 38 de 40 travesías vencieron al soberano y desbloquearon su crónica. El agente de prueba optimiza la alineación antes de cada encuentro. En 40.000 encuentros del primer reino se observaron 3.987 evolucionados, 5.939 variantes singulares y 17.773 hembras entre 35.513 especímenes con ambos géneros posibles. El rasgo obsesivo apareció en 3.002 de 36.698 encuentros ordinarios y 1.092 de 3.302 encuentros con hembras singulares.

## APK de Android

Compilación release de Unity completada con **0 errores**. El archivo pesa **35 268 807 bytes** y la firma APK Scheme v2 fue verificada con `apksigner`. El manifiesto confirma la arquitectura ARM64, Android mínimo API 26, target API 36 y orientación `userLandscape`.

SHA-256: `4ce9fe7bc0069f0a2ef505f14ab577347729ce0fb3029e08896aedf2472c2bc1`

## Alcance y verificación pendiente

El bestiario, los soberanos y los recursos son originales. Por ello, el APK usa contenido nativo local y la implementación prescinde del pipeline glTFast y de las APIs de franquicia del prompt. El diseño usa las relaciones de aspecto del lienzo y el área segura de Unity. La usabilidad táctil, el rendimiento y la medida física de las zonas de toque requieren pruebas en móviles representativos. La demo WebGL queda fuera de esta versión.

El workflow de Pages se ejecuta en GitHub. Unity y Android requieren `UNITY_LICENSE` y, para firmar compilaciones futuras en CI, los secretos del almacén de claves descritos en el [README](README.md). La clave de la primera versión se generó y se conserva localmente fuera del repositorio.
