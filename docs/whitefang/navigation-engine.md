# Whitefang — motor de navegación

## Estado

Diseño solamente. No se implementa hasta disponer de un grafo validado. Una línea directa al destino puede mostrarse como **referencia direccional**, nunca como ruta.

## Modelo

- `NavigationNode`: identidad, posición 3D, mapa/floor y tipo.
- `NavigationEdge`: origen, destino, longitud, modo, dirección, coste y evidencia.
- `Transition`: cruce de mapa/territorio, aetheryte, aethernet u otro transporte.
- `TravelProfile`: a pie, montura terrestre o vuelo, sujeto a desbloqueos.
- `RouteSegment`: geometría, instrucciones y fuente.

Una arista requiere evidencia de transitabilidad y revisión. Obstáculos visuales o proximidad geométrica no bastan.

## Algoritmos

- A* para rutas locales cuando exista una heurística admisible por distancia.
- Dijkstra como referencia y para grafos donde el coste multimodal invalide una heurística simple.
- Grafo jerárquico para viajes globales: conexiones entre territorios arriba, tramos locales abajo.
- Cálculo cancelable en background con resultado inmutable.

## Costes

Los costes se modelan por separado: distancia, tiempo estimado, gil y cantidad de transiciones. Las estrategias no combinan unidades sin pesos documentados:

- más rápida;
- más económica;
- sin teletransporte;
- menor distancia terrestre.

Un coste desconocido permanece desconocido; no se sustituye por cero.

## Seguimiento

Una `NavigationSession` compara posición actual contra el corredor validado, actualiza distancia y detecta llegada. Recalcula sólo tras un desvío sostenido y cancela el cálculo anterior. Las indicaciones son informativas; no se envían inputs ni acciones al juego.

## Restricciones obligatorias

- Respetar mapa, floor, altura y sentido de aristas.
- Consultar vuelo y transportes desbloqueados mediante fuentes reales.
- No atravesar territorios sin una transición documentada.
- No calcular ETA sin velocidad/modelo medido.
- Degradar a referencia direccional cuando falte cobertura.

## Validación futura

Cada ruta piloto necesita recorrido manual dentro de FFXIV, casos de alturas/puertas, desviación, cambio de territorio y datos obsoletos tras parche. La validación debe registrar versión del juego y no puede inferirse de una compilación exitosa.
