using OceanDungeon.World;
using UnityEngine;

namespace ODS14.Gameplay
{
    [RequireComponent(typeof(DungeonWorld))]
    internal sealed class ExpeditionMusic : MonoBehaviour
    {
        private DungeonWorld world;
        private AudioSource exploration;
        private AudioSource encounter;
        private EnemyHealth currentBoss;

        private void Awake()
        {
            world = GetComponent<DungeonWorld>();
            exploration = NewSource(.55f);
            encounter = NewSource(.60f);
        }

        private AudioSource NewSource(float volume)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0;
            source.volume = volume;
            return source;
        }

        private void OnEnable()
        {
            world.FloorStarted += StartFloor;
            world.RunCompleted += EndRun;
            if (world.Context != null)
                StartFloor(world.Context);
        }

        private void OnDisable()
        {
            world.FloorStarted -= StartFloor;
            world.RunCompleted -= EndRun;
            Stop();
        }

        private void StartFloor(FloorContext floor)
        {
            Stop();
            exploration.clip = Load(floor.Floor == 2 ? "FloorTwo" : "FloorThree");
            if (exploration.clip != null)
                exploration.Play();
        }

        internal void BeginEncounter(int floor, EnemyHealth boss)
        {
            ClearEncounter();
            string track = floor switch { 1 => "BossOne", 2 => "BossTwo", _ => null };
            if (track == null || boss == null)
                return;

            encounter.clip = Load(track);
            if (encounter.clip == null)
                return;

            currentBoss = boss;
            currentBoss.Died += EndEncounter;
            exploration.Pause();
            encounter.Play();
        }

        private void EndEncounter(EnemyHealth _)
        {
            ClearEncounter();
            exploration.UnPause();
        }

        private void EndRun(FloorContext _) => Stop();

        internal void Stop()
        {
            ClearEncounter();
            exploration.Stop();
        }

        private void ClearEncounter()
        {
            if (currentBoss != null)
                currentBoss.Died -= EndEncounter;
            currentBoss = null;
            encounter.Stop();
            encounter.clip = null;
        }

        private static AudioClip Load(string track) => Resources.Load<AudioClip>("ExpeditionMusic/" + track);
    }
}
