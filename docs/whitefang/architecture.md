# Whitefang — arquitectura propuesta

## Principio de coexistencia

Classic Map sigue siendo el comportamiento por defecto y conserva sus instancias actuales. Whitefang se construye debajo de `Whitefang/` y se crea sólo cuando la preferencia experimental está activa. Cualquier excepción de inicialización o render devuelve el control a Classic durante la sesión y registra la causa sin alterar la preferencia persistida hasta que el usuario decida.

```mermaid
flowchart TD
    P[Plugin / composición] --> C[Classic Map existente]
    P --> H[Map engine host]
    H -->|Classic, default| C
    H -->|Whitefang, experimental| W[WhitefangWindow]
    W --> CE[CartographyEngine]
    CE --> VP[Viewport + layers]
    CE --> WD[WorldDataProvider]
    CE --> MS[MarkerService]
    CE --> PL[PlayerLocationService]
    PL --> CS[CoordinateService]
    WD --> DS[(Datos locales versionados)]
    CE -. futuro .-> RP[RoutePlanner]
    RP --> NG[NavigationGraph]
    CE -. futuro .-> AB[AetherphoneBridge]
```

## Límites de módulos

| Módulo | Responsabilidad | No debe hacer |
| --- | --- | --- |
| `MapEngineHost` | Seleccionar motor, aislar fallos y fallback | Destruir Classic ni cambiar datos estables |
| `WhitefangWindow` | Composición ImGui de la ventana experimental | Leer hojas o archivos por frame |
| `CartographyEngine` | Cámara, visibilidad, orden de capas y comandos de dibujo | Acceder directamente a Dalamud |
| `IWorldDataProvider` | Entregar capas/POI inmutables por territorio | Inventar geometría o bloquear render |
| `CoordinateService` | Mundo ↔ mapa ↔ pantalla | Decidir rutas |
| `PlayerLocationService` | Snapshot de territorio, mapa, posición y orientación | Automatizar movimiento |
| `MarkerService` | Índice, filtros, clustering y selección | Modificar marcadores nativos |
| `SearchEngine` | Índice local y resultados con procedencia | Consultar red por pulsación |
| `NavigationGraph` | Nodos/aristas validados y restricciones | Inferir transitabilidad desde distancia |
| `RoutePlanner` | A*/Dijkstra cancelables | Ejecutar acciones del personaje |
| `TravelPlanner` | Segmentos entre territorios y estrategias | Ignorar desbloqueos/costes reales |
| `AetherphoneBridge` | Adaptador IPC opcional futuro | Registrar contratos no acordados |

## Contratos iniciales

Los DTO deben ser inmutables y no depender de ImGui:

- `MapIdentity(TerritoryId, MapId, LayerIndex)`.
- `PlayerLocationSnapshot(IsAvailable, Identity, WorldPosition, MapPosition, Heading, CapturedAt)`.
- `MapFeature(Id, Kind, Geometry, StyleKey, MinZoom, MaxZoom, Provenance)`.
- `MapMarker(Id, Category, Name, Position, Provenance)`.
- `MapDataset(Identity, Revision, Bounds, Features, Markers)`.
- `RouteRequest(Start, Destination, TravelMode, Strategy)`.
- `RouteResult(Status, Segments, Distance, Duration?, GilCost?, Evidence)`.

`Provenance` es obligatorio e identifica fuente, versión, método de transformación y estado de validación. Una feature sin procedencia no entra en un dataset de producción.

## Flujo por frame

1. `PlayerLocationService` publica un snapshot barato y ya convertido.
2. La ventana actualiza cámara sólo si follow está activo.
3. El motor calcula bounds visibles.
4. El índice espacial devuelve features/markers candidatos.
5. LOD y clustering reducen el conjunto.
6. El renderer emite comandos ImGui sin I/O ni consultas de hojas.
7. Las tareas antiguas se cancelan al cambiar territorio/revisión.

## Fallo y recuperación

- Activación deshabilitada por defecto.
- La construcción de Whitefang ocurre en un bloque aislado y reversible.
- Si faltan datos del territorio, se muestra “sin cobertura” y referencia direccional sólo cuando sea exacta.
- Excepciones reiteradas abren Classic en esa sesión; nunca eliminan configuración.
- `Dispose` cancela tareas, libera cachés y desuscribe todos los eventos.
- Classic se instancia y dispone como hoy, independientemente de Whitefang.

## Cambios mínimos al núcleo implementados

1. `Configuration`: sin cambios; conserva versión 2 y el archivo estable.
2. `Localization`: selector, shell, capas, estados y diagnóstico en seis idiomas.
3. `SettingsWindow`: selector inmediato sin alterar controles existentes.
4. `Plugin`: inyección de `IObjectTable`, preferencias experimentales separadas, composición y fallback seguro.

`WhitefangPreferencesStore` deriva `MajoSolAetherMap.whitefang.experimental.json` desde `PluginInterface.ConfigFile`. No llama `GetPluginConfig`/`SavePluginConfig`, por lo que la selección del motor y el tema no cambian `MajoSolAetherMap.json`. Un archivo ausente, corrupto o con enums inválidos degrada a Classic/dark.

No se propone modificar `AetherCurrentService`, `MapOverlayRenderer`, `/aethermap`, asociaciones, coordenadas corregidas ni contratos de bandera.

`WhitefangRuntimeGuard` captura una excepción de render una sola vez, deshabilita la sesión experimental y delega el regreso a Classic. El callback persiste Classic si es posible; un fallo de persistencia no impide el fallback de la sesión.

## Decisiones registradas

- ADR-001: coexistencia por composición, no sustitución.
- ADR-002: datasets locales e inmutables; cero servicio externo obligatorio.
- ADR-003: geometría con procedencia o se omite.
- ADR-004: sin línea recta presentada como ruta.
- ADR-005: IPC Aetherphone sólo tras contrato documentado por ambas partes.
- ADR-006: ninguna extracción o artefacto derivado se redistribuye sin revisión humana de licencia.
