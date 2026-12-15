# Whitefang — estrategia de pruebas

## Auditoría de accesos de 0.1.1.0

Se compararon las distribuciones 21db085 y 1d3c717. La DLL instalada de
0.1.1.0 coincide en SHA-256 con la publicada. Plugin.cs y SettingsWindow.cs
eran idénticos en ambas versiones. En las dos, OpenConfigUi de Dalamud y
la ventana Classic de la instancia abrían ajustes. Whitefang carecía de
acceso directo a ajustes y al selector de motor. No se encontró evidencia
de una eliminación deliberada. El panel de detalles pasó a estar plegado
al abrir, ocultando el diagnóstico incluso con Debug Mode activo.

La corrección de 0.1.1.1 conecta sólo la identidad experimental con su propia
ventana de ajustes y TrySelectMapEngine. El cambio manual y el fallback
abren el Classic integrado en Whitefang. Ninguno carga el plugin estable,
activa su overlay ni modifica sus preferencias. La única intervención en
Plugin.cs consiste en conectar esos dos accesos después de construir las ventanas.

En el piloto la cuadrícula es opcional. Si falta cobertura de puntos se
dibuja la referencia automáticamente. HasVerifiedVectorCoverage indica que
hay elementos en la lista, no que existan polígonos de terreno. La fuente
actual genera exclusivamente puntos y etiquetas. Véase cartography-engine.md.

Validación manual pendiente de 0.1.1.1:

1. Con detalles plegados, abrir ajustes desde Whitefang. Probar ancho mínimo,
   etiquetas largas y japonés. Verificar que el control Debug y el de ajustes
   reflejan el mismo valor después de cerrar y reabrir la ventana.
2. Comprobar FPS, ms y prueba de fallback sin desplegar detalles. Usar el
   retorno manual y comprobar que /whitefang sigue controlando su propia
   ventana. Comparar /aethermap y la configuración estable antes y después.
3. Repetir la secuencia de diagnóstico 1B.1 de abajo. Distinguir el retorno
   por selección del usuario del retorno por excepción de diagnóstico.

## HOTFIX 1B.1 · recuperación del dibujo

El propietario recuperó la interfaz al recargar el plugin. El registro local del
15/12/2026 a las 04:57:38 muestra la excepción del diagnóstico en DrawCore.
La recarga de las 05:00:49 creó otra instancia. El guard anterior conservaba
failed en memoria incluso al reabrir. El diagnóstico borraba su propia bandera
antes de lanzar la excepción. No hay evidencia de que activar Debug Mode por sí
solo causara el bloqueo.

Prueba manual pendiente con el hotfix:

1. Abrir Whitefang, activar y desactivar Debug Mode sin pulsar el diagnóstico.
   Comprobar GPS y dibujo en cada cambio.
2. Con Debug Mode activo pulsar el diagnóstico. Classic debe abrirse y quedar
   seleccionado. Elegir Whitefang y comprobar que vuelve a dibujar con GPS
   centrado, capas y tema, sin recargar el plugin. Repetir tres veces.
3. Cambiar de zona y volver al piloto. Revisar que no sobreviva la selección
   anterior ni se repita la excepción sin pulsar el botón.

Los tests del guard simulan una excepción transitoria, dos consecutivas, el
diagnóstico repetido y la liberación. No ejecutan ImGui ni el cliente.

## Informe manual del propietario sobre 0.1.0.0

PASS en instalación desde GitHub, GPS, conversión, orientación, zoom y desplazamiento,
centrado, transición territorial, interfaz adaptable, temas y capas, y estabilidad.
FAIL en el buscador, aplazado a Fase 2. Estos resultados corresponden a FFXIV
y son independientes de los tests automáticos. El texto de piloto usaba constantes.

## Validación pendiente en FFXIV para 0.1.1.0

1. Actualizar sólo Whitefang en Dalamud. Abrir /whitefang y desplegar detalles.
2. En Bentbranch acercarse al cristal y comparar GPS, marcador, mapa nativo y posición
   de la base. Anotar diferencia en X/Y. Repetir en dos salidas separadas y comprobar
   orientación al desplazarse al este y al sur. Los rótulos pueden tener desplazamiento editorial.
3. Probar rueda, botones, arrastre, centrado, selección, capas y ambos temas en ventana
   estrecha y amplia. Comprobar que el panel se pliega y que los marcadores ocultos no responden.
4. Salir del mapa 148/4 y volver. Verificar IDs activos y ausencia de POI residuales.
5. Comparar FPS, CPU y memoria durante 60 s en la misma escena con ventana cerrada y abierta.
   Registrar también ms de dibujo vectorial en detalles con Debug Mode. Repetir a zoom máximo.
6. Comprobar /aethermap, progreso, filtros, bandera, overlay, ajustes y fallback.

## Regresión automática disponible

```powershell
$env:DOTNET_CLI_HOME = "$PWD\.dotnet-cli"
$env:NUGET_PACKAGES = "$PWD\.nuget-packages"
dotnet restore .\MajoSolAetherMap.slnx --locked-mode
dotnet format .\MajoSolAetherMap.slnx --verify-no-changes --no-restore
dotnet build .\MajoSolAetherMap.slnx --configuration Debug --no-restore
dotnet build .\MajoSolAetherMap.slnx --configuration Release --no-restore
git diff --check
```


Fase 1 agregó `tests/MajoSolAetherMap.Whitefang.Tests`, un ejecutable de verificaciones sin paquetes externos y fuera del solution estable. Se ejecuta con:

```powershell
dotnet run --project .\tests\MajoSolAetherMap.Whitefang.Tests\MajoSolAetherMap.Whitefang.Tests.csproj --configuration Release
```

Comprueba que la configuración estable permanece en v2 y no contiene campos Whitefang, además de defaults Classic, round-trip aislado, enums inválidos, nombre de archivo separado, seis catálogos completos, transformaciones, zoom anclado, fallback, liberación y los cuatro tipos de geometría.

## Checklist Classic obligatorio

- `/aethermap` abre/cierra la ventana.
- Login/logout y cambio de territorio actualizan el snapshot.
- Selector, filtros, scroll, cards y progreso funcionan.
- Las seis localizaciones y fallback inglés están completos.
- Japonés y textos largos no rompen ventanas estrechas.
- Overlay respeta zoom, pan, resize, clipping, hover y filtros.
- Colocar/eliminar bandera conserva la validación de propiedad.
- Idioma y ambas opacidades persisten; reset vuelve a 1.00.
- About y recursos funcionan.
- Unload elimina handlers, tareas y recursos.

## Checklist de coexistencia futuro

- Instalación/configuración anterior abre Classic sin migración destructiva.
- Whitefang está apagado por defecto.
- Alternar motores es inmediato y no borra filtros, idioma, opacidades o zona.
- Error forzado de Whitefang devuelve a Classic en la sesión.
- Classic funciona aunque el dataset Whitefang falte o sea inválido.
- El overlay clásico no se reemplaza ni modifica.

## Tests de datos

- Toda feature tiene procedencia y revisión.
- IDs y relaciones duplicadas fallan la carga.
- Bounds/NaN/infinito y geometrías degeneradas se rechazan.
- Identidad territorio/mapa/floor debe coincidir.
- Dataset de una versión incompatible no se usa silenciosamente.
- Resultados ambiguos se etiquetan u omiten; nunca se adivinan.

## Tests runtime Whitefang futuros

- Posición y heading en puntos cardinales.
- Cambio de mapa/floor/interior.
- Follow, pan, zoom, selección y clusters.
- Resize y escalado UI.
- Modo claro/oscuro y seis idiomas.
- CPU/memoria/FPS en los escenarios de `performance.md`.
- Si hay rutas: recorrido real, alturas, desvío, llegada y transición.

## Evidencia actual

El 15 de diciembre de 2026 se obtuvieron estos resultados finales:

- formato del plugin y del proyecto de verificaciones: correcto;
- verificaciones Whitefang: 12/12;
- Debug: 0 errores, 0 warnings;
- Release: 0 errores, 0 warnings;
- paquete `0.7.6.0`: validado por `scripts/Test-ReleasePackage.ps1`;
- `git diff --check`: correcto.

No se ejecutó FFXIV, por lo que ningún punto runtime está marcado como probado.

## Procedimiento manual dentro de FFXIV

1. Compilar Release con los comandos indicados arriba.
2. Deshabilitar temporalmente la instalación estable en `/xlplugins`, sin desinstalarla ni borrar su configuración.
3. En `/xlsettings` → Experimental → Dev Plugin Locations, agregar la ruta absoluta a `src/MajoSolAetherMap/bin/x64/Release/MajoSolAetherMap.dll`.
4. Cargar el dev plugin y ejecutar `/aethermap`. Debe abrir Classic porque es el default incluso con una configuración v2 existente.
5. Verificar primero el checklist Classic completo.
6. Abrir Settings y seleccionar `Whitefang GPS · Experimental`. La ventana Classic debe cerrarse y Whitefang abrirse.
7. Viajar a Central Shroud (`TerritoryType 148`, mapa `4`), preferentemente Bentbranch Meadows.
8. Comprobar posición, orientación cardinal, botón de centrado, pan, zoom al cursor, resize y cambio claro/oscuro.
9. Buscar `Bentbranch Meadows`, seleccionar el resultado y hacer clic en el marcador. Verificar coordenadas y procedencia Lumina en el panel.
10. Activar/desactivar capas de POI y etiquetas. Confirmar que no se muestran caminos u obstáculos inventados y que aparece la advertencia de cobertura.
11. Cambiar a otro territorio: el GPS debe permanecer disponible, sin POI ni cartografía falsa.
12. Volver a Settings y seleccionar Classic. Confirmar progreso, overlay y banderas sin pérdida.
13. Para probar fallback completo, activar Debug Mode, volver a Whitefang y pulsar `Test Classic fallback`. Debe cerrarse Whitefang, abrirse Classic y quedar Classic seleccionado.
14. Descargar/recargar el plugin y repetir apertura de Classic. Revisar logs por excepciones y Plugin Statistics por tiempo de frame.

Registrar idioma, escala UI, resolución, territorio, pasos y log de cualquier fallo. Este procedimiento no está marcado como aprobado hasta que el propietario lo ejecute.

## Restauración

Restauración inmediata dentro del juego: seleccionar Classic o deshabilitar el dev plugin y volver a habilitar la instalación estable. La configuración estable v2 se conserva en `MajoSolAetherMap.json`; las preferencias experimentales viven en `MajoSolAetherMap.whitefang.experimental.json` y la versión estable no las consume.

Restauración del código: la referencia `restore/pre-whitefang-2026-12-15` y `main` continúan en `v0.7.6`. Antes de cambiar de rama debe preservarse el trabajo no committeado de Whitefang. No aplicar ni eliminar el stash preexistente `restore/pre-whitefang-2026-12-15-user-worktree`.
