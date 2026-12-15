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

Cada actualización requiere aumentar la versión experimental, limpiar el output Release, compilar con `WhitefangExperimental=true`, validar el ZIP, reemplazar únicamente `distribution/whitefang/latest.zip`, regenerar `repo.json`, hacer commit y subir la rama experimental. Dalamud compara la versión del manifiesto experimental sin relacionarla con `0.7.x`.

Stable y Whitefang no deben empaquetarse consecutivamente sobre el mismo directorio Release sin limpieza intermedia: DalamudPackager puede incorporar el ZIP previo de forma recursiva. El workflow valida y elimina únicamente ese output dentro del workspace antes de compilar la identidad experimental.

## Restauración

Deshabilitar o desinstalar `MajoSolAetherMapWhitefang` desde `/xlplugins`. Stable permanece instalado con identidad, comando, configuración y repositorio propios. Para volver a probar Whitefang, reinstalarlo desde el mismo repositorio experimental.

## Automatización evaluada

`.github/workflows/whitefang-experimental.yml` compila y valida la rama, ejecuta checks y publica un artifact temporal de Actions. Tiene `contents: read` y no crea tags ni releases. GitHub Releases con tags `whitefang-v*` es una alternativa futura para no versionar ZIPs en Git, pero no debe activarse sin autorización humana explícita para crear el primer tag/release experimental.

## Validación de la primera distribución

- Stable Release: `MajoSolAetherMap 0.7.6.0`, 0 errores, 0 warnings, paquete válido.
- Whitefang Debug/Release: `MajoSolAetherMapWhitefang 0.1.0.0`, 0 errores, 0 warnings.
- Verificaciones Whitefang: 12/12.
- ZIP Whitefang limpio: 2,028,136 bytes y cuatro entradas, sin paquetes anidados.
- SHA-256 `latest.zip`: `61F72C184424E0AAB65BF9A34F050E6341425EEA4DD34F07138FA1E4BC27AFA5`.
- `pluginmaster.json`, el workflow Stable y las releases Stable permanecen sin cambios.
- No se ejecutaron pruebas dentro de FFXIV.
