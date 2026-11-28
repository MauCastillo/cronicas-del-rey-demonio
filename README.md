# Crónicas del Rey Demonio

RPG narrativo isekai para Android, de **Mao Castillo**. Elige una fobia, forma un pacto con un vestigio y recorre cuatro reinos. El dado d20 permite negociar o huir. En combate, los vínculos con tus aliados, los tipos y el orden del equipo deciden cuánto puedes resistir antes de llegar al trono.

- [Portal, instalación y autor](https://maucastillo.github.io/cronicas-del-rey-demonio/)
- [Versiones para Android](https://github.com/MauCastillo/cronicas-del-rey-demonio/releases)
- [Prompt maestro](PROMPT.md)
- [Informe de entrega](ENTREGA.md)

## Proyecto

Abre esta carpeta con **Unity 6000.6.10f1**. La escena de inicio es `Assets/_Project/Scenes/Cronicas.unity`. En el Editor puedes jugar con el cursor. El APK usa controles táctiles en horizontal y requiere Android 8.0 o posterior con CPU ARM64.

| Carpeta | Contenido |
| --- | --- |
| `Assets/_Project/Domain` | Combate, catálogo, d20, progresión, inventario y checkpoints en C# puro |
| `Assets/_Project/Data` | Catálogo JSON y guardado versionado con copia local |
| `Assets/_Project/Presentation` | UI TextMeshPro, cámara Cinemachine, materiales URP, dioramas, retratos y audio |
| `Assets/_Project/Resources` | Todo el contenido que necesita el juego para jugar sin conexión |
| `Assets/_Project/Editor` | Configuración reproducible de escena, fuentes, URP y compilación |
| `Assets/_Project/Tests` | Pruebas de reglas, simulación Monte Carlo e integración PlayMode |
| `Tools` | Linajes, texto de soberanos y generación de contenido original |
| `portal` | Código del portal estático y de la página del prompt publicado |

## Verificación y compilación

En macOS, con Unity y su módulo Android instalados:

```sh
Tools/verify.sh
```

`UNITY_EDITOR` permite indicar otra ruta del ejecutable. Si defines `CENIZA_CAPTURES`, la suite guarda capturas de PlayMode en esa carpeta. Para generar el portal ejecuta `python3 portal/build.py`. Para reconstruir catálogo, retratos y audio usa `python3 Tools/content.py` con Pillow instalado.

Para compilar localmente, configura `CENIZA_KEYSTORE`, `CENIZA_KEYSTORE_PASS`, `CENIZA_KEY_ALIAS` y `CENIZA_KEY_PASS` como variables de entorno y ejecuta:

```sh
"$UNITY_EDITOR" -batchmode -quit -projectPath "$PWD" -buildTarget Android \
  -executeMethod Ceniza.Editor.ProjectBuild.Android -logFile Builds/android.log
```

El APK se genera en `Builds/Android/Cronicas-del-Rey-Demonio.apk`. Conserva la clave de firma si vas a publicar actualizaciones instalables sobre esa versión.

El flujo `Unity y Android` corre EditMode y PlayMode con `UNITY_LICENSE`. Para compilar y publicar una etiqueta `vX.Y.Z` necesita además `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEY_ALIAS` y `ANDROID_KEY_PASS`. Usa un flujo separado para desplegar el portal desde `main`, sin dependencias de Unity.

Los vestigios, soberanos, ilustraciones, geometría y audio fueron creados para este proyecto. Las fuentes Barlow Semi Condensed, Cinzel y Liberation Sans incluyen sus avisos SIL OFL.
