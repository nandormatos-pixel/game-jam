using System;
using System.Collections.Generic;
using OceanDungeon.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ODS14.Gameplay
{
    internal sealed class RoomRestoration : MonoBehaviour
    {
        private const float InitialSaturation = -78f;
        private readonly Dictionary<RoomView, Progress> rooms = new();
        private Progress current;
        private VolumeProfile profile;
        private ColorAdjustments colors;

        private sealed class Progress
        {
            public int Total;
            public int Completed;
        }

        public int Completed => current?.Completed ?? 0;
        public int Total => current?.Total ?? 0;
        public float PollutionRemaining => Total == 0 ? 0f : (float)(Total - Completed) / Total;

        internal void Configure(Camera camera)
        {
            if (camera == null) return;

            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            colors = profile.Add<ColorAdjustments>();
            colors.saturation.Override(0f);
            volume.sharedProfile = profile;
        }

        internal void ResetFloor(FloorContext floor)
        {
            rooms.Clear();
            current = null;
        }

        internal void Enter(RoomView room, bool firstVisit)
        {
            if (!rooms.TryGetValue(room, out current))
            {
                current = new Progress();
                rooms.Add(room, current);
            }
            if (colors != null) colors.saturation.value = firstVisit ? InitialSaturation : TargetSaturation;
        }

        internal Action Register(RoomView room)
        {
            var progress = rooms[room];
            progress.Total++;
            bool done = false;
            return () =>
            {
                if (done) return;
                done = true;
                progress.Completed++;
            };
        }

        private float TargetSaturation => InitialSaturation * PollutionRemaining;

        private void LateUpdate()
        {
            if (colors != null)
                colors.saturation.value = Mathf.MoveTowards(colors.saturation.value, TargetSaturation, 68f * Time.deltaTime);
        }

        private void OnDestroy()
        {
            if (colors != null) Destroy(colors);
            if (profile != null) Destroy(profile);
        }
    }
}
