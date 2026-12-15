# Whitefang — presupuesto y medición de rendimiento

## Objetivos iniciales

Los valores definitivos deben establecerse con una build cargada en FFXIV. Como umbrales de investigación, no garantías:

- `Draw` Whitefang p95 menor a 1 ms en territorio piloto.
- Cero I/O y cero scans completos de hojas por frame.
- Cero tareas concurrentes obsoletas tras cambiar de territorio.
- Memoria de datasets acotada y observable.
- Sin caída sostenida de FPS atribuible al plugin.

## Instrumentación

- Dalamud Plugin Statistics para tiempo de frame del plugin.
- `Stopwatch` y contadores internos sólo en Debug/diagnóstico.
- Métricas de features candidatas, visibles, comandos, clusters y cache hits.
- `GC.GetAllocatedBytesForCurrentThread` en sesiones controladas.
- Snapshots de memoria antes/después de cambio de territorio y unload.

No se recopila ni envía telemetría. Los resultados se registran manualmente en este documento por build y escenario.

## Estrategias

- Índice espacial y culling antes de estilo/hit-test.
- LOD por zoom.
- Clustering estable de marcadores.
- Geometría pretransformada/cached por revisión cuando convenga.
- Pools sólo si el profiler demuestra presión; evitar complejidad prematura.
- Carga asíncrona cancelable y publicación atómica del dataset.
- Caché LRU con presupuesto por número de territorios o bytes estimados.

## Escenarios de benchmark

1. Classic solamente, mapa nativo cerrado/abierto.
2. Whitefang vacío/sin cobertura.
3. Piloto a zoom mínimo, medio y máximo.
4. Pan continuo, zoom continuo y resize.
5. Todos los marcadores y clusters densos.
6. Follow player y cambio de territorio.
7. Búsqueda y cálculo de ruta cuando existan.
8. Cierre/unload y comprobación de tareas/suscripciones.

## Resultados actuales

El proveedor Whitefang indexa su dataset una vez al construir el controlador. Por frame sólo captura el jugador, consulta la fila del mapa, transforma posición y dibuja features visibles. No se leen archivos ni se recorren hojas completas durante `Draw`.

No hay mediciones de FPS/CPU/memoria porque todavía no se cargó esta build dentro de FFXIV. Esas métricas siguen siendo puerta obligatoria antes de Fase 1B.
