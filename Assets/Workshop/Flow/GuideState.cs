using UnityEngine;

namespace WorkshopVR
{
    /// <summary>
    /// 流程唯一对外公布的状态快照。E 只读该快照，不自行推算进度。
    /// </summary>
    public struct GuideState
    {
        public TargetId Id, Last;
        public int Step, Total;
        public bool Busy, Done;
        public Transform Cue;
        public Renderer[] Tint;
    }
}
