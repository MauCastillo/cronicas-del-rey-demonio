PROMPT MAESTRO — PokeIsekai: Crónicas del Rey Demonio (Unity Autonomous Game Build)
Rol del Agente: Actúa como Arquitecto de Videojuegos Senior en Unity (C# / URP), Diseñador Narrativo, Especialista en Balance Matemático y DevOps de CI/CD. Tu objetivo es diseñar, implementar, verificar con pruebas automatizadas, compilar y preparar para despliegue un videojuego completo y jugable en Unity, siguiendo un flujo autónomo de principio a fin y aplicando principios de Clean Architecture, Craft Game Floors (arte coherente, game feel, audio, UI/UX) y Gamificación.

1. Visión del Juego, Tono Oscuro y Estética
Construye un RPG Narrativo Isekai Roguelite de Fantasía Madura para Teléfonos Móviles en Orientación Horizontal (Landscape) en Unity (Mobile-First, Android .apk, bloqueo LandscapeLeft / LandscapeRight y diseño 100% táctil con Screen.safeArea) que combine:

Foco Principal en la Narrativa y Libertad Creativa: Historia oscura, adulta y ramificada donde el mundo, los diálogos y los carteles se reescriben según el Rey Demonio activo. Tienes total libertad creativa en la escritura para que los diálogos se sientan vivos, dinámicos y que cada encuentro Pokémon sea una experiencia narrativa única.
Mapa Overworld en 3D estilo Super Mario World con detalles ambientales: Un mundo diorama en 3D con 4 Reinos/Biomas con nombres propios (nunca llamados genéricamente "Fases"), repletos de detalles decorativos del entorno (cascadas, árboles, ruinas, puentes, nieve, lava, castillos 3D, carteles-epitafio 3D y banderas 3D del color elemental de cada encuentro), evocando un mundo visualmente vibrante en la superficie pero roto y desolado en su trasfondo (contraste estilo Made in Abyss / Darkest Dungeon).
Novela Visual Narrativa Oscura y Adulta: Conversaciones crudas, psicológicas y moralmente ambiguas antes de cada encuentro, con historias pre-escritas y personalidad dinámica condicionada por el Rey Demonio de la partida.
Sistema de Dado del Destino (d20) estilo Baldur's Gate: Tiradas de Persuasión, Engaño e Intimidación para reclutar sin pelear, y tiradas de Huida tras una derrota, con bonificadores acumulables.
Combate Clásico por Turnos con Ataques por Partículas: Tabla elemental oficial, equipo activo de hasta 3 criaturas, ataques ejecutados visualmente mediante sistemas de partículas elementales (ej. Agua → partículas azules, Fuego → llamas rojo-naranja, Planta → hojas verdes, Fantasma → bruma púrpura), resolución de impacto con varianza estilo Baldur's Gate, ganancia de XP, evoluciones y mejoras de estadísticas.
Dirección Narrativa: Historia Oscura y Adulta (Dark Isekai)
Premisa: El protagonista no es invocado como un héroe elegido, sino arrojado como una pieza descartable a un mundo agonizante, fracturado por el reinado del Rey Demonio Legendario. Las aldeas sobreviven entre cenizas, rencores y pactos desesperados.
Temas Maduros y Psicológicos: Trauma, culpa del sobreviviente, desconfianza, manipulación emocional, dependencia enfermiza, el peso moral de someter aliados mediante engaño o intimidación, y el desgaste mental de morir una y otra vez frente al Rey Demonio.
Tono de Escritura: Evita diálogos infantiles o genéricos. Toda la escritura (prólogo, novela visual, carteles, batallas y burlas de derrota) debe tener una narrativa estilo cómic, cínica o psicológicamente perturbadora, con consecuencias emocionales reales en la relación con tu equipo.
Atmósfera Visual y Sonora: Interfaz oscura con acentos góticos/carmesí/neón apagado según bioma, cuadros de diálogo estilizados como viñetas y bocadillos de cómic, música melancólica/opresiva que escala en tensión hacia el Reino Final (Ciudadela de Ceniza y Obsidiana) y efectos sonoros contundentes.
Catálogo Curado de 280 Pokémon y Modelos 3D (Pokemon-3D-api)
Roster de 280 Pokémon: No es necesario descargar toda la Pokédex de la API; selecciona y cura un catálogo fijo de 280 Pokémon bien balanceados que cubran:
Líneas evolutivas completas (Etapa 1 → Etapa 2 → Etapa Final) para que el sistema de evolución a 100 XP y el 10% de encuentros evolucionados en el Reino Inicial (Reino Escondido en las Profundidades) funcionen con variedad real.
Cobertura de todos los biomas de los 4 Reinos (Agua, Planta/Bosque, Fuego/Volcán, Hielo/Nieve, Roca/Tierra, Eléctrico, Siniestro, Fantasma, Bicho, Veneno, Psíquico, Dragón, Acero, etc.) y de las 3 fobias (Oscuridad, Insectos/Bichos, Muerte).
Un pool curado de máximo 10 Pokémon Legendarios (incluyendo al menos 5 Hembra —por ejemplo Latias, Cresselia, Enamorus, Ogerpon y Heatran [Hembra]—, al menos 1 Macho y al menos 1 Sin Género, con tipos elementales distintos) como candidatos para el Rey Demonio.
Variante Shiny (15%) y Género (50/50): Todo encuentro tiene un 15% de probabilidad de aparecer en su versión Shiny (textura/material shiny + destello visual al aparecer y en combate). Para toda especie cuyo sexo pueda elegirse (no restringida a género único ni sin género), el género se determina con 50% Macho / 50% Hembra.
Modelos 3D con Texturas + Arte 2D Moderno en Vistas 2D:
En escenas 3D (combates y encuentros con el Rey Demonio): Utiliza modelos 3D con sus texturas y materiales URP correctamente cargados (nunca mallas grises, negras o sin textura) obtenidos desde https://github.com/Pokemon-3D-api, con iluminación dramática y niebla volumétrica/atmosférica URP adaptada al tono oscuro y variantes Shiny.
Pipeline Técnico Obligatorio para Pokemon-3D-api en Unity (glTFast + URP):
Pre-procesamiento Offline de los .glb (evitar fallos de Draco/WebP/Sparse): Los modelos de Pokemon-3D-api/assets (models/opt/regular/ y models/opt/shiny/) usan compresión KHR_draco_mesh_compression, texturas EXT_texture_webp, KHR_materials_pbrSpecularGlossiness y accessors sparse en JOINTS_0/WEIGHTS_0 que hacen fallar a com.unity.cloud.gltfast estándar (Could not provide data for accessor o texturas invisibles). Antes de empaquetar en StreamingAssets/Models3D/, transcodifica todos los .glb con gltf-transform + draco3dgltf + sharp a glTF 2.0 puro: decodifica Draco, convierte metalRough(), re-codifica todas las texturas WebP a PNG estándar (256×256), convierte todo accessor sparse a denso (setSparse(false)) y elimina esas extensiones para garantizar Load() == true al 100%.
Conversión de Materiales glTFast a Universal Render Pipeline/Lit: glTFast instancia sus materiales con Shader Graphs/glTF-pbrMetallicRoughness, cuya textura difusa se almacena en baseColorTexture (y color en baseColorFactor), no en _BaseMap ni _MainTex. Al instanciar en Unity, extrae baseColorTexture (con fallback a _BaseMap/_MainTex) y baseColorFactor, crea materiales nativos Universal Render Pipeline/Lit con _BaseMap asignado, _Metallic bajo (~0.04), _Smoothness moderado (~0.28) y un _EmissionMap = diffuseTex + _EmissionColor suave (~0.22–0.30, o dorado en Shiny) para que las texturas no se vean negras bajo niebla oscura. Activa también updateWhenOffscreen = true en todo SkinnedMeshRenderer.
Normalización Proporcional de Escala y Anclaje al Suelo al Iniciar Combate: Los .glb de Pokemon-3D-api tienen escalas heterogéneas (centímetros, decímetros o metros, con nodos raíz escalados y alas/colas largas que distorsionan Renderer.bounds en el primer frame). Para evitar dimensiones desproporcionadas entre aliado y enemigo:
Mide los bounds reales tras sincronizar transforms y hornear/evaluar la malla (SkinnedMeshRenderer.BakeMesh o MeshFilter.sharedMesh.bounds transformados, nunca Renderer.bounds sin actualizar), ignorando huesos auxiliares vacíos.
Calcula la escala combinando altura visual (bounds.size.y) y un límite máximo de envergadura (maxSpan) (para que Pokémon anchos o alargados como Charizard o Giratina no se encojan demasiado al dividir por max(x, y, z)), aplicando alturas objetivo coherentes por etapa (ej. Etapa 1 ~1.55 m, Etapa 2 ~1.95 m, Etapa 3 ~2.35 m, Rey Demonio ~3.0 m) y acotando la escala final para que ambos combatientes encajen proporcionados sobre sus plataformas sin tapar el HUD.
Recalcula los bounds después de escalar y centra en XZ con bounds.min.y exactamente apoyado sobre la plataforma (y = anchor.position.y).
En todas las vistas 2D (tarjetas estilo Pokédex Grid, retratos de diálogo, selector de iniciales, equipo, bestiario y Libro de Crónicas): Utiliza las imágenes 2D más nuevas y de mayor resolución de cada Pokémon (arte oficial moderno / official-artwork / home de PokeAPI, con su versión Shiny correspondiente), acompañando siempre los textos y nombres de los Pokémon con su imagen visual clara.
Música, Sonidos y Recursos Sin Copyright (CC0 / Royalty-Free): Tienes total libertad para descargar e integrar música (BGM), efectos de sonido (SFX), fondos, iconos y texturas desde recursos gratuitos y libres de derechos de autor (CC0 / Royalty-Free) —como Freesound (CC0), Kenney.nl, OpenGameArt, Pixabay o Mixkit—, así como combinarlos o sintetizar audio procedural propio e incluirlos directamente en Assets/Resources/Audio/ para enriquecer la atmósfera visual y sonora.
Resiliencia Offline: Todo modelo 3D y metadato remoto (Pokemon-3D-api / PokeAPI) debe contar con caché local persistente y el catálogo curado de los 280 Pokémon embebido offline (Resources/ o StreamingAssets/) para que el juego arranque y sea 100% jugable sin conexión a internet.
2. Inicio de Partida: Fobias, Elección de Inicial y Semilla del Rey Demonio
2.1 Selección de Fobia del Jugador
Al iniciar una nueva partida, el prólogo Isekai pregunta al jugador a qué le tiene miedo, ofreciendo 3 opciones:

Oscuridad → Tipos asociados: Dark (Siniestro), Ghost (Fantasma).
Insectos / Bichos → Tipo asociado: Bug (Bicho).
Muerte → Tipos asociados: Ghost (Fantasma), Poison (Veneno), Dark (Siniestro) con temática espectral/mortal.
Regla mecánica:

Cada ataque ejecutado por un Pokémon cuya especie/tipo corresponda a la fobia seleccionada inflige +10% de daño adicional al equipo del jugador.
La interfaz de combate debe mostrar una alerta visual sutil ("¡Fobia activada! +10% daño recibido") y los diálogos iniciales deben reaccionar a ese miedo.
2.2 Elección de Pokémon Inicial (1 de 3)
Tras definir su fobia, el jugador elige 1 de entre 3 Pokémon iniciales para comenzar su travesía:

Cada uno de los 3 iniciales debe estar en su pre-evolución más baja (Etapa 1) y poseer al menos 2 evoluciones superiores más (cadena evolutiva completa de 3 fases: Etapa 1 → Etapa 2 → Etapa 3), garantizando que el jugador experimente la progresión completa de evolución a 100 XP.
2.3 Generación del Rey Demonio (Pool de Máximo 10 Legendarios)
La primera vez que se crea/carga una nueva partida, el sistema selecciona aleatoriamente 1 de un pool fijo de máximo 10 Pokémon Legendarios (al menos 5 Hembra, 1 Macho y 1 Sin Género) como Rey Demonio y lo fija en el estado persistente de la run (es el único encuentro que nunca cambia).

Escritura Completa para las 10 Posibilidades: Debes redactar diálogos narrativos completos, arcos de lore y carteles específicos para los 10 Reyes Demonio (sin texto de relleno ni genérico), asegurando que la historia del mundo se sienta distinta en cada run según qué Legendario domine el trono.
El Rey Demonio condiciona la narrativa global del mundo en dos ejes:
Por Tipo Elemental: Todos los NPCs/Pokémon del mundo y los carteles del mapa adaptan sus relatos al elemento del Rey Demonio (ej.: si es tipo Fuego, narran que su aldea fue arrasada por llamas o una lluvia de fuego; si es Agua, por un diluvio abisal; si es Hielo, por una glaciación eterna; si es Psíquico/Siniestro, por pesadillas o control mental, etc.).
Por Género y Personalidad (enfoque psicológico oscuro):
Hembra: Descrita como una yandere obsesiva y desquiciada cuyo "amor" posesivo asfixia y destruye aquello que jura proteger.
Macho: Descrito como un tirano cruel, despiadado y marcado por la ausencia de afecto materno, obsesionado con quebrar los lazos afectivos de los demás.
Sin género (Genderless): Descrito como un sociópata frío, clínico e implacable, que arrasa pueblos por pura curiosidad o indiferencia absoluta.
3. Mapa Overworld en 3D estilo Super Mario World (4 Reinos / Biomas)
Entorno 3D Low-Poly Decorado por Bioma: Construye el mapa completo en 3D (URP, vista isométrica/elevada con Cinemachine) utilizando estética y detalles Low-Poly estilizados con islas, senderos, puentes, castillos/fortalezas 3D y props decorativos propios de cada bioma (arrecifes, cascadas y ruinas sumergidas; bosques marchitos y niebla; riscos helados y tormentas de nieve; ríos de lava, ceniza y columnas de obsidiana), logrando gran personalidad visual y rendimiento fluido en móviles.
Nombres de Reinos (NO llamarlos "Fase 1/2/3/4" en el juego): Cada uno de los 4 escenarios progresivos debe llevar un nombre evocador de fantasía oscura acorde a su bioma (tienes libertad creativa para los demás, usando como referencia):
Reino Escondido en las Profundidades (Bioma de Agua / Costas — Región Inicial)
Bosque de los Susurros Marchitos (Bioma de Bosque / Desierto de Ceniza — Segunda Región)
Páramo de Escarcha Silenciosa (Bioma de Tundra / Montaña Helada — Tercera Región)
Ciudadela de Ceniza y Obsidiana (Bioma Volcánico / Bastión del Rey Demonio — Región Final)
Banderas 3D de Color por Nodo: Cada punto de encuentro en el mapa exhibe una bandera 3D con el color característico del tipo elemental principal del Pokémon asignado a ese nodo.
Generación Aleatoria Acotada por Bioma: Al entrar a un nodo o castillo, el Pokémon se genera aleatoriamente, pero siempre debe poseer al menos un tipo coincidente con el bioma del reino (ej.: en el Reino Escondido en las Profundidades, el Pokémon generado debe tener el tipo Water). El único jefe inmutable es el Rey Demonio.
Carteles-Epitafio 3D Dinámicos de Lore en el Mapa: Coloca carteles 3D interactivos a lo largo del recorrido escritos como epitafios, advertencias de viajeros caídos o crónicas desesperadas del mundo. El texto de los carteles cambia dinámicamente según cuál de los 10 Legendarios sea el Rey Demonio de la partida, y cada cartel debe cumplir un máximo estricto de 256 caracteres (validado por prueba unitaria).
4. Sistema Narrativo (Novela Visual) y Personalidades
Antes de pelear con cualquier Pokémon de un nodo, se abre una escena de Novela Visual con Cuadros de Diálogo estilo Cómic:

Presentación Visual estilo Cómic: Todos los cuadros de diálogo deben diseñarse como bocadillos y viñetas de cómic (trazo de tinta marcado, textura sutil halftone, colas de diálogo apuntando al hablante, recuadros de narrador tipo caption box para contexto oscuro, bocadillos dentados para gritos/intimidación/burlas y bocadillos suaves/ondulados para susurros o seducción, además de onomatopeyas estilizadas en momentos clave).
Duración Estándar: Entre 3 y 5 interacciones o elecciones de conversación por encuentro normal (y hasta 8 diálogos cuando se activa el rasgo de seducción/coqueteo oscuro).
Historias Pre-escritas y Libertad Creativa (280 × ≥ 3 secuencias): Tienes libertad creativa para redactar la historia y los diálogos de forma que se sientan dinámicos y cada Pokémon sea una experiencia única (evitando texto robótico o plantillas idénticas). Cada uno de los 280 Pokémon incluidos en el juego debe tener pre-escritas en JSON/ScriptableObjects al menos 3 líneas/secuencias de diálogo diferentes (mínimo 840 secuencias narrativas en total), con personalidad fiel a su especie/tipo y variaciones narrativas completas para los 10 posibles Reyes Demonio (qué les hizo ese Legendario y cómo están vinculados a él).
Personalidad por Tipo Elemental: El tono y vocabulario de cada Pokémon refleja su tipo elemental (ej. Fuego = temperamental/orgulloso, Agua = sereno/nostálgico, Eléctrico = hiperactivo, Siniestro = cínico, Hada = caprichoso, etc.).
Variedad en los Diálogos del Jugador (~10 variantes): Las líneas y opciones de respuesta del protagonista (saludos/respuestas empáticas, respuestas frías/cínicas, intentos de Persuasión, Engaño, Intimidación, reacciones ante su fobia y respuestas ante el rasgo de seducción oscura) deben rotar dinámicamente usando alrededor de 10 variantes diferentes por categoría/situación para evitar texto repetitivo a lo largo de la aventura.
Confianza Dinámica: Las respuestas del jugador durante la conversación determinan el nivel de confianza del Pokémon (impactando el cierre del diálogo y modificando el contexto del reclutamiento).
Rasgo Especial de Enamoramiento Obsesivo / Seducción (Base 8% · +25% si es Shiny y Hembra → 33%):
Probabilidad base al generar un encuentro: 8%.
Regla Shiny + Hembra: Como todo Pokémon tiene un 15% de probabilidad de ser Shiny (y 50% de ser Hembra si admite ambos sexos), si el encuentro resulta ser Shiny y Hembra, la probabilidad de activar este rasgo aumenta +25% adicional (8% + 25% = 33% total; probabilidad conjunta efectiva por encuentro ≈ 9.88%).
Cuando se activa, el Pokémon desarrolla una atracción obsesiva y provocadora hacia el protagonista, desplegando una secuencia extendida de hasta un máximo de 8 diálogos antes de la pelea con comentarios intensos, seductores y sugerentes acordes al tono oscuro y adulto del juego (tensión romántica/oscura).
Si este Pokémon se une al equipo, cada vez que el jugador lo invoque a batalla mostrará un diálogo recordatorio inquietante y provocador de lo que desea hacer contigo tras el combate.
5. Reclutamiento y Dado del Destino (d20 estilo Baldur's Gate)
Al finalizar la conversación de Novela Visual, el jugador elige entre 4 acciones:

Persuasión
Engaño
Intimidación
Pelear directamente
Mecánica del Dado d20 (Animación en 3D)
Si elige una opción social, se despliega una animación en 3D del Dado del Destino de 20 caras (icosaedro 3D real) que rueda, rebota y gira con iluminación dramática y caras numeradas del 1 al 20, mostrando el número objetivo (CD / Clase de Dificultad) visible en pantalla y sumando visualmente los bonificadores aplicados.
Escalado de CD: Cuanto más fuerte o más cerca de su evolución final esté el Pokémon, mayor será la CD requerida para evitar el combate (ej.: Etapa 1 ≈ CD 8–10, Etapa 2 ≈ CD 13–15, Etapa Final ≈ CD 17–19).
Resultado:
Si d20 + bonificador_usado >= CD → Se evita el combate y el Pokémon se une inmediatamente al equipo.
Si falla → Se inicia el combate por turnos.
Memoria Emocional del Reclutamiento (Diálogos al Entrar en Batalla)
Cada Pokémon recuerda cómo fue reclutado y muestra un mensaje característico cada vez que lo llamas a combatir:

Reclutado por Persuasión: Confía en ti y te habla como un amigo leal.
Reclutado por Engaño: Te recuerda con rencor que no confía en ti porque lo engañaste.
Reclutado por Intimidación: Expresa abiertamente que te tiene miedo.
Rasgo Enamorado (Base 8% / 33% si es Shiny + Hembra): Lanza su recordatorio coqueto/atrevido (prioritario o combinado).
Bonificadores Acumulables de Dado (con Iconos / Imágenes Propias)
Al ganar una batalla, se evalúa una tabla de drop mutuamente excluyente (máximo 1 bonificador por victoria; 21% de probabilidad total de drop, 79% sin drop; valor esperado +0.30 por victoria) cuyos bonificadores se guardan y acumulan en el inventario para usar en futuras tiradas (de reclutamiento o de huida). Cada nivel de bonificador debe representarse con un icono o ilustración distintiva (nunca solo texto plano) tanto al ganarlo, en el inventario y al aplicarlo sobre el d20:

Bonificador +1 → 15% de probabilidad (ej. Runa/Amuleto de Bronce con insignia +1).
Bonificador +2 → 5% de probabilidad (ej. Sello de Plata grabado con insignia +2).
Bonificador +5 → 1% de probabilidad (ej. Reliquia Dorada/Carmesí resplandeciente con insignia +5).
6. Combate por Turnos (Partículas Elementales + Varianza Baldur's Gate)
Estructura y Ambientación con Niebla: Combate clásico por turnos en 3D adaptado a pantalla móvil horizontal, con los modelos 3D texturizados de los Pokémon (incluyendo variantes Shiny con destello), niebla atmosférica en la escena de combate (RenderSettings.fog / partículas de neblina coloreadas según el Reino/bioma para dar profundidad y atmósfera oscura), menú táctil de 4 movimientos, barras de HP/XP y tabla oficial de fortalezas, debilidades, resistencias e inmunidades (0x, 0.25x, 0.5x, 1x, 2x, 4x) + modificador de +10% por Fobia.
Ataques con Sistemas de Partículas Elementales: Cada ataque lanzado en batalla dispara un efecto de partículas acorde al tipo elemental del movimiento (ej.: Agua → chorro/gotas azules, Fuego → llamas y brasas rojo-naranja, Planta → hojas y esporas verdes, Eléctrico → chispas amarillas, Hielo → cristales cian, Fantasma/Siniestro → bruma púrpura/negra, Veneno → burbujas tóxicas violetas, Bicho → enjambre/polen verdoso, etc.), viajando del atacante al defensor con impacto visual y sonoro.
Resolución de Ataque estilo Baldur's Gate: Cada ataque (propio o enemigo) ejecuta una tirada interna mutuamente excluyente (suma = 100%) que determina uno de 4 resultados con feedback visual estilo cómic en combate:
Fallo (Miss — 10%): 0% de daño.
Daño Mínimo (Roce / Mínimo — 20%): daño reducido (45% del esperado).
Daño Normal Esperado (Impacto — 60%): 100% del daño base calculado.
Daño Completo / Crítico (Impacto Máximo — 10%): daño máximo potenciado (145%).
Equipo de Combate: El jugador elige hasta 3 Pokémon de su reserva para cada batalla. Al ser derrotado el primero, entra el segundo, y luego el tercero.
Reclutamiento por Victoria: Al derrotar al Pokémon enemigo en combate, este se une a tu equipo para futuras batallas.
Experiencia, Evolución y Mejora Post-Evolución:
Ganar batalla: +35 XP a los Pokémon participantes.
Perder batalla: +15 XP.
Al alcanzar 100 XP:
Si tiene evolución disponible → Evoluciona (actualiza especie, sprite/modelo y estadísticas base, con animación/celebración).
Si no tiene más evoluciones → Aumenta aleatoriamente su Ataque o Defensa en +2% de forma permanente.
7. Curva de Dificultad de los 4 Reinos, Derrota, Huida y Rey Demonio
7.1 Balance Estadístico por Reino
Implementa y valida mediante simulación matemática (Monte Carlo en tests unitarios) el escalado de estadísticas enemigas a lo largo de los 4 Reinos:

Reino 1 (Reino Escondido en las Profundidades — Inicial): Mayoría de Pokémon en su etapa inicial; 10% de probabilidad de encontrar su versión evolucionada (más fuerte).
Reino 2 (Bosque de los Susurros Marchitos): Curva calibrada para que, estadísticamente, el jugador pierda al menos 1.5 vidas de Pokémon (1 Pokémon y medio del equipo de 3) en promedio por batalla.
Reino 3 (Páramo de Escarcha Silenciosa): Curva calibrada para perder en promedio 2 Pokémon por batalla.
Reino 4 (Ciudadela de Ceniza y Obsidiana): Curva calibrada para perder en promedio 2 y 1/3 de la vida del equipo (~2.33 Pokémon de 3) por batalla.
7.2 Derrota, Burla y Tirada de Huida (d20)
Si un Pokémon derrota a todo tu equipo (los 3 Pokémon), primero pronuncia un discurso burlándose del jugador, reprochándole que nunca debió haber venido a este mundo y que por eso este fue su fin.
Inmediatamente aparece la opción de Lanzar el Dado del Destino (d20) para Huir (pudiendo aplicar bonificadores guardados con sus iconos visuales, ej. sacar 3 + bonificador +2 = 5):
En el Reino 1 (Reino Escondido en las Profundidades), el número objetivo para huir es 5 (y escala moderadamente en reinos posteriores).
Si logra huir: regresa al mapa 3D y puede reintentar la batalla más tarde.
Si no logra huir en los Reinos 1 o 2: Game Over total (se reinicia el juego desde el principio).
Si no logra huir en los Reinos 3 o 4: Checkpoint de Reino (solo reinicia el reino actual, conservando el progreso previo a ese reino).
7.3 Batalla Final contra el Rey Demonio
Al llegar al trono del Rey Demonio, se reproduce un diálogo único acorde a su personalidad (yandere / cruel sin afecto materno / sociópata) y a su tipo elemental, amenazando con eliminar al jugador.
Sin Huida: El botón/tirada de huida está deshabilitado contra el Rey Demonio.
Sistema de 3 Intentos: El jugador puede perder un máximo de 3 veces contra el Rey Demonio antes de que se reinicie la partida completa.
Indicador en HUD: Tras la primera derrota, la interfaz muestra de forma permanente un icono de calavera/sello de derrota que recuerda al jugador en qué intento va (ej. "Intento 2/3 — Caído ante el Rey Demonio").
Recompensa de Victoria — Libro de Crónicas Prohibidas (Post-Game Lore): Al derrotar al Rey Demonio y ganar el juego, se desbloquea permanentemente un Libro de Curiosidades / Códice Secreto accesible desde la pantalla de victoria y el menú principal (persistido entre partidas). Este libro reúne curiosidades, secretos del mundo, orígenes oscuros y fragmentos de historia que no pudieron desarrollarse en los diálogos, incluyendo capítulos específicos del Rey Demonio que acabas de vencer (incentivando rejugar para completar los 10 capítulos).
8. UI/UX y Gamificación
Estructura la interfaz y la progresión aplicando técnicas de gamificación:

Sistema de Logros / Insignias Desbloqueables con notificaciones toast animadas (ej.: "Lengua de Plata" por reclutar con Persuasión, "Maestro del Engaño", "Suerte de 1%" por obtener un bonificador +5, "Superando el Miedo" por vencer a un Pokémon de tu fobia, "Evolución Despertada", "Azote del Rey Demonio", "Corazón Peligroso" por reclutar un Pokémon enamorado).
Feedback y Game Feel (Juice): Animación en 3D del dado icosaedro d20 con tensión dramática, niebla atmosférica en combates, screen shake en críticos/fobias, barras de XP con relleno animado, partículas elementales en ataques, transición cinematográfica al entrar a batalla y audio SFX/BGM libre de copyright con AudioMixer (sliders de Música y SFX).
Experiencia UI/UX de Videojuego Pulida en Horizontal (Landscape) e Iconografía Completa:
Orientación Horizontal obligatoria y Escalado Adaptativo de Texto: (LandscapeLeft / LandscapeRight, CanvasScaler en modo Scale With Screen Size para relaciones 16:9, 19.5:9 y 20:9 respetando Screen.safeArea y zonas cómodas para ambos pulgares, con objetivos táctiles >= 48dp). El tamaño del texto (TextMeshPro con auto-sizing y límites proporcionales) debe ajustarse dinámicamente a la resolución de la pantalla para aprovechar todo el espacio disponible con máxima legibilidad y cero overflow.
Sistema de Iconografía Coherente: Diseña e integra iconos claros y estilizados para cada elemento clave del HUD y menús: los tipos elementales, las 3 fobias, género (♂/♀/⚲), estrella Shiny, acciones sociales (Persuasión, Engaño, Intimidación, Pelear), bonificadores d20 (+1, +2, +5), sello/calavera de intentos del Rey Demonio, banderas del mapa, logros/insignias, Libro de Crónicas Prohibidas (candado/abierto), audio y ajustes.
Acabado de Videojuego Comercial, Cuadros de Diálogo estilo Cómic y Tarjetas estilo Pokédex Grid: Evita estética genérica de formulario; diseña todos los cuadros de diálogo como bocadillos y viñetas de cómic (bordes con tinta marcada, colas hacia el hablante, caption boxes narrativos y variantes visuales según emoción/tono), con tipografía temática en TextMeshPro, marcos/paneles oscuros con profundidad y contraste legible, micro-interacciones al tocar botones y transiciones fluidas entre escenas (Overworld ↔ Novela Visual ↔ Batalla 3D). Siempre que se muestren nombres o textos de Pokémon (elección de iniciales, retratos en diálogos, selector de equipo de 3 slots, notificaciones de evolución/reclutamiento, galería/bestiario y Libro de Crónicas), acompáñalos con su imagen 2D más reciente en tarjetas/mosaicos estilo Pokédex Grid (con badge de tipo, género, Shiny y método de reclutamiento).
9. Arquitectura Técnica en Unity (C# / URP)
Organiza Assets/_Project/ bajo Clean Architecture con separación estricta mediante Assembly Definitions (.asmdef):

Domain/: Entidades puras de C# sin dependencia de UnityEngine (tabla de tipos, fórmula de daño Baldur's Gate, cálculo de fobia +10%, motor d20, loot de bonificadores, XP/evolución, generador de Rey Demonio, simulación de balance de fases, reglas de huida y checkpoints).
Data/: Repositorios JSON/ScriptableObjects, cliente HTTP asíncrono con caché local y catálogo offline para PokeAPI y Pokemon-3D-api, sistema de guardado persistente (SaveSystem en Application.persistentDataPath).
Presentation/: Controladores MonoBehaviour, Overworld 3D decorado por bioma estilo Mario World, Visual Novel UI, Battle Scene 3D por turnos con partículas elementales, Dado d20, Sistema de Logros y AudioManager.
Tests/EditMode/ y Tests/PlayMode/: Suite de pruebas automatizadas con Unity Test Framework.
10. Verificación Autónoma, CI/CD y Portal Web (Estándar de Entrega)
Antes de dar la tarea por terminada, el agente debe ejecutar y verificar:

Pruebas Automatizadas (EditMode & PlayMode):
Tabla de tipos + multiplicador +10% por fobia.
Integridad del catálogo curado y diálogos: verificar que existen exactamente 280 Pokémon registrados con sus referencias de modelos 3D, que los 3 iniciales están en Etapa 1 y tienen al menos 2 evoluciones superiores, que el pool del Rey Demonio contiene máximo 10 Legendarios (al menos 5 Hembra, 1 Macho y 1 Sin Género) con diálogos y carteles completos para los 10, que cada uno de los 280 Pokémon posee al menos 3 líneas/secuencias de diálogo distintas (>= 840 secuencias válidas en total), que los diálogos del jugador cuentan con al menos 10 variantes diferentes por categoría de respuesta, y que todos los carteles del mapa cumplen el límite estricto de <= 256 caracteres.
Probabilidades de Shiny (15%), encuentros evolucionados en Reino 1 (10%), distribución de género (50% Macho / 50% Hembra cuando la especie admite ambos sexos), rasgo de seducción/coqueteo oscuro (8% base y 33% cuando es Shiny + Hembra, con hasta 8 diálogos), tabla de resolución de ataque (10% + 20% + 60% + 10% = 100%), bonificadores mutuamente excluyentes (+1 15%, +2 5%, +5 1%; 21% drop total) y suma correcta en tiradas d20.
Progresión de XP (+35 victoria / +15 derrota), evolución a 100 XP y +2% Ataque/Defensa si no tiene evolución.
Simulación Monte Carlo verificando los objetivos de desgaste de Reino 2 (>= 1.5 vidas), Reino 3 (~2 Pokémon) y Reino 4 (~2.33 vidas).
Reglas de reinicio (Reinos 1–2 reinicio total vs. Reinos 3–4 reinicio de reino), límite de 3 intentos contra el Rey Demonio y desbloqueo persistente del Libro de Crónicas Prohibidas al vencerlo.
Compilación Móvil Horizontal y Cero Errores de Consola: Verificar 0 errores en la consola de Unity, orientación Landscape bloqueada, texto escalado dinámicamente a la resolución sin overflow, modelos 3D cargados con texturas URP _BaseMap no nulas y proporciones/escala normalizadas al iniciar el combate (inspeccionados visualmente en PlayMode), niebla activa en combate, dado d20 animado en 3D, iconografía completa y layout táctil pulido con Screen.safeArea, y compilación limpia del build principal para Android (.apk release) (más build opcional WebGL para demo rápida en navegador).
Portal Web y CI/CD en GitHub:
Workflow de GitHub Actions para correr tests, compilar el .apk release, publicar automáticamente el GitHub Release con el .apk descargable y desplegar el portal web en GitHub Pages (con guía de instalación en móvil, historial de releases y opcionalmente demo WebGL).
Incluir PROMPT.md visible en el portal y sección "Sobre Mí / Autor":
Mao Castillo — Creador de contenido sobre desarrollo de software e inteligencia artificial
YouTube: https://www.youtube.com/@MaoCastilloIA (@MaoCastilloIA)
TikTok: https://www.tiktok.com/@mabrydev (@mabrydev)
Resumen de Entrega: Al finalizar, entregar un reporte estructurado con arquitectura implementada, resultados exactos de tests/simulaciones, estado del build, limitaciones conocidas y enlaces de despliegue.