using System;
using System.Collections.Generic;
using UnityEngine;

namespace WorkshopVR
{
    /// <summary>
    /// 唯一的拆卸进度与复位逻辑。
    /// 第一批接口版在合法选择后立即对齐 endPose，尚无过渡动画；公开接口与
    /// 事件顺序按项目手册固定，后续阶段只替换动作实现，不改接口。
    /// </summary>
    [DisallowMultipleComponent]
    public class WorkshopFlow : MonoBehaviour
    {
        public StepSpec[] steps;

        public GuideState Current { get; private set; } = new GuideState { Tint = Array.Empty<Renderer>() };

        public event Action<GuideState> Changed;

        private struct PoseSnapshot
        {
            public Transform target;
            public Transform parent;
            public Vector3 localPosition;
            public Quaternion localRotation;
            public Vector3 localScale;
            public int depth;
        }

        private PoseSnapshot[] _initialPoses = Array.Empty<PoseSnapshot>();
        private bool _initialized;
        private bool _configurationValid;
        private bool _hasEnabledBefore;
        private int _index;
        private int _round;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            if (!_initialized)
            {
                EnsureInitialized();
            }

            if (_hasEnabledBefore)
            {
                ResetAll();
            }
            else
            {
                _hasEnabledBefore = true;
            }
        }

        private void OnDisable()
        {
            // 让禁用前尚未完成的操作失效。本批为瞬间到位，没有协程需要停止；
            // 再次启用时 OnEnable 会调用 ResetAll 恢复初始姿态。
            _round++;
        }

        /// <summary>
        /// 处理 C 的玩家选择。Reset 永远先于忙碌与完成判断；其余输入只有
        /// 命中当前目标且流程空闲时才会被接受。
        /// </summary>
        public bool TrySelect(TargetId id)
        {
            EnsureInitialized();

            if (id == TargetId.Reset)
            {
                ResetAll();
                return true;
            }

            if (!_configurationValid)
            {
                return false;
            }

            if (Current.Busy || Current.Done)
            {
                return false;
            }

            if (id == TargetId.None || id != Current.Id)
            {
                return false;
            }

            if (_index < 0 || _index >= steps.Length)
            {
                return false;
            }

            StepSpec step = steps[_index];
            int round = _round;

            // 开动：先锁住重复输入并停用普通命中区，当前 Id 与 Step 保持不变。
            ApplyHitRoots(-1);
            Publish(Current.Id, Current.Last, Current.Step, Current.Total, true, false, Current.Cue, Current.Tint);

            // 重置优先：若订阅者在 Busy 通知中重置或禁用了流程，本次旧操作不再落位。
            if (round != _round)
            {
                return true;
            }

            // 第一批为瞬间到位：直接对齐终点，via 尚未参与运动。
            SnapToEnd(step);

            _index++;
            if (_index < steps.Length)
            {
                StepSpec next = steps[_index];
                ApplyHitRoots(_index);
                Publish(next.id, step.id, _index + 1, steps.Length, false, false, next.cue, next.tint);
            }
            else
            {
                ApplyHitRoots(-1);
                Publish(TargetId.None, step.id, steps.Length, steps.Length, false, true, null, null);
            }

            return true;
        }

        /// <summary>
        /// 可随时调用，包括忙碌、已拆到一半或已完成时。恢复最初姿态、
        /// 第一行提示、普通命中区和计数，并发布重置后的状态。
        /// </summary>
        public void ResetAll()
        {
            EnsureInitialized();
            _round++;

            if (!_configurationValid)
            {
                PublishIdle();
                return;
            }

            RestoreInitialPoses();
            _index = 0;
            ApplyHitRoots(0);

            StepSpec first = steps[0];
            Publish(first.id, TargetId.None, 1, steps.Length, false, false, first.cue, first.tint);
        }

        private void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            _configurationValid = false;
            _index = 0;

            if (steps == null || steps.Length == 0)
            {
                Debug.LogError("WorkshopFlow: steps 未配置（null 或为空），流程保持空闲，不会发布完成状态。", this);
                PublishIdle();
                return;
            }

            string error;
            if (!ValidateSteps(out error))
            {
                Debug.LogError("WorkshopFlow: steps 配置无效，流程保持空闲，不会发布完成状态：" + error, this);
                PublishIdle();
                return;
            }

            CacheInitialPoses();
            _configurationValid = true;
            ApplyHitRoots(0);

            StepSpec first = steps[0];
            Publish(first.id, TargetId.None, 1, steps.Length, false, false, first.cue, first.tint);
        }

        private bool ValidateSteps(out string error)
        {
            error = null;

            for (int i = 0; i < steps.Length; i++)
            {
                StepSpec step = steps[i];
                if (step == null)
                {
                    error = "steps[" + i + "] 为空。";
                    return false;
                }

                if (!IsOperationalTarget(step.id))
                {
                    error = "steps[" + i + "].id 为 " + step.id +
                            "，必须是 Hood、Engine、Harness、Ignition1、Rail 或 Injector1；不能是 None、Reset 或未定义值。";
                    return false;
                }

                if (step.movingRoot == null)
                {
                    error = "steps[" + i + "].movingRoot 缺失（id=" + step.id + "）。";
                    return false;
                }

                if (step.endPose == null)
                {
                    error = "steps[" + i + "].endPose 缺失（id=" + step.id + "）。";
                    return false;
                }

                if (step.hitRoot == null)
                {
                    error = "steps[" + i + "].hitRoot 缺失（id=" + step.id + "）。";
                    return false;
                }

                if (step.hitRoot.transform == step.movingRoot || step.movingRoot.IsChildOf(step.hitRoot.transform))
                {
                    error = "steps[" + i + "].hitRoot 不能是 movingRoot 本身或其父级（id=" + step.id +
                            "），否则停用命中区会把外观一起隐藏。";
                    return false;
                }

                if (step.endPose == step.movingRoot || step.endPose.IsChildOf(step.movingRoot))
                {
                    error = "steps[" + i + "].endPose 不能是 movingRoot 本身或其子级（id=" + step.id +
                            "），否则目标位姿会跟着物体移动。";
                    return false;
                }

                if (step.via != null)
                {
                    for (int k = 0; k < step.via.Length; k++)
                    {
                        Transform via = step.via[k];
                        if (via == null)
                        {
                            error = "steps[" + i + "].via[" + k + "] 为空（id=" + step.id + "）。";
                            return false;
                        }

                        if (via == step.movingRoot || via.IsChildOf(step.movingRoot))
                        {
                            error = "steps[" + i + "].via[" + k + "] 不能是 movingRoot 本身或其子级（id=" + step.id + "）。";
                            return false;
                        }
                    }
                }

                for (int j = 0; j < i; j++)
                {
                    if (steps[j] != null && steps[j].id == step.id)
                    {
                        error = "steps[" + i + "].id=" + step.id + " 与 steps[" + j + "] 重复。";
                        return false;
                    }
                }
            }

            return true;
        }

        private static bool IsOperationalTarget(TargetId id)
        {
            switch (id)
            {
                case TargetId.Hood:
                case TargetId.Engine:
                case TargetId.Harness:
                case TargetId.Ignition1:
                case TargetId.Rail:
                case TargetId.Injector1:
                    return true;
                default:
                    return false;
            }
        }

        private void CacheInitialPoses()
        {
            var snapshots = new List<PoseSnapshot>();

            for (int i = 0; i < steps.Length; i++)
            {
                Transform moving = steps[i].movingRoot;
                bool alreadyCached = false;
                for (int j = 0; j < snapshots.Count; j++)
                {
                    if (snapshots[j].target == moving)
                    {
                        alreadyCached = true;
                        break;
                    }
                }

                if (alreadyCached)
                {
                    continue;
                }

                int depth = 0;
                for (Transform parent = moving.parent; parent != null; parent = parent.parent)
                {
                    depth++;
                }

                snapshots.Add(new PoseSnapshot
                {
                    target = moving,
                    parent = moving.parent,
                    localPosition = moving.localPosition,
                    localRotation = moving.localRotation,
                    localScale = moving.localScale,
                    depth = depth
                });
            }

            // 父根先于子件恢复，保证子件的局部姿态写在正确的父级上。
            snapshots.Sort((a, b) => a.depth.CompareTo(b.depth));
            _initialPoses = snapshots.ToArray();
        }

        private void RestoreInitialPoses()
        {
            for (int i = 0; i < _initialPoses.Length; i++)
            {
                PoseSnapshot snapshot = _initialPoses[i];
                Transform target = snapshot.target;
                if (target == null)
                {
                    continue;
                }

                if (target.parent != snapshot.parent)
                {
                    target.SetParent(snapshot.parent, false);
                }

                target.localPosition = snapshot.localPosition;
                target.localRotation = snapshot.localRotation;
                target.localScale = snapshot.localScale;
            }
        }

        private static void SnapToEnd(StepSpec step)
        {
            // 保留原父级和缩放，只对齐世界位置与旋转；纯旋转的 Hood 也能到位。
            step.movingRoot.SetPositionAndRotation(step.endPose.position, step.endPose.rotation);
        }

        private void ApplyHitRoots(int activeStepIndex)
        {
            if (steps == null)
            {
                return;
            }

            for (int i = 0; i < steps.Length; i++)
            {
                StepSpec step = steps[i];
                if (step == null || step.hitRoot == null)
                {
                    continue;
                }

                bool active = _configurationValid && i == activeStepIndex;
                if (step.hitRoot.activeSelf != active)
                {
                    step.hitRoot.SetActive(active);
                }
            }
        }

        private void PublishIdle()
        {
            ApplyHitRoots(-1);
            Publish(TargetId.None, TargetId.None, 0, 0, false, false, null, null);
        }

        private void Publish(
            TargetId id,
            TargetId last,
            int step,
            int total,
            bool busy,
            bool done,
            Transform cue,
            Renderer[] tint)
        {
            Current = new GuideState
            {
                Id = id,
                Last = last,
                Step = step,
                Total = total,
                Busy = busy,
                Done = done,
                Cue = cue,
                Tint = tint ?? Array.Empty<Renderer>()
            };

            Action<GuideState> handler = Changed;
            if (handler != null)
            {
                handler(Current);
            }
        }
    }
}
