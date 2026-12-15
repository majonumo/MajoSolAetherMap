# Whitefang — auditoría técnica

Fecha: 15 de diciembre de 2026

Base auditada: `v0.7.6` (`6d707cc`)

Rama: `feature/whitefang-eorzea-gps`

## Resultado ejecutivo

La versión estable tiene una arquitectura pequeña y coherente, compila sobre .NET 10 y Dalamud API 15 y mantiene separadas la composición, la UI, los modelos y el acceso a datos. El mapa actual no debe reemplazarse: `MapOverlayRenderer` es un overlay pasivo que acompaña al `AreaMap` nativo y `AetherCurrentService` contiene validaciones de datos y propiedad de bandera que ya fueron corregidas con evidencia del juego.

Whitefang es viable como ventana y módulo independientes para posición, zoom, desplazamiento, capas y marcadores. No es todavía viable afirmar cartografía vectorial transitable ni navegación fiable: las APIs públicas verificadas no exponen caminos, polígonos transitables o un grafo de navegación. Los archivos locales contienen recursos de escena, terreno y colisión, pero convertirlos en geometría útil exige investigación adicional, validación dentro del juego y revisión de redistribución.

La autorización limitada de Fase 1 fue recibida y el shell experimental se integró modificando `Plugin.cs`, `SettingsWindow.cs` y `Localization.cs`; `Configuration.cs` finalmente quedó intacto. Classic continúa como default y Whitefang vive bajo su propio namespace.

La build estable y el Dev Plugin comparten `InternalName = MajoSolAetherMap`. Dalamud deriva `ConfigFile`/`ConfigDirectory` de esa identidad, por lo que también comparten el archivo principal. Para evitar que el experimento migre o reescriba el esquema estable, `Configuration.Version` permanece en 2 y Whitefang usa exclusivamente `whitefang.experimental.json` dentro del directorio de configuración del plugin.

## Punto de restauración y aislamiento

- `main` permanece en `6d707cc`, tag `v0.7.6`.
- `restore/pre-whitefang-2026-12-15` apunta al mismo commit estable.
- Los cambios locales que existían antes de Whitefang se preservaron sin mezclarlos en `stash@{0}` con el mensaje `restore/pre-whitefang-2026-12-15-user-worktree`.
- No se modificaron versión, dependencias, `pluginmaster.json`, distribución, tags ni releases.

## Arquitectura existente

| Componente | Responsabilidad | Protección requerida |
| --- | --- | --- |
| `Plugin.cs` | Inyección Dalamud, `/aethermap`, ventanas, eventos y ciclo de vida | Mantener comando, orden de alta/baja y mapa clásico |
| `Configuration.cs` | Configuración persistente y migración v1→v2 | No reinterpretar campos ni cambiar defaults existentes |
| `Localization.cs` | UI propia en seis idiomas con fallback inglés | Toda UI nueva debe agregar claves completas |
| `AetherCurrentService.cs` | Hojas Lumina, progreso, cachés, coordenadas y bandera nativa | No alterar asociaciones/correcciones ni reglas de propiedad |
| `MapOverlayRenderer.cs` | Overlay pasivo sobre `AreaMap` | No reemplazar ni escribir memoria/nodos/arrays |
| `MainWindow.cs` | Selector, progreso, filtros y acciones de bandera | Debe seguir funcional en modo Classic |
| `SettingsWindow.cs` | Preferencias, idioma, apariencia y overlay | El selector experimental debe estar apagado por defecto |
| `AboutWindow.cs` | Créditos e identidad | Sin cambios necesarios |

No se encontraron proveedores o suscriptores IPC en el repositorio. Por lo tanto, hoy no hay contratos IPC propios que migrar, pero tampoco debe inventarse uno para Aetherphone.

## Dependencias y entorno

- SDK: .NET `10.0.404`, `net10.0-windows` efectivo mediante `Dalamud.NET.Sdk/15.0.0`.
- Dalamud API: 15.
- Dependencias bloqueadas: `DalamudPackager 15.0.0` y `DotNet.ReproducibleBuilds 1.2.39`.
- APIs usadas: Dalamud, Lumina Excel, Dear ImGui y FFXIVClientStructs.
- Licencia del código en la base estable: MIT.

No se recomienda XIVAPI para el camino crítico: Dalamud recomienda Lumina para datos del juego porque usa archivos locales, evita red y coincide con el cliente instalado.

## Coordenadas y estado del personaje

El código estable convierte ubicaciones `Level` mediante `MapUtil.WorldToMap(new Vector2(level.X, level.Z), map)` y abre banderas con `IGameGui.OpenMapWithMapLink(territoryId, mapId, worldPosition)`. La propiedad de una bandera se valida contra territorio, mapa, icono y coordenadas enteras serializadas antes de borrar `FlagMarkerCount`.

Para Whitefang se verificó en la documentación y ensamblados locales de API 15:

- `IClientState.TerritoryType` y `MapId` identifican territorio y mapa actuales.
- `IObjectTable.LocalPlayer` expone el personaje local.
- `IGameObject.Position` entrega posición mundial y `Rotation` orientación en radianes de `-π` a `π`.
- `MapUtil.WorldToMap` transforma X/Z y, con `TerritoryTypeTransient`, puede incluir altura.
- `TerritoryChanged` y `MapIdChanged` permiten reaccionar sin sondeo costoso.

Esto alcanza para GPS visual local, no para inferir transitabilidad.

## Funcionalidades estables inventariadas

- Comando público `/aethermap`.
- Detección de login, territorio, mapa y cambios de desbloqueo.
- Progreso real de Aether Currents y vuelo.
- Selector de 30 zonas, filtros y scroll.
- Asociaciones de misiones validadas por recompensa, incluidas cinco correcciones explícitas.
- Resolución conservadora de NPC: resuelta, ambigua o no disponible.
- Colocación de bandera nativa y eliminación sólo con prueba de propiedad.
- Overlay pasivo con marcadores, clipping, hover, zoom/pan del mapa nativo y caché.
- Configuración persistente, seis idiomas, opacidad separada y About.
- Liberación de eventos y recursos al descargar.

## Deuda técnica relevante

1. `AetherCurrentService` reúne indexación, progreso, banderas, identidad de mapas y datos de presentación en más de mil líneas. Whitefang no debe ampliarlo; debe consumir contratos nuevos y acotados.
2. La composición usa servicios estáticos en `Plugin`, lo que dificulta pruebas unitarias. No se justifica refactorizar el estable para iniciar el experimento.
3. No existe proyecto de tests automatizados. La regresión disponible es compilación/formato/paquete más prueba manual en FFXIV.
4. Algunos logs y el `HelpMessage` del comando son texto inline; no hace falta tocarlos para Whitefang.
5. La UI no tiene una abstracción de motor. La coexistencia debe agregarse como una selección externa, no transformando `MapOverlayRenderer`.

## Riesgos

| Riesgo | Probabilidad | Impacto | Tratamiento |
| --- | --- | --- | --- |
| Geometría no representa caminos reales | Alta | Crítico | No publicar rutas; exigir procedencia y validación por territorio |
| Derivados de recursos del juego no redistribuibles | Media/alta | Crítico | Revisión legal humana antes de incluir artefactos extraídos |
| Lectura/decodificación en framework thread | Media | Alto | Carga diferida, caché y trabajo cancelable fuera del render |
| Regresión de configuración | Baja si se aísla | Alto | Archivo experimental separado, esquema estable v2 y fallback Classic |
| Cambio de API/patch | Media | Alto | Adaptadores y datos versionados; no actualizar dependencias ahora |
| Identidad mapa/territorio ambigua | Media | Alto | Clave compuesta y fallo cerrado |
| Aetherphone sin contrato compatible | Alta | Medio | Sólo documento de intención; cero IPC ficticio |

## Regresión base

Ejecutado el 15 de diciembre de 2026:

- `dotnet restore ... --locked-mode --force-evaluate`: completó sin cambiar dependencias.
- Debug: 0 errores, 0 warnings.
- Release: 0 errores, 0 warnings.
- `dotnet format --verify-no-changes --no-restore`: correcto.
- `git diff --check`: correcto antes de iniciar documentación.

Los primeros intentos emitieron `NU1900` al no obtener el índice de vulnerabilidades de NuGet. Tras confirmar respuesta HTTP 200 y regenerar los assets con el lockfile, la validación final quedó limpia. No se ocultaron warnings, no cambió el lockfile y no se realizaron pruebas dentro de FFXIV.

## Decisión de etapa

Fase 0: completada.

Fase 1A: shell implementado y compilado; pendiente de validación manual dentro de FFXIV.

Fase 1B: bloqueada. Central Shroud fue confirmado como territorio 148/mapa 4, pero las fuentes verificadas sólo permiten publicar por ahora posición, cuadrícula de referencia y POI Lumina. Caminos, obstáculos y polígonos geográficos continúan sin dataset aprobado.

## Fuentes verificadas

- Dalamud API 15, `IClientState`: https://dalamud.dev/api/Dalamud.Plugin.Services/Interfaces/IClientState/
- Consideraciones técnicas de plugins: https://dalamud.dev/plugin-development/technical-considerations/
- XIVAPI v2: https://v2.xivapi.com/docs/welcome/
- Aetherphone: https://github.com/XeldarAlz/FFXIV-Aetherphone
- Acuerdo de usuario de FFXIV: https://support.na.square-enix.com/rule.php?id=5382&la=1&tag=software_en
