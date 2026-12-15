# Whitefang — motor cartográfico

## Alcance implementado

El shell es una ventana independiente con cámara 2D, pan, zoom anclado al cursor, follow manual, posición/orientación, búsqueda local, capas, marcadores seleccionables, panel contextual y temas claro/oscuro. Sólo dibuja datos validados. La ausencia de caminos o polígonos se muestra explícitamente y no se rellena con geometría inventada.

## Sistema de coordenadas

```text
World (X,Y,Z) --MapUtil--> Map (X,Y,height) --viewport--> Screen (pixels)
```

- `MapIdentity` incluye territorio, mapa y floor/layer para impedir mezclar niveles.
- El viewport conserva `Center`, `Zoom`, bounds y tamaño de canvas.
- La transformación pantalla es reversible para hit-testing y selección.
- El heading usa la rotación del actor; su convención visual debe validarse dentro del juego.
- No se copian las constantes privadas del overlay clásico: Whitefang usa las transformaciones oficiales de coordenadas y su propio viewport.

## Capas

Orden propuesto:

1. fondo propio neutro;
2. agua/terreno verificados;
3. caminos/estructuras verificados;
4. límites y transiciones;
5. ruta activa;
6. marcadores y clusters;
7. etiquetas;
8. jugador, heading y selección.

Cada capa tiene visibilidad, rango de zoom, estilo y revisión de dataset. Las capas no conocen ImGui; producen primitivas que el renderer adapta.

## Cámara e interacción

- Pan por drag sin modificar estado del juego.
- Zoom centrado en cursor con límites configurados por motor, no por usuario persistido inicialmente.
- “Seguir jugador” se desactiva al arrastrar y se reactiva con un botón explícito.
- Culling contra bounds visibles antes de generar comandos.
- Hit-testing sólo sobre elementos visibles.
- Clustering por celdas de pantalla, estable durante pequeños cambios de zoom.

## Datos y caché

- Un dataset inmutable por `MapIdentity` y revisión.
- Carga diferida al abrir/cambiar territorio.
- Caché con presupuesto medible y expulsión LRU futura.
- Índice espacial construido fuera del método `Draw`.
- Sin creación de texturas, lectura de archivos o scans de Excel por frame.
- Cancelación por token cuando cambia mapa, dataset o se dispone el plugin.

## Estilos

Los estilos se identifican por claves semánticas (`road.primary`, `water`, `poi.aetheryte`) y se resuelven en modo claro/oscuro. Alfa de texto, iconos y controles permanece independiente de las opacidades de fondos existentes. Los IDs ImGui usan sufijos `##` estables y no localizados.

## Implementación actual

- `MapViewport`: transformaciones reversibles, pan, zoom y culling de puntos.
- `MapGeometry`: puntos, polilíneas, polígonos y etiquetas.
- `WhitefangVectorRenderer`: estilos y LOD por feature.
- `WhitefangWorldDataProvider`: dataset local Central Shroud con procedencia.
- Capas reales actuales: POI y etiquetas.
- Fondo actual: cuadrícula de coordenadas de referencia, no geometría del mundo.
- La revisión 1C sustituye la fuente inicial del POI por MapMarker y Aetheryte.

## Fase 1C · cobertura puntual de Central Shroud

El propietario validó el rumbo del shell anterior. La alineación de esta nueva capa
con el personaje en el juego sigue pendiente. El proveedor exige TerritoryType 148,
Map 4, f1f1/00, escala 100 y offsets nulos. Obtiene MapMarkerRange del mapa
(5 en el cliente examinado). El origen central del plano de 2048 se resta a ambos
ejes antes de aplicar MapUtil.WorldToMap, igual que en el GPS. El eje vertical
del plano corresponde a Z creciente. No se extrapola esta conversión a otras escalas.

| Capa | Evidencia y tratamiento |
| --- | --- |
| Cristal | MapMarker con DataType 3 y DataKey hacia Aetheryte, validando territorio, nombre e IsAetheryte. La posición de planmap.lgb difiere en menos de una unidad por eje del punto proyectado al mundo. |
| POI | PlaceNameSubtext local. DataType 1 identifica destinos, el icono 60448 distingue simbología de poblado en el piloto. Los puntos son anclas cartográficas, sin inferir huellas o áreas. |
| Rótulos | Type 1 y textos sin icono ni referencia se usan como etiquetas. Se descartan vacíos. Los rótulos detallados aparecen al acercarse y se suprimen solapamientos. |
| Cuadrícula | Referencia matemática opcional, predeterminada fuera del piloto. |

La prueba local de adquisición y proyección produjo 31 POI, un cristal y 40 etiquetas.
El proveedor difiere la lectura hasta el primer acceso y conserva un dataset por
instancia. Para 72 objetos basta filtrar por zoom y pantalla y reutilizar la lista
de rectángulos de texto. Un recorrido de control de 10 000 iteraciones sobre la
lista tardó 32,6 ms sin asignaciones gestionadas en el bucle. No incluye ImGui,
lectura ni proyección. El indicador de depuración mide sólo la preparación de
comandos vectoriales en CPU y muestra los FPS de ImGui.

### Fuentes inspeccionadas y límites

Lumina leyó bg.lgb (6668 BG, 199 SharedGroup y 37 CollisionBox), planmap.lgb
(149 MapRange, cuatro ExitRange y un Aetheryte) y planevent.lgb (seis ClientPath).
Hay transformaciones 3D y referencias MDL/SGB. Una instancia puede agrupar varios
objetos. Su pivote y altura Y no delimitan construcciones ni describen la superficie.
Se confirmó la presencia de level/f1f1.lvb, collision/list.pcb y bgplate/terrain.tera.
No se decodificaron mallas ni se exportaron recursos. MapRange describe volúmenes
de escena y ClientPath no acredita caminos públicos. La inspección de Dalamud 15
y FFXIVClientStructs no verificó un servicio de polígonos clasificados o una
red de navegación reutilizable. No se accede a memoria nativa.

Quedan sin cobertura terreno, agua, caminos, edificios, vegetación, obstáculos y
límites. Una opción es levantar trazas manuales propias con controles de posición,
altura y procedencia, revisar permisos y validar en campo. Para polígonos futuros
se requiere preservar topología al simplificar y triangular las formas cóncavas.
Para conjuntos grandes conviene indexar por celdas, preparar niveles de detalle
fuera del hilo gráfico sobre copias inmutables y cancelar al cambiar de territorio.
El paquete actual sólo incorpora código. No incorpora datos de escena ni trazas.

## Fuera de alcance del primer corte

- Navmesh automático.
- Rutas presentadas como transitables.
- Automatización del jugador.
- Edición de nodos del mapa nativo.
- Recursos o APIs de Google Maps.
