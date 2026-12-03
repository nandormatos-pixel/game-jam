# Recursos y mejoras

## DifficultyManager

En `WorldTest`, `DungeonGameplay` usa `IFloorRules` y suscribe `ResourceInventory.Extracted` y `ResourceInventory.Consumed` a `DifficultyManager`. Cada `ResourceAmount` identifica el material y sus unidades. `ExtractionImpact` usa el peso de extracción y `Impact` el de consumo.

Romper una mena suma 2 puntos por unidad de hierro u oro. Extraer petróleo suma 4 por unidad. Refinar y gastar esos materiales no vuelve a sumar impacto. La chatarra tiene peso cero en extracción y consumo. Recoger biomasa tiene peso cero y gastarla suma 3 puntos por unidad. El inventario descuenta el costo completo antes de emitir `Consumed` por material y grado, incluidos los de peso cero. Las operaciones rechazadas no emiten eventos.

El impacto se acumula durante la partida y se aplica al confirmar el descenso. Cada bloque iniciado de 20 puntos añade un enemigo élite por habitación de combate, hasta ocupar los puntos de aparición disponibles. Los élites usan una paleta rosa y naranja y tienen más salud, daño y velocidad.

## World Systems

En `WorldTest`, cada piso se genera con 14 habitaciones. La chatarra flota en las salas de inicio y de recursos y se recoge con la red (**F**) al acercarse. Las menas de hierro y oro se taladran con **E** y abastecen saldos distintos. El clic izquierdo dispara el arma principal.

Los encuentros hostiles bloquean los pasos hasta que se derrota a sus enemigos. La fauna ambiental sigue presente. Cada jefe protege la salida de su piso. Las estaciones de rescate y reparación se abren con **E** y devuelven al submarino a la misma sala al salir del reto.

Al cruzar una salida entre pisos, `IFloorTransitionGate` permite que `DungeonGameplay` abra `DescentWorkshop` antes del descenso. **Descender** cierra el taller, confirma la transición y aplica el impacto acumulado. El taller permite transformar una unidad de hierro u oro crudo y una de petróleo en una unidad refinada.

`ExpeditionHud` muestra la salud de `PlayerHealth` y los saldos de `ResourceInventory`. `ResourceDefinition` define el color, escala, flotación y spritesheet de cada recogible.

- Mantener la misma instancia de `Submarine` durante la partida. `ResourceInventory`, `PlayerUpgrades` y `PlayerHealth` viven en el prefab y conservan su estado mientras la instancia se reposiciona. Si un descenso descarga la escena que contiene el jugador, preservar el jugador con `DontDestroyOnLoad` desde World o moverlo a una escena persistente antes de descargar. Crear un jugador nuevo al reiniciar la partida.
- Mantener un `ResourceSpawnState` por partida y seleccionar el asset `FloorResourceProfile` correspondiente al piso. Sus slots definen los tipos y cantidades disponibles. Un ID de slot omitido no genera un recurso.
- Construir un `ResourceSpawnKey(floorId, roomId, spawnId)` estable. Usar IDs de la generación del mapa en lugar de índices dependientes del orden de carga. Llamar `state.TrySpawn(key, profile, pickupPrefab, position, roomRoot)` al poblar la habitación. El método devuelve el pickup o `null` si el slot no aplica, ya se recogió o ya está activo. El padre permite destruir los pickups de la sala al descargarla. `state.IsCollected(key)` consulta la recogida.
- Para drops, añadir `EnemyResourceDrop` al prefab o instancia y asignar el prefab de pickup y su contenido. Llamar `Configure(state, dropKey, roomRoot)` con un `SpawnId` reservado para el drop y estable respecto al ID del enemigo. Guardar el enemigo derrotado a partir de `EnemyHealth.Died`. El evento `Dropped(key, amount, position)` del componente permite guardar el descriptor del drop. Al volver a la sala, recrearlo con `state.TrySpawn(key, amount, pickupPrefab, position, roomRoot)`; el mismo estado impide duplicar los drops recogidos. Un drop sin configurar también funciona como pickup local.

## Inventario y compras

- `GetQuantity(resource)` consulta el saldo base y `GetQuantity(resource, true)` el refinado. `ResourceAmount` permite marcar un costo como refinado. `CanAfford(cost)` comprueba una lista y `TryConsume(cost)` la descuenta de forma atómica. El catálogo tiene cinco tipos y el hierro y el oro conservan su identidad al refinarlos.
- Cada elemento de `UpgradeDefinition.tiers` define el incremento y el costo de un nivel. `MaxLevel` corresponde al número de elementos. Usar `GetTier(playerUpgrades.GetLevel(upgrade))` para consultar la próxima compra y `PlayerUpgrades.TryPurchase(upgrade)` para intentarla.
- Los incrementos se suman a los valores base del Inspector. Daño, salud máxima y reparación usan unidades enteras. Aumentar la salud máxima conserva la salud actual. La reparación restaura salud hasta el máximo, consume un nivel de su propio asset y se rechaza si la salud está completa. Un jugador derrotado no puede comprar.
- Para mostrar las estadísticas del arma, consultar `PlayerCombat.Damage`, `ShotsPerSecond`, `ProjectilesPerShot` y `ProjectileSpeed`. Los niveles de cadencia y proyectiles se reflejan en el color y la cantidad de cañones visibles en el taller y en el submarino.
