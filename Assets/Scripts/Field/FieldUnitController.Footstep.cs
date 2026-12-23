using System;
using UnityEngine;

namespace Mage
{
    // 발소리: 파티의 몸이 걸은 거리를 재서 한 걸음마다 한 번 알림. 멈춰 서거나 잡혀 있으면 안 남. 얼마나 멀리 들리는지는 현장 규칙(FieldService.Footstep.cs)이 정함
    public sealed partial class FieldUnitController
    {
        /// <summary>한 걸음으로 치는 거리 (m)</summary>
        const float StepLength = 1.2f;

        /// <summary>이보다 느리면 서 있는 것 (m/s)</summary>
        const float StandSpeed = 0.5f;

        /// <summary>이보다 빠르면 걸은 게 아님 (m/s. 순간이동, 던전 드나들기)</summary>
        const float FastestStep = 14f;

        /// <summary>지난 프레임에 있던 자리</summary>
        Vector3 _footAt;

        /// <summary>지난 걸음 뒤로 걸은 거리 (m)</summary>
        float _walked;

        /// <summary>지난 걸음 뒤로 걸은 시간 (초)</summary>
        float _walkedSeconds;

        /// <summary>한 걸음 걸음 (이 몸, 걷는 빠르기 m/s)</summary>
        public event Action<FieldUnitController, float> Stepped;

        #region UpdateFootstep - 이번 프레임에 걸은 만큼 더하고, 한 걸음이 되면 알림. 서 있거나 걸은 게 아니면 처음부터 셈
        /// <param name="dt">흐를 시간 (초)</param>
        void UpdateFootstep(float dt)
        {
            // 이번 프레임에 움직인 평면 거리 (m)
            float moved = Vector3.ProjectOnPlane(transform.position - _footAt, Vector3.up).magnitude;
            _footAt = transform.position;
            if (IsHeld || moved < StandSpeed * dt || moved > FastestStep * dt)
            {
                _walked = 0f;
                _walkedSeconds = 0f;
                return;
            }
            _walked += moved;
            _walkedSeconds += dt;
            if (_walked < StepLength) return;
            // 걷는 빠르기 (m/s)
            float speed = _walked / _walkedSeconds;
            _walked = 0f;
            _walkedSeconds = 0f;
            Stepped?.Invoke(this, speed);
        }
        #endregion
    }
}
