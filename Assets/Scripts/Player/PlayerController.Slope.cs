using System;
using UnityEngine;

namespace Mage
{
    // 비탈과 떨어짐: 오를 수 없는 비탈에 서면 아래로 미끄러지고 (그동안 못 걷고 못 뜀), 내리막은 땅에 붙어 걸어 내려가고, 땅에 닿으면 몇 m에서 떨어진 것인지 알림
    public sealed partial class PlayerController
    {
        /// <summary>오를 수 있는 각도를 이만큼 넘는 비탈부터 미끄러짐 (도). 그 사이에서는 못 오르지만 서 있음</summary>
        const float SlideMargin = 2f;

        /// <summary>비탈이 붙잡는 정도 (임시. 클수록 천천히 빨라짐)</summary>
        const float SlideFriction = 0.8f;

        /// <summary>미끄러지는 최대 속도 (m/s, 임시). 이대로 땅에 부딪히면 10m에서 떨어진 것과 같음</summary>
        const float SlideSpeedMax = 20f;

        /// <summary>미끄러지는 동안 비탈에서 안 뜨게 누르는 속도 (m/s)</summary>
        const float SlideStick = 3f;

        /// <summary>발 한가운데 아래로 땅을 찾는 깊이 (m)</summary>
        const float ProbeDepth = 1.5f;

        /// <summary>몸이 걸친 곳을 찾을 때 위아래로 보는 거리 (m)</summary>
        const float EdgeDepth = 0.3f;

        /// <summary>미끄러지는데 이보다 느리면 골에 막힌 것 (m/s)</summary>
        const float StuckSpeed = 1.5f;

        /// <summary>막힌 채 이만큼 지나면 골에 끼인 것으로 보고 걷게 함 (초)</summary>
        const float StuckSeconds = 0.3f;

        /// <summary>끼인 자리에서 이만큼 벗어나면 다시 미끄러짐 (m)</summary>
        const float StuckLeave = 3f;

        /// <summary>발밑 땅이 바라보는 방향 (떠 있으면 위)</summary>
        Vector3 _ground = Vector3.up;

        /// <summary>미끄러지는 속도 (m/s, 비탈을 따라 아래로)</summary>
        Vector3 _slide;

        /// <summary>막혔을 때 실제로 미끄러진 속도 (m/s. 안 막혔으면 최대 속도)</summary>
        float _slideLimit = SlideSpeedMax;

        /// <summary>지난 프레임에 떠 있었는지</summary>
        bool _airborne;

        /// <summary>미끄러지다 막힌 채 지난 시간 (초)</summary>
        float _stuckTime;

        /// <summary>골에 끼인 자리 (없으면 null)</summary>
        Vector3? _stuckAt;

        /// <summary>오를 수 없는 비탈에서 미끄러지는 중인지</summary>
        public bool IsSliding { get; private set; }

        /// <summary>땅에 닿음 (몇 m에서 떨어진 것과 같은지). 제자리에서 뛴 것도 알림. 비탈을 긁으며 내려왔으면 부딪힌 속도만큼만</summary>
        public event Action<float> Landed;

        #region UpdateSlide - 발밑 땅을 보고, 떨어지거나 미끄러지다 닿았으면 알림. 오를 수 없는 비탈이면 미끄러지는 속도를 올리고 true
        /// <param name="grounded">땅에 닿아 있는지</param>
        /// <param name="dt">프레임 시간 (초)</param>
        bool UpdateSlide(bool grounded, float dt)
        {
            // 여기까지 온 속도 (m/s), 떨어지거나 미끄러지던 중인지
            Vector3 velocity = IsSliding ? _slide : Vector3.up * _fallSpeed;
            bool falling = _airborne || IsSliding;
            _airborne = !grounded;
            if (!grounded)
            {
                if (IsSliding) _fallSpeed = _slide.y;
                StopSlide();
                _ground = Vector3.up;
                return false;
            }
            _ground = FindGround();
            // 미끄러질 비탈인지
            bool steep = IsSteep();
            if (falling)
            {
                // 땅에 부딪힌 속도 (떨어져서 설 수 있는 땅에 닿으면 떨어진 속도 그대로, 비탈이면 비탈을 때린 만큼)
                float hit = steep || IsSliding ? -Vector3.Dot(velocity, _ground) : -velocity.y;
                if (hit > 0f) Landed?.Invoke(FallCalculator.HeightOf(hit, _gravity));
            }
            if (!steep)
            {
                StopSlide();
                return false;
            }
            // 비탈 아래쪽, 비탈을 따라 빨라지는 만큼 (m/s²)
            Vector3 down = Vector3.ProjectOnPlane(Vector3.down, _ground).normalized;
            float pull = -_gravity * Mathf.Max(0f, -down.y - SlideFriction * _ground.y);
            _slide = down * Mathf.Min(SlideSpeedMax, Mathf.Clamp(Vector3.Dot(velocity, down), 0f, _slideLimit) + pull * dt);
            IsSliding = true;
            return true;
        }
        #endregion

        #region FindGround - 발밑 땅이 바라보는 방향: 발 한가운데 바로 아래, 거기가 허공이면 (낭떠러지 끝, 곧추선 벼랑) 몸이 닿은 곳. 둘 다 없으면 위
        Vector3 FindGround()
        {
            // 몸 아래쪽 둥근 끝의 가운데
            Vector3 center = transform.position + Vector3.up * _body.radius;
            if (Physics.Raycast(center, Vector3.down, out RaycastHit hit, _body.radius + ProbeDepth, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return hit.normal;
            return Physics.SphereCast(center + Vector3.up * EdgeDepth, _body.radius, Vector3.down, out hit, EdgeDepth * 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.normal : Vector3.up;
        }
        #endregion

        #region IsSteep - 발밑이 미끄러질 비탈인지 (골에 끼였으면 그 둘레에서는 아님)
        bool IsSteep()
        {
            if (Vector3.Angle(_ground, Vector3.up) <= _body.slopeLimit + SlideMargin) return false;
            if (_stuckAt.HasValue && (transform.position - _stuckAt.Value).sqrMagnitude < StuckLeave * StuckLeave) return false;
            _stuckAt = null;
            return true;
        }
        #endregion

        #region CheckStuck - 미끄러지는데 거의 못 움직였으면 그만큼 느려지고, 0.3초가 지나면 골에 끼인 것으로 보고 멈춤
        /// <param name="from">움직이기 전 자리</param>
        /// <param name="dt">프레임 시간 (초)</param>
        void CheckStuck(Vector3 from, float dt)
        {
            // 실제로 움직인 속도 (m/s)
            float speed = (transform.position - from).magnitude / dt;
            if (speed >= StuckSpeed)
            {
                _stuckTime = 0f;
                _slideLimit = SlideSpeedMax;
                return;
            }
            _slideLimit = speed;
            _stuckTime += dt;
            if (_stuckTime < StuckSeconds) return;
            _stuckAt = transform.position;
            StopSlide();
        }
        #endregion

        #region StopSlide - 미끄러지기를 끝냄
        void StopSlide()
        {
            IsSliding = false;
            _slide = Vector3.zero;
            _slideLimit = SlideSpeedMax;
            _stuckTime = 0f;
        }
        #endregion

        #region Descent - 내리막을 걸을 때 땅에 붙어 있게 더할 세로 속도 (m/s. 평지·오르막·공중이면 0)
        /// <param name="walk">걷는 속도 (평면)</param>
        float Descent(Vector3 walk) => Mathf.Min(0f, -Vector3.Dot(walk, _ground) / Mathf.Max(0.3f, _ground.y));
        #endregion
    }
}
