using UnityEngine;
using UnityEngine.AI;

namespace Mage
{
    // 떨어짐: 몬스터가 하늘에서 놓치거나, 홀려서 벼랑을 걸어 나가거나, 내려갈 길이 없는 높은 곳에서 뛰어내리면 땅까지 떨어지고, 5m를 넘으면 높이만큼 다침 (마법사와 같은 규칙)
    public sealed partial class MercenaryController
    {
        /// <summary>떨어지며 빨라지는 정도 (m/s², 마법사가 떨어지는 것과 같음)</summary>
        const float FallGravity = 20f;

        /// <summary>발밑 땅에서 이보다 높이 떠 있으면 떨어짐 (m)</summary>
        const float FallStart = 0.6f;

        /// <summary>홀려서 걷는 속도 (m/s)</summary>
        const float CharmedSpeed = 2.5f;

        /// <summary>벼랑 끝에 다 온 것으로 칠 거리 (m)</summary>
        const float BrinkDistance = 0.8f;

        /// <summary>마법사보다 이만큼 넘게 높은 데서 내려갈 길이 없으면 뛰어내림 (m)</summary>
        const float JumpHeight = 3f;

        /// <summary>뛰어내릴 끝을 찾는 거리 (m)</summary>
        const float JumpSearch = 12f;

        /// <summary>길이 있는 데까지 다 온 것으로 칠 거리 (m)</summary>
        const float PathEndDistance = 1f;

        /// <summary>떨어지는 중인지</summary>
        bool _falling;

        /// <summary>떨어지는 속도 (m/s)</summary>
        float _fallSpeed;

        /// <summary>떨어지기 시작한 높이 (월드 y)</summary>
        float _fallFrom;

        /// <summary>뛰어내리러 가는 벼랑 끝</summary>
        Vector3 _ledge;

        /// <summary>거기서 걸어 나갈 쪽 (벼랑 밖, 평면). 뛰어내리러 가는 중이 아니면 0</summary>
        Vector3 _ledgeOut;

        #region StartFall - 발밑이 비어 있으면 떨어지기 시작함. 땅 위면 false
        bool StartFall()
        {
            _falling = transform.position.y - FieldService.Below(transform.position).y > FallStart;
            if (!_falling) return false;
            _agent.enabled = false;
            _ledgeOut = Vector3.zero;
            _fallSpeed = 0f;
            _fallFrom = transform.position.y;
            return true;
        }
        #endregion

        #region UpdateFall - 떨어지는 한 프레임. 땅에 닿으면 걸을 수 있는 자리에 서고, 떨어진 높이만큼 다침
        /// <param name="dt">이번 프레임 시간 (초)</param>
        void UpdateFall(float dt)
        {
            _fallSpeed += FallGravity * dt;
            // 바로 아래 땅, 이번 프레임에 내려갈 자리
            Vector3 ground = FieldService.Below(transform.position);
            Vector3 at = transform.position + Vector3.down * (_fallSpeed * dt);
            if (at.y > ground.y)
            {
                transform.position = at;
                return;
            }
            transform.position = ground;
            StandUp();
            _unit.TakeDamage(_unit.MaxHp * FallCalculator.DamageRatio(_fallFrom - ground.y), null);
        }
        #endregion

        #region StandUp - 떨어지거나 뛰어내리던 것을 그만두고 가까운 걸을 수 있는 자리에 섬
        void StandUp()
        {
            _falling = false;
            _leapSeconds = 0f;
            _ledgeOut = Vector3.zero;
            transform.position = FieldService.Sample(transform.position);
            _agent.enabled = true;
        }
        #endregion

        #region LeaveGround - 길찾기 바닥을 떠남 (몬스터에게 잡혀 감)
        void LeaveGround()
        {
            _falling = false;
            _leapSeconds = 0f;
            _ledgeOut = Vector3.zero;
            _agent.enabled = false;
        }
        #endregion

        #region WalkCharmed - 홀려서 벼랑 끝까지 걸어가 떨어짐 (떨어지면 깨어남)
        /// <param name="dt">이번 프레임 시간 (초)</param>
        void WalkCharmed(float dt)
        {
            _foe = null;
            _settled = false;
            WalkOff(_unit.Lure, _unit.LureStep, CharmedSpeed, dt);
            if (_falling) _unit.Uncharm();
        }
        #endregion

        #region WalkOff - 벼랑 끝까지 걷고, 거기서 한 걸음씩 더 나가다 떨어지기 시작함. 벼랑이 아니면 거기 서 있음
        /// <param name="edge">걸어서 갈 수 있는 끝</param>
        /// <param name="outward">거기서 더 걸어 나갈 쪽 (벼랑이 아니면 0)</param>
        /// <param name="speed">걷는 속도 (m/s)</param>
        /// <param name="dt">이번 프레임 시간 (초)</param>
        void WalkOff(Vector3 edge, Vector3 outward, float speed, float dt)
        {
            if (_agent.enabled && Vector3.ProjectOnPlane(edge - transform.position, Vector3.up).sqrMagnitude > BrinkDistance * BrinkDistance)
            {
                MoveTo(edge, speed);
                return;
            }
            if (outward == Vector3.zero)
            {
                Halt();
                return;
            }
            _agent.enabled = false;
            transform.position += outward * (speed * _unit.MoveScale * dt);
            StartFall();
        }
        #endregion

        #region JumpDown - 내려갈 길이 없는 높은 곳(하피 둥지)에 있으면 가장 가까운 끝으로 걸어가 뛰어내림. 그러는 중이면 true
        /// <param name="dt">이번 프레임 시간 (초)</param>
        bool JumpDown(float dt)
        {
            if (_ledgeOut == Vector3.zero && !(IsStranded() && FieldService.FindBrink(transform.position, JumpSearch, out _ledge, out _ledgeOut))) return false;
            WalkOff(_ledge, _ledgeOut, _walkSpeed, dt);
            return true;
        }
        #endregion

        #region IsStranded - 마법사보다 높은 데 있고, 길이 마법사까지 안 이어져서 갈 수 있는 데까지 다 와 있는지
        bool IsStranded() => _agent.isOnNavMesh && transform.position.y - _leader.position.y > JumpHeight
            && !_agent.pathPending && _agent.pathStatus == NavMeshPathStatus.PathPartial && _agent.remainingDistance <= PathEndDistance;
        #endregion
    }
}
