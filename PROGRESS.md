# PROGRESS

## Fase 1

- Unity `6000.2.14f1`, Input System `1.16.0` en uso. El submarino reutiliza `Player/Move` y apunta con la posición del mouse.
- `Submarine.prefab` contiene el controlador, la salud y la física 2D. La escena `Assets/GameplayTest/GameplayTest.unity` tiene cámara ortográfica, paredes y obstáculos.
- Abrir la escena y pulsar Play. Probar WASD, diagonales, frenado al soltar las teclas, colisiones y apuntado. El casco gira con el desplazamiento horizontal y el visor sigue el mouse de forma independiente.
- `PlayerHealth.TakeDamage(int)` reduce la salud hasta cero. Al llegar a cero, el submarino frena y desactiva su control. `PlayerController.AimDirection` expone la dirección de apuntado.
- Verificado en Play Mode con teclado y mouse virtuales en una copia aislada. Pasaron 16 comprobaciones de escena, física, movimiento, apuntado y salud.

## Fase 2

- PlayerCombat dispara con clic izquierdo continuo. Cadencia y daño se configuran en el prefab. FirePoint sigue el apuntado existente.
- Projectile usa Rigidbody2D con detección continua, ignora los colliders del emisor y desaparece al colisionar o al vencer su tiempo de vida.
- EnemyHealth y StaticEnemy.prefab permiten probar un enemigo estático de 30 HP. Al morir el jugador deja de disparar.
- Play Mode en copia aislada verificó cadencia, daño, muerte del enemigo, inmunidad del emisor y bloqueo al morir. Abrir GameplayTest, apuntar al objetivo rojo y mantener clic izquierdo.

## IA de enemigos

- EnemyBrain implementa patrulla, detección, persecución, preparación, embestida y recuperación. EnemyMotor y EnemyAttack separan física y daño. Configure recibe objetivo y multiplicadores de salud, daño y velocidad.
- BatialEnemy combina esos componentes con el prefab visual de CreatureLab. EelAnimationAdapter ajusta intensidad, frecuencia y flexibilidad en una copia del perfil por instancia. CreatureLab mantiene orientación y simulación de la cadena.
- EnemySpawner recibe puntos, cantidad y multiplicadores y emite RoomCleared al morir todos. World debe conservar el estado de los spawns para evitar regenerarlos.
- La persecución utiliza rutas en cuadrícula alrededor de colliders estáticos. EnemyNavigation configura tamaño, margen y capas de obstáculos. La embestida tiene intervalo y probabilidad configurables en EnemyBrain. El iris señala detección y embestida en EelAnimationAdapter.
- La cabeza sigue al objetivo durante persecución, preparación y recuperación, con orientación vertical completa. La patrulla elige destinos aleatorios en dos dimensiones dentro de un radio configurable y utiliza la navegación para evitar paredes.
- Compilación y prueba básica en Play Mode verificadas en copia aislada. En GameplayTest, acercarse a la anguila, esquivar su embestida y dispararle.

## Mundo procedural

- El primer piso sortea entre el submarino industrial y el buzo de asalto. El buzo usa 12 fotogramas y encadena tres embestidas, o cuatro a mitad de vida.

- MainMenu inicia WorldTest con el submarino real. El mapa, las puertas y las trampas se importaron de OceanDungeon. Las corrientes y redes modifican el movimiento y el daño de trampas usa PlayerHealth.
- DungeonGameplay selecciona fauna por semilla, piso y habitación. Cuando sale una medusa, puede aparecer sola o en un grupo de 2 a 3. La probabilidad, el tamaño del grupo y la intensidad del color se ajustan en DungeonGameplay. La mayoría patrulla y algunas criaturas embisten. Las puertas permiten el paso libre y la fauna conserva su estado al volver a una sala.
- Las salas dejan materiales para recoger al entrar. El submarino conserva su inventario al descender.

## Algas por piso

- Se usan los atlas combinados de Kelp Lab para los pisos 1, 2 y 3, con 16 fotogramas por lado a 8 fps. Los JSON se conservan para definir el corte y la escala.
- Verificado en Play Mode el cambio de atlas y la animación en los tres pisos.

## Arte de superficie

- Las salas de WorldTest miden 19,2 × 10,8 unidades. En superficie la cámara deja un margen corto en 16:9. Las paredes se revisten con kelp y la viñeta de pantalla completa oscila suavemente con el oleaje.

- En el piso 1, WorldTest alterna entre cala, arrecife, pradera y borde de plataforma según el tipo de cuarto. El fondo y los pastos marinos tienen paralaje y deriva. Las cáusticas se calculan en un shader URP 2D.
- Los sprites de corriente, nube tóxica y géiser se animan en juego. Red y mina tienen sprites propios. El géiser y la mina conservan sus avisos visuales. Los sprites de trampa se usan también al descender.
- Verificado en Play Mode con captura de cámara, transición de habitación y carga de los cinco efectos.

## Restauración y contaminación

- Los cuartos recuperan color al recoger basura, completar minijuegos y vencer a las amenazas que forman parte del encuentro. El estado se conserva al regresar a una sala.
- El HUD muestra la contaminación pendiente de la sala. Los cuartos con objetivos empiezan en 100 % y llegan a 0 % al completarlos. El impacto de extracción y consumo determina la dificultad al descender.
- El primer piso usa las cinco hojas animadas de basura del ZIP. Los sprites se muestran a mayor escala.

## Contratos previstos para la integración

- Spawns y habitaciones: World aporta identificadores estables de piso, habitación y spawn, junto con la posición. Gameplay guarda el estado por esos identificadores durante la partida.
- Transición de piso: World conserva y reposiciona la instancia del jugador y notifica un descenso confirmado una vez por nuevo piso. Gameplay recalcula la dificultad al recibir esa notificación. Cambiar de habitación conserva la dificultad vigente.

Pendiente conectar los recursos y las mejoras a la partida procedural y calcular el impacto ambiental y los debuffs al descender.




## CreatureLab

- Anguila, pez y medusa comparten perfiles visuales, simulación de cadenas y malla procedural. El adaptador de IA existente conserva sus controles por instancia.
- Pixelación opcional por criatura, con cuadrícula en unidades de mundo, muestreo Point y sin cambios al renderer global. El Inspector permite duplicar, variar, previsualizar y guardar perfiles y prefabs visuales.
- Verificado en Unity 6000.2.14f1 con URP 2D en una copia aislada: carga de los tres perfiles, salida pixelada y vuelta a la malla original en Play Mode.
