using System;
using UnityEngine;

namespace WorkshopVR
{
    /// <summary>
    /// 一个拆卸步骤的完整配置。由 A 在 WorkshopFlow.steps 中按顺序拖引用。
    /// </summary>
    [Serializable]
    public class StepSpec
    {
        public TargetId id;
        public Transform movingRoot;
        public Transform[] via = Array.Empty<Transform>();
        public Transform endPose;
        public GameObject hitRoot;
        public Transform cue;
        public Renderer[] tint = Array.Empty<Renderer>();
        [Min(0.05f)] public float seconds = 1f;
    }
}
