using System;
using System.Collections.Generic;
using OceanDungeon.UI;
using OceanDungeon.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace ODS14.Gameplay
{
    [DefaultExecutionOrder(50)]
    [RequireComponent(typeof(DungeonWorld))]
    [DisallowMultipleComponent]
    public sealed class DungeonGameplay : MonoBehaviour, IFloorRules, IFloorTransitionGate
    {
        private const float DepositWallClearance = .7f;
        [SerializeField] private EnemyBrain[] enemyPrefabs;
        [SerializeField, Min(0)] private int minEnemies = 1;
        [SerializeField, Min(0)] private int maxEnemies = 2;
        [Header("Cooperativo local")]
        [SerializeField, Min(1f)] private float duoEnemyHealth = 1.35f;
        [SerializeField, Min(1f)] private float duoBossHealth = 1.6f;
        [SerializeField] private Color secondHullTint = new Color(1f, .62f, .28f);
        private bool duoFloor;
        private LocalPilot firstPilot, secondPilot;
        private ResourceInventory secondInventory;
        private CrewWorkshop crewWorkshop;
        private Camera sharedCamera;
        private float roomCameraSize;
        [SerializeField, Range(.65f,1f)] private float sharedCameraZoom = .84f;

        [Header("Medusas")]
        [Tooltip("Probabilidad de formar un grupo cuando el punto de aparición elige una medusa.")]
        [SerializeField, Range(0f, 1f)] private float jellyfishGroupChance = .65f;
        [SerializeField, Range(2, 12)] private int minJellyfishPerGroup = 2;
        [SerializeField, Range(2, 12)] private int maxJellyfishPerGroup = 3;
        [Header("Aspecto de la fauna")]
        [SerializeField, Range(0f, 1f)] private float wildlifeColorVariation = .22f;
        [Header("Referencias")]
        [SerializeField] private GameMenu menu;
        [SerializeField] private FloorResourceProfile resources;
        [SerializeField] private ResourcePickup pickupPrefab;
        [SerializeField] private PanelSettings workshopPanel;
        [SerializeField] private UpgradeDefinition[] workshopUpgrades = Array.Empty<UpgradeDefinition>();
        [Header("Interfaz")]
        [SerializeField, Range(.75f, 2f)] private float hudScale = 1.35f;

        [Header("First-floor boss")]
        [SerializeField] private SubmarineBossArt firstFloorBossArt = new();
        [SerializeField, Min(1f)] private float firstFloorBossHealthMultiplier = 6f;
        [SerializeField, Min(.1f)] private float firstFloorBossSpeed = 4.8f;
        [SerializeField, Range(0f, 1f)] private float firstFloorDiverChance = .5f;
        [SerializeField, Min(1f)] private float firstFloorDiverHealthMultiplier = 8f;
        [SerializeField, Min(1f)] private float crabHealthMultiplier = 7f;
        [SerializeField, Min(1f)] private float anglerHealthMultiplier = 8f;
        [SerializeField] private DepthEncounterArt depthArt = new();

        [Header("Early floors")]
        [SerializeField] private FloorEncounterArt floorArt = new();
        [SerializeField] private Projectile diverProjectile;
        [SerializeField, Min(.1f)] private float diverSpeed = 3.15f;
        [SerializeField, Min(1f)] private float diverAttackRange = 5.25f;
        [SerializeField, Min(.8f)] private float diverPreferredDistance = 3.65f;

        private readonly DifficultyManager difficulty = new();
        private ResourceSpawnState resourceSpawns = new();
        private ResourceInventory inventory;
        private EnemyBrain[] deepWildlife;
        private DescentWorkshop workshop;
        private SubmarineGathering gathering;

        private DungeonWorld world;
        private PlayerHealth health;
        private PlayerController controller;
        private ExpeditionMusic music;
        private RoomRestoration restoration;
        private float pendingHazardDamage;
        private bool gameOverShown;

        private void Awake()
        {
            world = GetComponent<DungeonWorld>();
            music = gameObject.AddComponent<ExpeditionMusic>();
            restoration = gameObject.AddComponent<RoomRestoration>();
            restoration.Configure(Camera.main);
            if (world.Player == null) return;

            inventory = world.Player.GetComponent<ResourceInventory>();
            health = world.Player.GetComponent<PlayerHealth>();
            controller = world.Player.GetComponent<PlayerController>();
            if (health != null && inventory != null)
            {
                if (CrewSetup.Second >= 0)
                {
                    var buddy = Instantiate(world.Player, world.Player.position, world.Player.transform.rotation);
                    buddy.name = "Submarino J2";
                    world.SecondPlayer = buddy;
                    secondPilot = AssignPilot(buddy, 2, CrewSetup.Second);
                    secondInventory = buddy.GetComponent<ResourceInventory>();
                    secondPilot.Tools = buddy.gameObject.AddComponent<SubmarineGathering>();
                    secondPilot.Tools.Configure(world, secondPilot.Health, secondInventory);
                    if (buddy.TryGetComponent<HazardTarget>(out var hazard))
                    {
                        hazard.UseManualMovement();
                        float accumulated = 0f;
                        hazard.BindHealth(amount => {
                            accumulated += amount;
                            int damage = Mathf.FloorToInt(accumulated);
                            accumulated -= damage;
                            secondPilot.Health.TakeDamage(damage);
                        }, () => secondPilot.Health.IsAlive);
                    }
                    sharedCamera = Camera.main;
                }
                firstPilot = AssignPilot(world.Player, 1, CrewSetup.First);
                if (secondPilot != null)
                {
                    firstPilot.Partner = secondPilot;
                    secondPilot.Partner = firstPilot;
                    health.Partner = secondPilot.Health;
                    secondPilot.Health.Partner = health;
                }
                gathering = gameObject.AddComponent<SubmarineGathering>();
                firstPilot.Tools = gathering;
                gathering.Configure(world, health, inventory);
                var catalog = new List<ResourceDefinition>(GetAvailableResources()).ToArray();
                gameObject.AddComponent<ExpeditionHud>().Configure(world, health, inventory, catalog, gathering,
                    hudScale, restoration);
                if (secondPilot != null)
                    secondPilot.gameObject.AddComponent<ExpeditionHud>().Configure(world, secondPilot.Health,
                        secondInventory, catalog, secondPilot.Tools, hudScale, restoration);
                if (resources != null && resources.TryGetContents("oil", out var fuel))
                {
                    crewWorkshop = gameObject.AddComponent<CrewWorkshop>();
                    crewWorkshop.Configure(firstPilot, secondPilot, menu, catalog, fuel.Resource, workshopUpgrades);
                    workshop = gameObject.AddComponent<DescentWorkshop>();
                    workshop.Configure(workshopPanel, menu, inventory, world.Player.GetComponent<PlayerUpgrades>(),
                        world.Player.GetComponent<PlayerCombat>(), health, controller, fuel.Resource, catalog, workshopUpgrades);
                }
            }
            if (health != null && world.Player.TryGetComponent<HazardTarget>(out var hazards))
            {
                hazards.UseManualMovement();
                hazards.BindHealth(ApplyHazardDamage, () => health != null && health.IsAlive);
            }
        }

        private static LocalPilot AssignPilot(Rigidbody2D body, int seat, int device)
        {
            var pilot = body.gameObject.AddComponent<LocalPilot>();
            pilot.Seat = seat;
            pilot.DeviceId = device;
            body.GetComponent<PlayerController>().Pilot = pilot;
            return pilot;
        }

        private void FixedUpdate()
        {
            if (world == null || world.CurrentRoom == null) return;
            KeepInsideRoom(world.Player);
            if (secondPilot != null) KeepInsideRoom(world.SecondPlayer);
        }

        private void KeepInsideRoom(Rigidbody2D submarine)
        {
            if (submarine == null) return;
            var room = world.CurrentRoom;
            Vector2 center = room.transform.position;
            Vector2 half = room.Size * .5f;
            // Door triggers extend into the room, allowing passage.
            Vector2 min = center - half + Vector2.one * .25f;
            Vector2 max = center + half - Vector2.one * .25f;
            Vector2 position = submarine.position;
            Vector2 corrected = new Vector2(Mathf.Clamp(position.x, min.x, max.x),
                Mathf.Clamp(position.y, min.y, max.y));
            if (corrected == position) return;

            submarine.position = corrected;
            Vector2 velocity = submarine.linearVelocity;
            if (corrected.x != position.x) velocity.x = 0f;
            if (corrected.y != position.y) velocity.y = 0f;
            submarine.linearVelocity = velocity;
            submarine.GetComponent<PlayerController>()?.ResetMotorVelocity();
        }

        private void LateUpdate()
        {
            if (secondPilot == null || sharedCamera == null || world.CurrentRoom == null) return;
            Vector2 a = health.transform.position, b = secondPilot.transform.position;
            Vector2 separation = a - b;
            float size = Mathf.Clamp(Mathf.Max(Mathf.Abs(separation.y), Mathf.Abs(separation.x) /
                sharedCamera.aspect) * .5f + 2f, roomCameraSize * sharedCameraZoom, roomCameraSize);
            Vector2 center = world.CurrentRoom.transform.position;
            Vector2 offset = (a + b) * .5f - center;
            float margin = roomCameraSize - size;
            offset.x = Mathf.Clamp(offset.x, -margin * sharedCamera.aspect, margin * sharedCamera.aspect);
            offset.y = Mathf.Clamp(offset.y, -margin, margin);
            float blend = 1f - Mathf.Exp(-8f * Time.deltaTime);
            sharedCamera.orthographicSize = Mathf.Lerp(sharedCamera.orthographicSize,size,blend);
            var position = sharedCamera.transform.position;
            sharedCamera.transform.position = Vector3.Lerp(position,new Vector3(center.x+offset.x,center.y+offset.y,position.z),blend);
        }

        private void OnEnable()
        {
            world.RoomEntered += EnterRoom;
            world.FloorStarted += restoration.ResetFloor;
            world.RoomExited += ExitRoom;
            if (inventory != null)
            {
                inventory.Extracted += difficulty.RecordExtraction;
                inventory.Consumed += difficulty.RecordConsumption;
                if (secondInventory != null)
                {
                    secondInventory.Extracted += difficulty.RecordExtraction;
                    secondInventory.Consumed += difficulty.RecordConsumption;
                }
            }
        }

        private void OnDisable()
        {
            world.RoomEntered -= EnterRoom;
            world.FloorStarted -= restoration.ResetFloor;
            world.RoomExited -= ExitRoom;
            if (inventory != null)
            {
                inventory.Extracted -= difficulty.RecordExtraction;
                inventory.Consumed -= difficulty.RecordConsumption;
                if (secondInventory != null)
                {
                    secondInventory.Extracted -= difficulty.RecordExtraction;
                    secondInventory.Consumed -= difficulty.RecordConsumption;
                }
            }
        }

        public FloorContext CreateFirstFloor()
        {
            resourceSpawns = new ResourceSpawnState();
            return ConfigureParty(difficulty.Start(GetResourceNames()));
        }

        public FloorContext CreateNextFloor(FloorContext previous) =>
            ConfigureParty(difficulty.Descend(previous, GetResourceNames()));

        private FloorContext ConfigureParty(FloorContext floor)
        {
            duoFloor = secondPilot != null;
            if (duoFloor)
            {
                var visual = secondPilot.GetComponentInChildren<SubmarineVisual>();
                if (visual != null) visual.GetComponent<SpriteRenderer>().color = secondHullTint;
            }
            return duoFloor ? new FloorContext(floor.Floor, floor.ResourceTypes, floor.ExtraEnemies,
                floor.EnemyHealthMultiplier * duoEnemyHealth, floor.Debuff, floor.Impact) : floor;
        }

        public bool TryDelayDescent(FloorContext current, Action continueDescent)
        {
            if (CleanupMinigame.Active != null) CleanupMinigame.Active.Abandon();
            if (crewWorkshop != null && (secondPilot != null || firstPilot.UsingPad)) return crewWorkshop.Open(current.Floor, continueDescent);
            return workshop != null && health.IsAlive &&
                workshop.Open(current.Floor, GetComponent<SurfaceRoomArt>()?.WorkshopBackdrop, continueDescent);
        }

        private IEnumerable<string> GetResourceNames()
        {
            foreach (var resource in GetAvailableResources())
                yield return resource.DisplayName;
        }

        private IEnumerable<ResourceDefinition> GetAvailableResources()
        {
            var definitions = new HashSet<ResourceDefinition>();
            if (resources != null)
                definitions.UnionWith(resources.Definitions);
            if (enemyPrefabs != null)
                foreach (var prefab in enemyPrefabs)
                    if (prefab != null && prefab.TryGetComponent<EnemyResourceDrop>(out var drop) &&
                        drop.Resource != null)
                        definitions.Add(drop.Resource);
            return definitions;
        }

        private void Update()
        {
            if (!gameOverShown && health != null && !health.IsAlive && (secondPilot == null || !secondPilot.Health.IsAlive) && menu != null)
            {
                gameOverShown = true;
                if (CleanupMinigame.Active != null) CleanupMinigame.Active.Abandon();
                music.Stop();
                menu.ShowGameOver();
            }
        }

        private void ApplyHazardDamage(float amount)
        {
            pendingHazardDamage += amount;
            int whole = Mathf.FloorToInt(pendingHazardDamage + .00001f);
            if (whole <= 0) return;
            pendingHazardDamage = Mathf.Max(0f, pendingHazardDamage - whole);
            health.TakeDamage(whole);
        }

        private void EnterRoom(RoomView room, bool firstVisit)
        {
            if (CleanupMinigame.Active != null) CleanupMinigame.Active.Abandon();
            if (secondPilot != null)
            {
                var buddy = world.SecondPlayer;
                Vector2 inwards = ((Vector2)room.transform.position - world.Player.position).normalized;
                if (inwards == Vector2.zero) inwards = Vector2.right;
                buddy.position = world.Player.position + inwards * 1.4f;
                buddy.transform.position = buddy.position;
                buddy.linearVelocity = Vector2.zero;
                secondPilot.GetComponent<PlayerController>().ResetMotorVelocity();
                if (sharedCamera != null) roomCameraSize = sharedCamera.orthographicSize;
                if (room.Data.Kind == RoomKind.Start && firstVisit)
                {
                    if (!health.IsAlive) health.Revive();
                    if (!secondPilot.Health.IsAlive) secondPilot.Health.Revive();
                }
            }
            controller?.ResetMotorVelocity();
            restoration.Enter(room, firstVisit);
            if (!firstVisit) return;
            int currentFloor = world.Context.Floor;
            if (currentFloor <= 3)
            {
                var doors = currentFloor switch
                {
                    1 => floorArt.Kelp(),
                    2 => depthArt.IronGate(),
                    _ => depthArt.JawGate()
                };
                string doorName = currentFloor == 1 ? "Puerta de algas" :
                    currentFloor == 2 ? "Portón oxidado" : "Puerta mandíbula";
                foreach (var door in room.GetComponentsInChildren<DoorTrigger>())
                {
                    if (door.IsExit)
                    {
                        if (currentFloor < 3) FloorSpiral.Attach(door, depthArt.Spiral(currentFloor));
                    }
                    else AnimatedPassage.Attach(door, room, world.Player, doors, doorName,
                        currentFloor == 3 ? 4 : -1);
                }
            }

            if (room.Data.Kind == RoomKind.Exit && world.Context.Floor <= 3 && health != null)
            {
                SpawnFloorBoss(room);
                return;
            }

            bool safeRoom = room.Data.Kind == RoomKind.Start || room.Data.Kind == RoomKind.Resource;
            bool placedTrash = (currentFloor == 1 || room.Data.Kind != RoomKind.Start) && SpawnTrash(room, safeRoom);
            if (safeRoom)
            {
                bool startRoom = room.Data.Kind == RoomKind.Start;
                bool oddFloor = currentFloor % 2 == 1;
                if (startRoom == oddFloor) SpawnCleanupStation(room, currentFloor == 2 ? CleanupTask.RescueDolphin
                    : currentFloor == 3 ? CleanupTask.RescueTurtle : CleanupTask.RescueFish);
                if (!startRoom || !oddFloor) SpawnCleanupStation(room, CleanupTask.RepairPipe);
                if (!startRoom && currentFloor > 1)
                    SpawnCleanupStation(room, currentFloor == 2 ? CleanupTask.Filter : CleanupTask.Sonar);
                if (!placedTrash)
                {
                    var scrap = SpawnResource(room, "scrap", new Vector2(0f, room.Size.y * .2f));
                    if (scrap != null)
                    {
                        scrap.NeedsNet = true;
                        scrap.Collected += restoration.Register(room);
                    }
                }
                if (room.Data.Kind == RoomKind.Resource)
                {
                    float edgeX = room.Size.x * .5f - DepositWallClearance;
                    SpawnVeins(room);
                    SpawnResource(room, "oil", new Vector2(edgeX, room.Size.y * .28f));
                }
                room.MarkCleared();
                return;
            }
            if (health == null)
                return;

            var points = new List<Transform>(room.EnemySpawnPoints);
            var grid = room.Data.Grid;
            var floor = world.Context;
            int roomSeed = unchecked(world.RunSeed * 16777619 ^ floor.Floor * 73856093 ^
                grid.x * 19349663 ^ grid.y * 83492791);
            var random = new System.Random(roomSeed);
            for (int i = points.Count - 1; i > 0; i--)
            {
                int other = random.Next(i + 1);
                (points[i], points[other]) = (points[other], points[i]);
            }
            int min = Mathf.Clamp(minEnemies, 0, points.Count);
            int max = Mathf.Clamp(maxEnemies, min, points.Count);
            if (currentFloor is 2 or 3 && max >= 2)
            {
                foreach (var candidate in world.Layout.Rooms.Values)
                {
                    if (candidate.Kind != RoomKind.Normal) continue;
                    if (candidate == room.Data) min = Mathf.Max(min, 2);
                    break;
                }
            }
            int regularCount = random.Next(min, max + 1);
            int eliteCount = Mathf.Min(points.Count - regularCount, floor.ExtraEnemies);
            int count = regularCount + eliteCount;

            var encounter = new GameObject("Encounter").transform;
            encounter.SetParent(room.Content, false);
            var spawner = encounter.gameObject.AddComponent<EnemySpawner>();
            spawner.RoomCleared += room.MarkCleared;
            room.SetLocked(count > 0);
            if (currentFloor <= 3 && (currentFloor == 2 || diverProjectile != null))
                SpawnFloorEnemies(room, encounter, spawner, points, count, eliteCount, roomSeed);
            else
                room.MarkCleared();

            SpawnAmbientWildlife(room, points, count, random, spawner);
        }

        private void SpawnAmbientWildlife(RoomView room, List<Transform> points, int occupied, System.Random random,
            EnemySpawner spawner)
        {
            if (enemyPrefabs == null || enemyPrefabs.Length == 0)
                return;
            var deepPrefabs = world.Context.Floor is 2 or 3 ? GetDeepWildlife() : Array.Empty<EnemyBrain>();
            int selection = random.Next(enemyPrefabs.Length + deepPrefabs.Length);
            var prefab = selection < enemyPrefabs.Length ? enemyPrefabs[selection] : deepPrefabs[selection - enemyPrefabs.Length];
            if (prefab == null)
                return;

            var wildlife = new GameObject("Fauna marina").transform;
            wildlife.SetParent(room.Content, false);
            Vector2 center = room.transform.position;
            Vector2 position = occupied < points.Count ? (Vector2)points[occupied].position
                : center + new Vector2(0f, room.Size.y * .2f);
            SpawnWildlife(prefab, position, wildlife, random, room.Data.Locked && random.NextDouble() < .20,
                room, spawner);
            if (prefab.TryGetComponent<EnemyResourceDrop>(out var drop) && drop.Contents.IsValid)
                resourceSpawns.TrySpawn(Key(room, "salvage-0"), drop.Contents, pickupPrefab,
                    center + Vector2.down * .9f, room.Content);
        }

        private ResourceAmount GetBiomass(int quantity)
        {
            if (enemyPrefabs == null) return default;
            foreach (var prefab in enemyPrefabs)
                if (prefab != null && prefab.TryGetComponent<EnemyResourceDrop>(out var drop) && drop.Resource != null)
                    return new ResourceAmount(drop.Resource, quantity);
            return default;
        }

        private EnemyBrain[] GetDeepWildlife()
        {
            if (deepWildlife != null) return deepWildlife;
            var prefabs = Resources.LoadAll<GameObject>("DeepWildlife");
            Array.Sort(prefabs, (a, b) => StringComparer.Ordinal.Compare(a.name, b.name));
            deepWildlife = Array.ConvertAll(prefabs, prefab => prefab.GetComponent<EnemyBrain>());
            return deepWildlife;
        }

        private void SpawnWildlife(EnemyBrain prefab, Vector2 center, Transform parent,
            System.Random random, bool aggressive, RoomView room, EnemySpawner spawner)
        {
            bool jellyfish = prefab.TryGetComponent<EelAnimationAdapter>(out var adapter) && adapter.IsJellyfish;
            int members = 1;
            if (jellyfish && random.NextDouble() < jellyfishGroupChance)
            {
                int min = Mathf.Clamp(minJellyfishPerGroup, 2, 12);
                int max = Mathf.Clamp(maxJellyfishPerGroup, min, 12);
                members = random.Next(min, max + 1);
            }
            float angleOffset = (float)random.NextDouble() * Mathf.PI * 2f;
            for (int member = 0; member < members; member++)
            {
                float angle = angleOffset + member * Mathf.PI * 2f / members;
                Vector2 offset = members > 1 ? new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 1.15f : Vector2.zero;
                float size = jellyfish
                    ? .40f + .17f * (float)random.NextDouble()
                    : .73f + .50f * (float)random.NextDouble();
                bool attacks = !jellyfish && aggressive && member == 0;
                var creature = Instantiate(prefab, center + offset, Quaternion.identity, parent);
                creature.transform.localScale = new Vector3(size, size, 1f);
                creature.SetAggression(attacks);
                creature.Configure(health, world.Context.EnemyHealthMultiplier, 1f, 1f);
                if (attacks && world.Context.Floor is (2 or 3))
                    creature.GetComponent<EnemyAttack>().EnableContactDamage();
                if (creature.TryGetComponent<EnemyResourceDrop>(out var drop))
                    drop.Configure(resourceSpawns, Key(room, $"wildlife-{member}"), room.Content);
                if (attacks)
                {
                    spawner.TrackEnemy(creature.GetComponent<EnemyHealth>());
                    TrackDefeat(room, creature.GetComponent<EnemyHealth>());
                }
                if (creature.TryGetComponent<EelAnimationAdapter>(out var visual))
                {
                    visual.ApplyWildlifeAppearance(size, (float)random.NextDouble(), wildlifeColorVariation);
                    if (attacks) visual.ApplyElitePalette(Mathf.Clamp01(wildlifeColorVariation * 1.5f));
                    visual.ApplyDepthPalette(world.Context.Floor);
                }
            }
        }

        private bool SpawnTrash(RoomView room, bool safeRoom)
        {
            var sprites = floorArt.Trash(world.Context.Floor);
            if (sprites.Length == 0 || resources == null || pickupPrefab == null ||
                !resources.TryGetContents("scrap", out var scrap)) return false;

            var grid = room.Data.Grid;
            int first = unchecked((world.RunSeed ^ grid.x * 397 ^ grid.y * 7919) & int.MaxValue) % sprites.Length;
            int count = safeRoom ? 1 : 2;
            var amount = safeRoom ? scrap : new ResourceAmount(scrap.Resource, 1);
            for (int i = 0; i < count; i++)
            {
                Vector2 local = safeRoom
                    ? new Vector2(0f, room.Size.y * .20f)
                    : new Vector2((i == 0 ? -.23f : .23f) * room.Size.x, (i == 0 ? -.15f : .15f) * room.Size.y);
                var pickup = resourceSpawns.TrySpawn(Key(room, $"trash-{i}"), amount, pickupPrefab,
                    room.transform.TransformPoint(local), room.Content);
                if (pickup == null) continue;
                pickup.name = "Basura";
                pickup.NeedsNet = true;
                pickup.SetWorldArtwork(sprites[(first + i) % sprites.Length]);
                pickup.Collected += restoration.Register(room);
            }
            return true;
        }

        private void SpawnFloorEnemies(RoomView room, Transform encounter, EnemySpawner spawner,
            List<Transform> points, int count, int eliteCount, int seed)
        {
            int floor = world.Context.Floor;
            bool green = floor == 3;
            ResourceAmount drop = GetBiomass(2);
            for (int i = 0; i < count; i++)
            {
                bool alternate = ((seed ^ i) & 1) != 0;
                bool diver = floor == 1 || green && !alternate;
                var kind = green ? CloseRangeEnemy.Kind.Bubble :
                    alternate ? CloseRangeEnemy.Kind.Punch : CloseRangeEnemy.Kind.Drill;
                string name = diver ? (green ? "Buzo verde" : "Buzo negro") : kind switch
                {
                    CloseRangeEnemy.Kind.Drill => "Robot taladro",
                    CloseRangeEnemy.Kind.Punch => "Robot de puño",
                    _ => "Burbuja verde"
                };
                var enemy = new GameObject(name);
                enemy.transform.SetParent(encounter, false);
                enemy.transform.position = points[i].position;
                bool elite = i >= count - eliteCount;
                if (diver)
                    enemy.AddComponent<RangedDiver>().Configure(health, diverProjectile, floorArt.Swim(green),
                        floorArt.Attack(green), diverSpeed, diverAttackRange, diverPreferredDistance, green, elite,
                        world.Context.EnemyHealthMultiplier, i);
                else
                    enemy.AddComponent<CloseRangeEnemy>().Configure(room, health, kind, floorArt.CloseEnemy(kind),
                        world.Context.EnemyHealthMultiplier, elite, i);
                var enemyHealth = enemy.GetComponent<EnemyHealth>();
                if (drop.IsValid)
                {
                    var key = Key(room, $"enemy-{i}");
                    enemyHealth.Died += dead => resourceSpawns.TrySpawn(key, drop, pickupPrefab,
                        dead.transform.position, room.Content);
                }
                spawner.TrackEnemy(enemyHealth);
                TrackDefeat(room, enemyHealth);
            }
            if (count == 0) room.MarkCleared();
        }

        private void SpawnFloorBoss(RoomView room)
        {
            int floor = world.Context.Floor;
            int seed = unchecked(world.RunSeed * 397 ^ room.Data.Grid.x * 19349663 ^ room.Data.Grid.y * 83492791);
            var diverArt = floor == 1 && new System.Random(seed).NextDouble() < firstFloorDiverChance
                ? DiverBoss.LoadArt() : null;
            string bossName = floor switch
            {
                1 => diverArt != null ? "Buzo de asalto" : "Submarino industrial",
                2 => "Cangrejo blindado",
                _ => "Pez abisal"
            };
            var boss = new GameObject(bossName);
            boss.transform.SetParent(room.Content, false);
            boss.transform.localPosition = Vector2.right * room.Size.x * .18f;
            float partyMultiplier = duoFloor ? duoBossHealth : 1f;
            if (diverArt != null)
                boss.AddComponent<DiverBoss>().Configure(room, health, diverArt, seed, firstFloorDiverHealthMultiplier * partyMultiplier);
            else if (floor == 1)
                boss.AddComponent<SubmarineBoss>().Configure(room, health, firstFloorBossArt, seed,
                    firstFloorBossHealthMultiplier * partyMultiplier, firstFloorBossSpeed);
            else
                boss.AddComponent<DepthBoss>().Configure(room, health, depthArt, floor == 2,
                    (floor == 2 ? crabHealthMultiplier : anglerHealthMultiplier) * partyMultiplier, seed);
            var reward = GetBiomass(4);
            var bossHealth = boss.GetComponent<EnemyHealth>();
            TrackDefeat(room, bossHealth);
            music.BeginEncounter(floor, bossHealth);
            if (reward.IsValid)
                bossHealth.Died += dead => resourceSpawns.TrySpawn(
                    Key(room, "boss-loot"), reward, pickupPrefab, dead.transform.position, room.Content);
            room.SetLocked(true);
        }

        private void SpawnCleanupStation(RoomView room, CleanupTask task)
        {
            if (health == null) return;

            bool rescue = task is CleanupTask.RescueFish or CleanupTask.Sonar or CleanupTask.RescueDolphin or CleanupTask.RescueTurtle;
            Vector2Int grid = room.Data.Grid;
            bool sharesRoom = room.Data.Kind == RoomKind.Resource && world.Context.Floor % 2 == 0;
            int side = sharesRoom || ((world.RunSeed ^ grid.x ^ grid.y) & 1) == 0 ? -1 : 1;
            var station = new GameObject(rescue ? "Pez atrapado" : "Fuga de petróleo");
            station.transform.SetParent(room.Content, false);
            station.transform.localPosition = rescue
                ? new Vector2(room.Size.x * .22f, -room.Size.y * .19f)
                : new Vector2(room.Size.x * .32f * side, -room.Size.y * .5f + .10f);
            if (task is CleanupTask.Sonar or CleanupTask.Filter)
            {
                station.name = task == CleanupTask.Sonar ? "Rastreo acústico" : "Filtro obstruido";
                station.transform.localPosition = task == CleanupTask.Sonar
                    ? new Vector2(-room.Size.x * .27f, room.Size.y * .19f)
                    : new Vector2(room.Size.x * .32f, -room.Size.y * .5f + .10f);
            }
            var frames = task is CleanupTask.RescueDolphin or CleanupTask.RescueTurtle
                ? RescueVisuals.Load(task) : rescue ? depthArt.Rescue(floorArt.FishEscape) : depthArt.Leak();
            var objective = station.AddComponent<CleanupStation>();
            objective.Configure(task, health, menu, gathering, frames, rescue ? null : depthArt.Repaired());
            objective.Completed += restoration.Register(room);
        }

        private void TrackDefeat(RoomView room, EnemyHealth enemy)
        {
            var complete = restoration.Register(room);
            enemy.Died += _ => complete();
        }

        private void OnDestroy()
        {
            floorArt.Release();
            depthArt.Release();
            RescueVisuals.Release();
        }

        private ResourcePickup SpawnResource(RoomView room, string slotId, Vector2 localPosition) =>
            resourceSpawns.TrySpawn(Key(room, slotId), resources, pickupPrefab,
                room.transform.TransformPoint(localPosition), room.Content);

        private void SpawnVeins(RoomView room)
        {
            if (resources == null)
                return;

            // The rock overlaps the wall center so the texture reads as part of the frame.
            float wallX = room.Size.x * .5f;
            float wallY = -room.Size.y * .28f;
            if (resources.TryGetContents("iron", out var iron))
                SpawnVein(room, "iron", new Vector2(-wallX, wallY), Vector2.right, false, iron);
            if (resources.TryGetContents("gold", out var gold))
                SpawnVein(room, "gold", new Vector2(wallX, wallY), Vector2.left, true, gold);
        }

        private void SpawnVein(RoomView room, string id, Vector2 localPosition, Vector2 inward,
            bool gold, ResourceAmount amount)
        {
            var vein = new GameObject(gold ? "Mena de oro" : "Mena de hierro");
            vein.transform.SetParent(room.Content, false);
            vein.transform.position = room.transform.TransformPoint(localPosition);
            var key = Key(room, id);
            vein.AddComponent<OreVein>().Configure(gold, inward, () =>
            {
                var pickup = resourceSpawns.TrySpawn(key, amount, pickupPrefab,
                    (Vector2)vein.transform.position + inward * 1.05f, room.Content);
                if (pickup == null)
                    return false;

                pickup.DelayCollection(.35f);
                (secondPilot?.Tools?.DrilledVein == vein.GetComponent<OreVein>() ? secondInventory : inventory)?.NotifyExtraction(amount);
                return true;
            });
        }

        private ResourceSpawnKey Key(RoomView room, string spawnId)
        {
            var grid = room.Data.Grid;
            return new ResourceSpawnKey(world.Context.Floor.ToString(), $"{grid.x},{grid.y}", spawnId);
        }

        private static void ExitRoom(RoomView room)
        {
            foreach (var shot in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            {
                shot.gameObject.SetActive(false);
                Destroy(shot.gameObject);
            }
        }
    }
}
