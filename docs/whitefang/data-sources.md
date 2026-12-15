# Whitefang — fuentes de datos

## Matriz de disponibilidad

| Necesidad | Fuente verificada | Disponibilidad | Uso permitido en diseño |
| --- | --- | --- | --- |
| Territorio/mapa actual | `IClientState` | Sí | Identidad GPS |
| Posición/orientación | `IObjectTable.LocalPlayer` | Sí | Indicador local en tiempo real |
| Conversión mundo→mapa | `MapUtil`, `Map`, `TerritoryTypeTransient` | Sí | Coordenadas visibles y altura |
| Nombres/localización | Hojas Lumina | Sí | Mostrar dato del juego sin transformarlo |
| NPC/quests/levels | `ENpc*`, `Quest`, `Level` | Parcial | POI con resolución conservadora |
| Aetherytes/Aethernet | Hojas Lumina | Sí, relaciones por validar | Futuro índice local/transiciones |
| Gathering nodes/FATEs | Hojas Lumina | Parcial/dinámico | Requiere inventario específico y estado runtime |
| Texturas de mapa | Archivos locales mediante Lumina/Dalamud | Sí | Referencia/prototipo; no cartografía vectorial propia |
| Caminos/edificios/ríos | No hay hoja pública directa verificada | No directo | Anotación manual o pipeline de escena validado |
| Colisiones/terreno | Recursos de escena locales de bajo nivel | Técnicamente investigable | No aprobado aún para producción/redistribución |
| Navmesh/grafo transitable | No expuesto oficialmente | No | No prometer rutas fiables |
| Progreso/desbloqueos | `IUnlockState` API 15 | Sí para lo ya usado | Mantener acceso detrás de adaptador |
| Datos externos XIVAPI | HTTP | Disponible, no necesario | Sólo herramienta de investigación opcional |

## Estrategia de fuentes

1. Preferir Lumina/Dalamud locales para exactitud, privacidad y rendimiento.
2. Indexar hojas una vez por idioma/revisión; nunca recorrerlas por frame.
3. Separar datos estáticos, estado runtime y anotaciones mantenidas por el proyecto.
4. Guardar procedencia en cada dataset: fuente, game version, extractor, checksum y validación.
5. Fallar cerrado cuando una relación sea ambigua o no verificable.

## Datos manuales

El formato de anotaciones debe ser declarativo, versionado y revisable. Cada geometría debe indicar:

- territorio, mapa y nivel/altura;
- sistema de coordenadas;
- tipo de feature;
- fuente de observación;
- versión del juego;
- autor/revisor y fecha;
- estado `draft`, `verified-in-game` o `deprecated`;
- licencia/permiso del contenido agregado.

Las anotaciones `draft` nunca se muestran como rutas reales. No se incorporarán datos simulados para completar visualmente un territorio.

## Colisiones y terreno

Lumina permite acceder a archivos del cliente, pero sus hojas Excel no equivalen a un GIS. Proyectos comunitarios demuestran que pueden analizarse LGB/PCB/terreno, aunque eso no convierte automáticamente las colisiones en caminos: faltan semántica, conectividad, puertas, estados, transporte, vuelo, fases y validación de alturas.

Un pipeline futuro debe ejecutarse fuera del render y producir un formato propio mínimo. Antes de conservar o distribuir cualquier derivado se requiere revisión legal humana de los términos de Square Enix y de la política aplicable a materiales del juego.

## XIVAPI

XIVAPI contiene datos del cliente y activos preparados para web, pero no aporta estado runtime del jugador y agregaría red, disponibilidad externa y política de caché. Dalamud recomienda Lumina para plugins que consumen datos del juego. Whitefang no dependerá de XIVAPI para funcionar.

## Territorio piloto: Central Shroud

La inspección del sqpack local confirmó:

- territorio jugable `TerritoryType 148`, `TerritoryIntendedUse 1`;
- mapa `4`, id `f1f1/00`, escala `100`, offsets `(0,0)`;
- un solo MapId en las 943 filas `Level` del territorio;
- bounds observados en POI `Level`: X `-595.44..514.88`, Y `-41.50..78.12`, Z `-363.44..540.36`;
- Bentbranch Meadows mediante Aetheryte 3 y MapMarker 5/16. La auditoría 1C descartó Level 1359242, ausente del cliente examinado.
- múltiples territorios de instancia comparten nombre/mapa, por lo que el dataset se limita explícitamente al territorio 148.

Central Shroud es adecuado para validar GPS, transformación y POI por su mapa único y offsets simples. Su relieve y escena no son simples: las filas `Level` no describen caminos u obstáculos, de modo que no se afirma cobertura vectorial. El shell no lee ni exporta texturas, LGB, PCB o modelos.

## Licencia y redistribución

El código del plugin es MIT. Esa licencia no concede derechos sobre datos, texturas, marcas o recursos de FFXIV. El acuerdo de FFXIV reserva derechos sobre el software y sus activos; por eso:

- no se incluirán texturas, modelos o dumps extraídos en el repositorio;
- no se asumirán derechos sobre geometría derivada;
- no se copiarán recursos de Google Maps;
- toda publicación de datos cartográficos derivados necesita aprobación humana específica.

## Fuentes

- https://dalamud.dev/plugin-development/technical-considerations/
- https://dalamud.dev/api/Dalamud.Plugin.Services/Interfaces/IClientState/
- https://v2.xivapi.com/docs/welcome/
- https://support.na.square-enix.com/rule.php?id=5382&la=1&tag=software_en
