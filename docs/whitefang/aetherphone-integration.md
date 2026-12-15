# Whitefang — integración futura con Aetherphone

## Estado

No implementada. La revisión pública del repositorio y documentación de Aetherphone no reveló un contrato IPC estable para abrir AetherMap, buscar destinos o consultar rutas. No se registrarán nombres ni payloads ficticios.

Repositorio consultado: https://github.com/XeldarAlz/FFXIV-Aetherphone

## Principios

- Integración opcional, descubierta en runtime y sin dependencia de compilación.
- Contrato versionado y documentado por ambos proyectos.
- DTO mínimos, serializables y sin tipos internos de UI.
- Timeouts/fallos no afectan Classic ni Whitefang standalone.
- Cero datos del personaje enviados a servicios externos por esta integración.
- `Dispose` desregistra proveedores/suscriptores.

## Capacidades candidatas, no contratos

- abrir la ventana en un destino;
- buscar POI;
- solicitar una ruta cuando exista cobertura;
- consultar navegación activa;
- cancelar navegación informativa.

Estos nombres describen casos de uso, no endpoints IPC aprobados.

## Trabajo previo necesario

1. Confirmar con mantenedores de Aetherphone el mecanismo admitido.
2. Acordar namespace, versión, tipos, errores y ownership.
3. Documentar compatibilidad y ciclo de vida.
4. Implementar un adaptador separado `AetherphoneBridge`.
5. Probar ausencia, versión incompatible, reload y excepciones remotas.
6. Revisar licencias: Aetherphone declara AGPL-3.0-or-later; no copiar código sin análisis de compatibilidad con este proyecto MIT.

## Exclusiones

- No modificar el repositorio de Aetherphone.
- No incorporar su backend/Aethernet.
- No crear dependencia obligatoria.
- No implementar IPC antes de estabilizar cartografía y navegación local.
