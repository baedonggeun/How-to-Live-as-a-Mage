using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Mage
{
    /// <summary>기믹 '둘러싸기' (늑대): 파티를 알아채면 서서 울고(예고. 사람이 새끼가 있는 굴 옆에 있으면 안 욺), 무리가 자리를 고르게 나눠 둘레를 돌다가, 등을 보인 사람에게 달려들어(준비) 물고(때리기) 빠진(후딜) 다음 다시 돎. 틈이 없으면 계속 돎. 달려드는 중에 그 사람이 돌아보면 안 물고 빠짐. 등 뒤여도 나무나 바위에 막혀 곧게 못 가면 틈이 아님</summary>
    public sealed partial class EncircleGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum EncircleStep
        {
            /// <summary>울기 (예고)</summary>
            Howl,

            /// <summary>둘레 돌기</summary>
            Circle,

            /// <summary>틈 보기 (돌면서 등을 보인 사람을 찾음)</summary>
            Watch,

            /// <summary>달려들기 (준비)</summary>
            Lunge,

            /// <summary>물기 (때리기)</summary>
            Bite,

            /// <summary>빠지기 (후딜)</summary>
            Back,
        }

        /// <summary>제자리에서 사람 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 540f;

        /// <summary>둘레에서 한 번에 나아가는 각도의 끝 (도). 사람 옆을 가로지르지 않게 함</summary>
        const float MaxStep = 45f;

        /// <summary>둘레의 갈 곳이 막혔을 때 더 앞을 보는 각도 (도)</summary>
        const float FarStep = 75f;

        /// <summary>맡은 자리보다 이만큼 앞을 보고 걸음 (도). 자리가 계속 돌아가서, 앞을 안 보면 멈칫거림</summary>
        const float LeadAngle = 20f;

        /// <summary>맡은 자리에서 이만큼 벗어나면 뜀 (도)</summary>
        const float LateAngle = 20f;

        /// <summary>둘레에서 이만큼 벗어나면 뜀 (m)</summary>
        const float LateGap = 2f;

        /// <summary>무리마다 자리를 어긋나게 하는 각도 (도). 두 무리가 함께 돌 때 자리가 안 겹침</summary>
        const float PackAngle = 137.5f;

        /// <summary>둘레의 갈 곳을 길찾기 바닥에 붙일 때 찾는 거리 (m)</summary>
        const float SampleDistance = 1.5f;

        /// <summary>둘레에서 트인 자리를 찾는 간격 (도)</summary>
        const float SearchStep = 15f;

        /// <summary>갈 곳이 이보다 가까우면 서 있는 것으로 치고 그 사람을 봄 (m)</summary>
        const float WaitDistance = 0.5f;

        /// <summary>문 자세를 보이는 시간 (초)</summary>
        const float BiteSeconds = 0.15f;

        /// <summary>빠지면서 물러나는 속도 (m/s)</summary>
        const float BackSpeed = 4f;

        /// <summary>우는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _howlSeconds = 2.5f;

        /// <summary>알아챈 사람이 굴에서 이만큼 안에 있으면 안 울고 바로 틈을 봄 (m. 전초기지 밖 무리만)</summary>
        [SerializeField, Min(0f)] float _denDistance = 25f;

        /// <summary>도는 둘레의 반지름 (m)</summary>
        [SerializeField, Min(1f)] float _ringRadius = 8f;

        /// <summary>둘레를 도는 속도 (m/s)</summary>
        [SerializeField, Min(0.1f)] float _ringSpeed = 3.5f;

        /// <summary>틈을 보기 전에 도는 시간의 최소 (초)</summary>
        [SerializeField, Min(0f)] float _circleSecondsMin = 1f;

        /// <summary>틈을 보기 전에 도는 시간의 최대 (초)</summary>
        [SerializeField, Min(0f)] float _circleSecondsMax = 2.5f;

        /// <summary>등 뒤로 치는 각도 (도). 돌아본 것으로 치는 앞쪽 각도도 같음</summary>
        [SerializeField, Range(0f, 180f)] float _openAngle = 120f;

        /// <summary>이 안에 있는 사람의 틈만 봄 (m)</summary>
        [SerializeField, Min(1f)] float _openDistance = 12f;

        /// <summary>달려들기 시작하고 적어도 이만큼 지나야 뭄 (초, 준비)</summary>
        [SerializeField, Min(0f)] float _windSeconds = 0.5f;

        /// <summary>이만큼 달려들어도 못 닿으면 빠짐 (초)</summary>
        [SerializeField, Min(0.1f)] float _lungeSeconds = 2.5f;

        /// <summary>물고 빠지는 시간 (초, 후딜)</summary>
        [SerializeField, Min(0f)] float _recoverSeconds = 0.5f;

        /// <summary>틈을 볼 때 둘레 사람을 담는 목록 (다시 씀)</summary>
        readonly List<FieldUnitController> _near = new();

        /// <summary>지금 단계</summary>
        EncircleStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>달려든 시간 (초)</summary>
        float _lunged;

        /// <summary>달려드는 사람</summary>
        FieldUnitController _prey;

        /// <summary>둘레에서 갈 곳</summary>
        Vector3 _goal;

        #region CanStart - 파티를 알아챘는지
        public override bool CanStart() => Body.Noticed != null;
        #endregion

        #region Enter - 울기부터. 알아챈 사람이 새끼가 있는 굴 옆에 있으면 안 울고 바로 틈 보기부터
        public override void Enter()
        {
            if (Body.IsWild && HerdCalculator.FlatDistance(Body.Noticed.transform.position, Body.Lair) <= _denDistance) Begin(EncircleStep.Watch, EnemyPose.Low, 0f);
            else Begin(EncircleStep.Howl, EnemyPose.Warn, _howlSeconds);
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="pose">자세</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(EncircleStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 지금 단계를 돌림. 울기·준비·후딜은 상태 이상 공격 빠르기로 흐름. 알아챈 사람이 없으면 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            // 알아챈 사람
            FieldUnitController noticed = Body.Noticed;
            if (noticed == null) return false;
            _left -= dt * Body.Unit.AttackRate;
            switch (_step)
            {
                case EncircleStep.Howl:
                    Body.Halt();
                    Body.Turn(noticed.transform.position - Body.transform.position, TurnSpeed, dt);
                    if (_left <= 0f) BeginCircle();
                    break;
                case EncircleStep.Circle:
                    Around(noticed, dt);
                    if (_left <= 0f) Begin(EncircleStep.Watch, EnemyPose.Low, 0f);
                    break;
                case EncircleStep.Watch:
                    Around(noticed, dt);
                    if (Body.Sensing) TryLunge();
                    break;
                case EncircleStep.Lunge:
                    Lunge(dt);
                    break;
                case EncircleStep.Bite:
                    if (_left <= 0f) Begin(EncircleStep.Back, EnemyPose.Recover, _recoverSeconds);
                    break;
                default:
                    Back(dt);
                    break;
            }
            return true;
        }
        #endregion

        #region BeginCircle - 둘레 돌기 시작 (도는 시간은 저마다 달라서 한꺼번에 안 덤빔)
        void BeginCircle() => Begin(EncircleStep.Circle, EnemyPose.Stand, Random.Range(_circleSecondsMin, _circleSecondsMax));
        #endregion

        #region Around - 알아챈 사람 둘레에서 맡은 자리로 감. 자리는 무리가 고르게 나누고 다 같이 돎. 한 번에 45도까지만 나아가고, 갈 곳이 막혔으면 더 앞을 보고, 거기도 막혔으면 둘레의 트인 쪽에 서서 그 사람을 봄
        /// <param name="center">둘레를 돌 사람</param>
        /// <param name="dt">프레임 시간 (초)</param>
        void Around(FieldUnitController center, float dt)
        {
            // 가운데 자리와, 거기서 이 적까지
            Vector3 at = center.transform.position;
            Vector3 from = Body.transform.position - at;
            from.y = 0f;
            if (Body.FlatDistance(_goal) < WaitDistance) Body.Turn(-from, TurnSpeed, dt);
            if (!Body.WalkDue) return;
            // 무리의 지금 모습
            PackSpec pack = Field.PackOf(Body);
            // 다 같이 돈 각도 (도)
            float spin = Time.time * _ringSpeed / _ringRadius * Mathf.Rad2Deg;
            // 지금 각도, 맡은 자리까지 남은 각도 (도)
            float angle = GimmickCalculator.AngleOf(from);
            float lag = Mathf.DeltaAngle(angle, GimmickCalculator.RingSlot(spin + Body.Pack * PackAngle, pack.Rank, pack.Alive));
            // 이번에 나아갈 각도 (도)
            float step = Mathf.Clamp(lag + LeadAngle, -MaxStep, MaxStep);
            // 둘레가 다 막혔으면 제자리
            if (!TryRing(at, angle + step, out _goal) && !TryRing(at, angle + Mathf.Sign(step) * FarStep, out _goal) && !TryNearest(at, angle, out _goal)) _goal = Body.transform.position;
            // 자리에서 많이 벗어났는지
            bool late = Mathf.Abs(lag) > LateAngle || Mathf.Abs(from.magnitude - _ringRadius) > LateGap;
            Body.Walk(_goal, late ? Body.Monster.Speed : _ringSpeed);
        }
        #endregion

        #region TryNearest - 둘레에서 그 각도와 가장 가까운 트인 자리 (구석을 등진 사람은 둘레의 앞쪽만 트임). 둘레가 다 막혔으면 false
        /// <param name="center">둘레 가운데</param>
        /// <param name="angle">각도 (도)</param>
        /// <param name="point">찾은 자리</param>
        bool TryNearest(Vector3 center, float angle, out Vector3 point)
        {
            for (float off = 0f; off <= 180f; off += SearchStep)
                if (TryRing(center, angle + off, out point) || TryRing(center, angle - off, out point)) return true;
            point = default;
            return false;
        }
        #endregion

        #region TryRing - 둘레의 그 각도 자리를 길찾기 바닥에 붙임 (바위 속·벽 밖이면 false)
        /// <param name="center">둘레 가운데</param>
        /// <param name="angle">각도 (도)</param>
        /// <param name="point">붙인 자리</param>
        bool TryRing(Vector3 center, float angle, out Vector3 point)
        {
            // 붙일 수 있는지
            bool found = NavMesh.SamplePosition(GimmickCalculator.OnRing(center, angle, _ringRadius), out NavMeshHit hit, SampleDistance, NavMesh.AllAreas);
            point = hit.position;
            return found;
        }
        #endregion

        #region TryLunge - 틈이 난 사람이 있으면 달려들기 시작
        void TryLunge()
        {
            _prey = FindOpening();
            if (_prey == null) return;
            _lunged = 0f;
            Begin(EncircleStep.Lunge, EnemyPose.Ready, _windSeconds);
        }
        #endregion

        #region FindOpening - 등을 보였고 곧게 갈 수 있는 사람 중 가장 가까운 사람. 없으면 null
        FieldUnitController FindOpening()
        {
            // 이 적 자리
            Vector3 from = Body.transform.position;
            // 찾은 사람과 거리
            FieldUnitController best = null;
            float bestDistance = float.MaxValue;
            Field.FindInRadius(FieldTeam.Party, from, _openDistance, _near);
            foreach (FieldUnitController unit in _near)
            {
                // 그 사람
                Transform person = unit.transform;
                // 거기까지 거리
                float distance = Body.FlatDistance(person.position);
                if (distance >= bestDistance || !GimmickCalculator.IsWithin(person.position, -person.forward, from, _openAngle) || !Body.IsClear(person.position)) continue;
                best = unit;
                bestDistance = distance;
            }
            return best;
        }
        #endregion

        #region Lunge - 달려들기: 닿을 때까지 뛰고, 닿았고 준비가 끝났으면 뭄. 그 사람이 돌아보거나 쓰러지거나 다른 몬스터에게 잡혀 숨겨지거나 너무 오래 못 닿으면 안 물고 빠짐
        /// <param name="dt">프레임 시간 (초)</param>
        void Lunge(float dt)
        {
            _lunged += dt;
            if (_prey == null || !_prey.IsAlive || _prey.Cover == FieldCover.Inside || _lunged > _lungeSeconds || GimmickCalculator.IsWithin(_prey.transform.position, _prey.transform.forward, Body.transform.position, _openAngle))
            {
                Begin(EncircleStep.Back, EnemyPose.Recover, _recoverSeconds);
                return;
            }
            // 달려드는 사람 자리
            Vector3 at = _prey.transform.position;
            if (Body.DistanceTo(at) > Body.Reach(_prey))
            {
                Body.Walk(at, Body.Monster.Speed);
                return;
            }
            Body.Halt();
            Body.Turn(at - Body.transform.position, TurnSpeed, dt);
            if (_left > 0f || Body.Unit.AttackRate <= 0f) return;
            _prey.TakeDamage(Body.Monster.Damage, Body.Unit);
            Begin(EncircleStep.Bite, EnemyPose.Strike, BiteSeconds);
        }
        #endregion

        #region Back - 빠지기: 달려든 사람을 본 채 뒤로 물러나고, 끝나면 다시 둘레 돌기
        /// <param name="dt">프레임 시간 (초)</param>
        void Back(float dt)
        {
            Body.Halt();
            if (_prey != null)
            {
                // 물러날 방향
                Vector3 away = Vector3.ProjectOnPlane(Body.transform.position - _prey.transform.position, Vector3.up).normalized;
                Body.Push(away * (BackSpeed * Body.Unit.MoveScale * dt));
            }
            if (_left <= 0f) BeginCircle();
        }
        #endregion
    }
}
