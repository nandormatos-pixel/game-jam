using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
namespace OceanDungeon.World
{
    // Optional test provider. Remove when the real inventory/difficulty system is integrated.
    public sealed class WorldTestRules : MonoBehaviour, IFloorRules
    {
        public int PendingImpact { get; private set; }
        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return;
            if (k.kKey.wasPressedThisFrame) PendingImpact += 20;
            if (k.lKey.wasPressedThisFrame) PendingImpact -= 10;
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.K)) PendingImpact += 20;
            if (Input.GetKeyDown(KeyCode.L)) PendingImpact -= 10;
#endif
        }
        public FloorContext CreateFirstFloor() { PendingImpact = 0; return DefaultFloorRules.ForFloor(1); }
        public FloorContext CreateNextFloor(FloorContext previous)
        {
            int impact = Mathf.Clamp(previous.Impact+PendingImpact,0,100); PendingImpact = 0;
            int floor = previous.Floor+1;
            return new FloorContext(floor,DefaultFloorRules.ResourcesFor(floor),impact/20,1+impact*.005f,
                impact>=60?"Agua corrosiva":impact>=30?"Visibilidad reducida":"Ninguno",impact);
        }
    }
}
