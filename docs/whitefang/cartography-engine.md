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
- POI actual: Bentbranch Meadows obtenido de `Aetheryte`/`Level`.

La orientación visual del heading necesita verificación dentro del juego antes de considerarse validada.

## Fuera de alcance del primer corte

- Navmesh automático.
- Rutas presentadas como transitables.
- Automatización del jugador.
- Edición de nodos del mapa nativo.
- Recursos o APIs de Google Maps.
