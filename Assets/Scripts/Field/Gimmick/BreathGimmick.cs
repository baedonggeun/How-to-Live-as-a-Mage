using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '불 뿜기' (샐러맨더): 차원문 둘레의 변이한 지역 안에 들어온 사람이 불이 닿는 거리에 있으면, 숨을 들이쉬었다가 둘레에 불을 뿜음. 맞은 사람은 화상에 걸리고, 뿜은 땅은 한동안 타서 설 자리가 줄어듦 (물 주문을 떨어뜨리면 꺼짐). 앞서 태운 땅이 아직 타는 동안 그 위에서는 다시 안 뿜음. 비 오는 날은 불이 약함</summary>
    public sealed partial class BreathGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum BreathStep
        {
            /// <summary>숨 들이쉬기</summary>
            Inhale,

            /// <summary>둘레 땅에 불 뿜기</summary>
            Breathe,

            /// <summary>숨 고르기</summary>
            Rest,
        }

        /// <summary>노리는 사람 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 240f;

        /// <summary>불꽃이 보이는 높이 (m)</summary>
        const float FlashHeight = 0.6f;

        /// <summary>불 색</summary>
        static readonly Color FireColor = new(1f, 0.42f, 0.08f);

        /// <summary>타는 땅 프리팹 (SpellField.prefab. 인스펙터에서만 연결)</summary>
        [SerializeField] SpellFieldController _firePrefab;

        /// <summary>불꽃이 터지는 모습을 빌릴 프리팹 (SpellProjectile.prefab. 인스펙터에서만 연결)</summary>
        [SerializeField] SpellProjectileController _flashPrefab;

        /// <summary>불이 닿는 거리 (m, 몸 가운데에서)</summary>
        [SerializeField, Min(0f)] float _reach = 4.5f;

        /// <summary>숨을 들이쉬는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _inhaleSeconds = 1f;

        /// <summary>불을 뿜는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _breatheSeconds = 0.4f;

        /// <summary>숨을 고르는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _restSeconds = 2.5f;

        /// <summary>불에 맞은 피해</summary>
        [SerializeField, Min(0f)] float _damage = 16f;

        /// <summary>타는 땅의 세기가 절반이 되는 거리 (m. 여기까지 불이 보임)</summary>
        [SerializeField, Min(0.1f)] float _fireRadius = 3f;

        /// <summary>땅이 타는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _fireSeconds = 12f;

        /// <summary>타는 땅 가운데의 초당 피해</summary>
        [SerializeField, Min(0f)] float _firePerSecond = 5f;

        /// <summary>불에 맞은 사람 (뿜을 때마다 다시 씀)</summary>
        readonly List<FieldUnitController> _burnt = new();

        /// <summary>지금 단계</summary>
        BreathStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>마지막으로 태운 땅 (다 탔거나 꺼졌으면 null)</summary>
        SpellFieldController _fire;

        #region CanStart - 알아챈 사람이 변이한 지역 안에 있고 불이 닿는 거리인지, 지금 선 땅이 아직 타고 있지 않은지
        public override bool CanStart()
        {
            if (Body.Noticed == null || (_fire != null && Body.DistanceTo(_fire.transform.position) <= _fireRadius)) return false;
            // 노리는 사람 자리
            Vector3 at = Body.Noticed.transform.position;
            return Body.DistanceTo(at) <= _reach && Field.InMutatedArea(at);
        }
        #endregion

        #region Enter - 숨 들이쉬기부터
        public override void Enter() => Begin(BreathStep.Inhale, EnemyPose.Inhale, _inhaleSeconds);
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="pose">자세</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(BreathStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 제자리에서 숨 들이쉬기 (노리는 사람을 봄) → 불 뿜기 → 숨 고르기. 상태 이상 공격 빠르기로 흐름
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            Body.Halt();
            if (_step == BreathStep.Inhale && Body.Noticed != null) Body.Turn(Body.Noticed.transform.position - Body.transform.position, TurnSpeed, dt);
            _left -= dt * Body.Unit.AttackRate;
            if (_left > 0f) return true;
            switch (_step)
            {
                case BreathStep.Inhale:
                    Breathe();
                    Begin(BreathStep.Breathe, EnemyPose.Strike, _breatheSeconds);
                    return true;
                case BreathStep.Breathe:
                    Begin(BreathStep.Rest, EnemyPose.Recover, _restSeconds);
                    return true;
                default:
                    return false;
            }
        }
        #endregion

        #region Breathe - 둘레의 사람을 모두 태우고 (피해 + 화상) 그 땅에 불을 남김
        void Breathe()
        {
            // 뿜는 자리와 지금 날씨에서 불의 세기
            Vector3 center = Body.transform.position;
            float power = Field.PowerScale(SpellElement.Fire);
            Field.FindInRadius(FieldTeam.Party, center, _reach, _burnt);
            foreach (FieldUnitController person in _burnt) person.TakeSpell(_damage * power, FieldStatus.Burn, SpellElement.Fire, Body.Unit);
            Instantiate(_flashPrefab, center, Quaternion.identity).Flash(center + Vector3.up * FlashHeight, _reach, FireColor);
            _fire = Instantiate(_firePrefab, center, Quaternion.identity);
            _fire.Launch(_fireRadius, _fireSeconds, _firePerSecond * power, FieldStatus.None, SpellElement.Fire, Body.Unit, Field, FireColor);
        }
        #endregion
    }
}
