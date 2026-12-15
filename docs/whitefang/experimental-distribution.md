# Whitefang — distribución experimental

## Identidad

| Canal | InternalName | Comando | Versión | Config principal |
| --- | --- | --- | --- | --- |
| Stable | `MajoSolAetherMap` | `/aethermap` | `0.7.x` | `MajoSolAetherMap.json` |
| Whitefang | `MajoSolAetherMapWhitefang` | `/whitefang` | `0.1.x` | `MajoSolAetherMapWhitefang.json` |

Whitefang deriva además `MajoSolAetherMapWhitefang.whitefang.experimental.json` para motor y tema. No lee ni escribe los archivos Stable.

Las ventanas Classic embebidas en Whitefang reciben sufijos ImGui propios. El paquete experimental no registra el overlay pasivo sobre `AreaMap`, evitando que se duplique cuando Stable está activo. No existen contratos IPC en ninguno de los dos canales.

## Repositorio Dalamud

```text
https://raw.githubusercontent.com/majonumo/MajoSolAetherMap/refs/heads/feature/whitefang-eorzea-gps/distribution/whitefang/repo.json
```

El manifiesto apunta exclusivamente a `distribution/whitefang/latest.zip` en la misma rama. Su `InternalName` distinto impide que Dalamud lo considere una actualización de Stable.

## Instalación

1. Abrir `/xlsettings` → Experimental.
2. Agregar la URL anterior en Custom Plugin Repositories.
3. Guardar y abrir `/xlplugins`.
4. Buscar `Majo & Sol Aether Map — Whitefang GPS` e instalarlo.
5. Abrir con `/whitefang`; `/aethermap` continúa perteneciendo a Stable.
6. En Settings de Whitefang seleccionar `Whitefang GPS · Experimental`.

## Actualización

Cada actualización de código requiere aumentar la versión experimental y subir el commit fuente a `feature/whitefang-eorzea-gps`. GitHub Actions es la única fuente oficial del paquete: compila una vez, valida ese resultado, copia exactamente ese ZIP a `distribution/whitefang/latest.zip`, genera `SHA256SUMS.txt` y `repo.json`, y publica esos archivos en un commit automático de la misma rama. No se deben confirmar paquetes generados localmente.

`SOURCE_COMMIT.txt` identifica el commit fuente exacto y `BUILD_PROVENANCE.json` registra SDK, versión y hashes de Dalamud, ZIP, DLL y arte. Los cambios automáticos de distribución están excluidos del disparador y el commit usa `[skip ci]`, evitando bucles. El job sólo puede confirmar los cinco archivos generados bajo `distribution/whitefang`; cualquier otro cambio detiene la publicación.

Stable y Whitefang no deben empaquetarse consecutivamente sobre el mismo directorio Release sin limpieza intermedia: DalamudPackager puede incorporar el ZIP previo de forma recursiva. El workflow valida y elimina únicamente ese output dentro del workspace antes de compilar la identidad experimental.

## Restauración

Deshabilitar o desinstalar `MajoSolAetherMapWhitefang` desde `/xlplugins`. Stable permanece instalado con identidad, comando, configuración y repositorio propios. Para volver a probar Whitefang, reinstalarlo desde el mismo repositorio experimental.

## Reproducibilidad y automatización

El fallo original comparaba byte a byte el DLL confirmado, compilado localmente, con otro DLL recién producido en Actions. Aunque ambos paquetes tenían identidad, versión, estructura e integridad válidas, esa comparación cruzaba entornos. La procedencia confirmó una diferencia concreta: local usó .NET SDK `10.0.404`, pero Actions resolvió `10.0.405` porque el workflow pedía `10.0.x` y `global.json` permite `latestPatch`. El workflow ahora instala y verifica exactamente `10.0.404`. NuGet restaura en modo locked, pero Dalamud procede de `dalamud-distrib/latest.zip`, una entrada externa mutable que no forma parte de `packages.lock.json`. Las rutas, metadatos de CI y revisión fuente también pueden afectar los bytes del ensamblado.

El workflow conserva la igualdad byte a byte en el límite correcto: compara el DLL y el ZIP publicados con los de la misma compilación validada. Compila con `ContinuousIntegrationBuild`, `Deterministic` y `SourceRevisionId`; además registra el hash exacto del paquete y ensamblado Dalamud consumidos. Tiene permiso `contents: write` limitado por rama, no crea tags ni releases y no toca el canal Stable. GitHub Releases con tags `whitefang-v*` sigue siendo una alternativa futura que requiere autorización humana explícita.

## Validación de la primera distribución

- Stable Release: `MajoSolAetherMap 0.7.6.0`, 0 errores, 0 warnings, paquete válido.
- Whitefang Debug/Release: `MajoSolAetherMapWhitefang 0.1.0.0`, 0 errores, 0 warnings.
- Verificaciones Whitefang: 12/12.
- ZIP Whitefang limpio: 2,028,136 bytes y cuatro entradas, sin paquetes anidados.
- SHA-256 `latest.zip`: `61F72C184424E0AAB65BF9A34F050E6341425EEA4DD34F07138FA1E4BC27AFA5`.
- `pluginmaster.json`, el workflow Stable y las releases Stable permanecen sin cambios.
- No se ejecutaron pruebas dentro de FFXIV.
