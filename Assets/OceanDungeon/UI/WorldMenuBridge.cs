using UnityEngine;
using OceanDungeon.World;

namespace OceanDungeon.UI
{
    // Optional adapter for the World Systems v1 DungeonWorld API.
    [DisallowMultipleComponent]
    public sealed class WorldMenuBridge : MonoBehaviour
    {
        [SerializeField] private DungeonWorld world;
        [SerializeField] private GameMenu menu;

        private void Awake()
        {
            if (world == null) world = GetComponent<DungeonWorld>();
            if (world == null) world = FindFirstObjectByType<DungeonWorld>();
            if (menu == null) menu = GetComponent<GameMenu>();
            if (menu == null) menu = FindFirstObjectByType<GameMenu>();
        }

        private void OnEnable()
        {
            if (world != null && menu != null) world.RunCompleted += OnRunCompleted;
            else Debug.LogWarning("WorldMenuBridge: asigna DungeonWorld y GameMenu.", this);
        }

        private void OnDisable()
        {
            if (world != null) world.RunCompleted -= OnRunCompleted;
        }

        private void OnRunCompleted(FloorContext context) { if (menu != null) menu.ShowVictory(); }
    }
}
