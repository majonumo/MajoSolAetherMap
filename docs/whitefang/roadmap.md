# Whitefang — roadmap con puertas de estabilidad

## Fase 0 — auditoría y viabilidad

Estado: completada.

- Inventario de código, dependencias y comportamiento estable.
- Matriz de fuentes y límites legales.
- Arquitectura de coexistencia.
- Riesgos, plan de pruebas y rendimiento.
- Autorización limitada recibida y Central Shroud auditado localmente.

Puerta: regresión Classic, autorización humana y dataset verificable.

## Fase 1A — shell cartográfico experimental

Estado: implementada; pendiente de validación manual dentro de FFXIV.

- Módulo `Whitefang/` independiente.
- Preferencia experimental apagada por defecto.
- Ventana con canvas, pan, zoom, follow y posición/orientación.
- Marcadores existentes adaptados de forma read-only.
- Mensaje explícito para territorios sin cobertura.

Puerta: Debug/Release sin warnings de código, formato, persistencia y smoke test Classic/Whitefang en FFXIV.

## Fase 1B — territorio piloto

Estado: detenida antes de geometría geográfica.

- Dataset real y versionado.
- Capas vectoriales con procedencia.
- Culling, LOD, clustering, etiquetas y selección.
- Búsqueda básica sólo sobre datos reales.
- Mediciones de CPU, memoria y frame time.

Puerta: revisión cartográfica y legal, recorrido manual y fallback inmediato.

## Fase 2 — navegación local

- Grafo validado del piloto.
- A*/Dijkstra cancelable.
- Ruta, distancia, sesión y desvíos.
- Referencia direccional cuando no haya cobertura.

Puerta: rutas manualmente recorridas; ninguna línea recta etiquetada como ruta.

## Fase 3 — navegación global

- Transiciones, aetherytes y aethernet.
- Perfiles a pie/montura/vuelo.
- Estrategias tiempo/gil/distancia.
- Cobertura territorial incremental.

Puerta: desbloqueos y costes reales verificados por modalidad.

## Fase 4 — integración opcional

- Contrato IPC versionado y acordado con Aetherphone.
- Compatibilidad, documentación y beta separada.
- Revisión final de rendimiento y privacidad.

Puerta: autorización explícita de publicación. Ningún push implica release.

## Regla entre fases

Antes de cada fase se repiten restore bloqueado, Debug, Release, formato, `git diff --check` y checklist Classic. Si aparece una regresión, la fase se detiene hasta corregirla. Sólo una sesión real en FFXIV permite marcar pruebas runtime como aprobadas.
