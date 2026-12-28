using UnityEngine;

namespace Mage
{
    // 맞음·죽음·부활: 맞으면 무리를 깨움·물 투사에 밀림, 죽으면 눕힘, 숲 리셋에 다시 일어남
    public sealed partial class EnemyController
    {
        /// <summary>시체가 누운 높이 (몸 반지름 대비)</summary>
        const float CorpseLift = 0.5f;

        /// <summary>마지막으로 이 몬스터를 때린 몸 (없으면 null)</summary>
        public FieldUnitController Attacker { get; private set; }

        #region OnDamaged - 다른 몬스터에게 맞았으면 누가 때렸는지만 적음 (사냥감이면 이제 못 달아남). 마법사가 때렸으면 대상 체력 막대에 알림. 변이한 지역에 사는 몬스터를 그 밖에서 때렸으면 밖까지 쫓음. 꾀를 부리고 있었으면 들킴. 쉬고 있었으면 때린 몸을 쫓게 무리를 깨움
        /// <param name="unit">맞은 몸 (이 적)</param>
        /// <param name="amount">실제 피해</param>
        /// <param name="source">때린 몸 (없으면 null)</param>
        void OnDamaged(FieldUnitController unit, float amount, FieldUnitController source)
        {
            Attacker = source;
            if (source != null && source.Team != FieldTeam.Party)
            {
                _isCaught = IsQuarry;
                return;
            }
            if (source != null && source == _service.Player) _service.ReportHit(_unit);
            if (source != null && source.IsWebbed) source.Cocoon.Expose();
            if (_livesInMutatedArea && source != null && !_service.InMutatedArea(source.transform.position)) _provoked = true;
            if (Scheme != WildScheme.None) _service.Reveal(this);
            if (_state != EnemyState.Chase && _state != EnemyState.Dead && source != null && source.IsAlive) Spot(source);
        }
        #endregion

        #region OnUnitDied - 죽음: 하던 기믹과 쫓기를 그만두고, 잡고 있던 사람을 놓고, 들고 있던 금화를 떨구고, 움직임·콜라이더 끄고 눕힘, 죽음 알림
        /// <param name="unit">죽은 몸 (이 적)</param>
        void OnUnitDied(FieldUnitController unit)
        {
            _state = EnemyState.Dead;
            EndGimmick();
            LetGo();
            SetEngaged(false);
            _target = null;
            _wind = 0f;
            if (_agent.isOnNavMesh) _agent.isStopped = true;
            _agent.enabled = false;
            _collider.enabled = false;
            LayLoot();
            LieDown();
            Died?.Invoke(this);
        }
        #endregion

        #region Push - 살아 있으면 NavMesh 위로 밀쳐냄 (물 투사에 맞은 몸 알림, 늑대가 물러나기)
        /// <param name="offset">밀 거리·방향 (월드)</param>
        public void Push(Vector3 offset)
        {
            if (_state == EnemyState.Dead || !_agent.isOnNavMesh) return;
            _agent.Move(offset);
        }
        #endregion

        #region LieDown - 도형을 옆으로 눕힘 (시체)
        void LieDown() => SetRise(0f);
        #endregion

        #region SetRise - 누움(0) ~ 섬(1) 사이 모습 (리셋 연출이 일어나는 동안 부름). 짓던 자세와 바뀐 몸집은 지움
        /// <param name="t">일어난 비율 (0~1)</param>
        public void SetRise(float t)
        {
            t = Mathf.Clamp01(t);
            _posture = Vector3.zero;
            _turn = 0f;
            foreach (LimbSequence limb in _limbs) limb.Follow(EnemyPose.Stand, 1f);
            SetGirth(Vector2.one);
            _visual.localRotation = Quaternion.Slerp(Quaternion.Euler(0f, 0f, 90f), Quaternion.identity, t);
            _visual.localPosition = Vector3.up * (_unit.Radius * CorpseLift * (1f - t));
        }
        #endregion

        #region Revive - 시체면 다시 일어남 (숲 리셋): 체력을 채우고 움직임·콜라이더를 켜고 그 집에서 쉼, 현장 규칙에 등록
        /// <param name="service">현장 규칙</param>
        /// <param name="home">돌아다닐 집 (원래 적 자리)</param>
        public void Revive(FieldService service, Vector3 home)
        {
            if (_state != EnemyState.Dead || Monster == null) return;
            _service = service ?? throw new System.ArgumentNullException(nameof(service));
            BindGimmicks();
            _senseLeft = Random.Range(0f, SenseSeconds);
            _home = home;
            Lair = home;
            _unit.Init(Monster.MaxHp);
            _focusMage = Random.value < Monster.MageFocusChance;
            _wanderWait = Random.Range(0f, WanderWaitMax);
            _collider.enabled = true;
            _agent.enabled = true;
            SetRise(1f);
            _state = EnemyState.Idle;
            _unit.Damaged -= OnDamaged;
            _unit.Damaged += OnDamaged;
            _unit.Died -= OnUnitDied;
            _unit.Died += OnUnitDied;
            _unit.StatusChanged -= OnStatusChanged;
            _unit.StatusChanged += OnStatusChanged;
            _unit.SpellHit -= OnSpellHit;
            _unit.SpellHit += OnSpellHit;
            _unit.Pushed -= Push;
            _unit.Pushed += Push;
            service.RegisterEnemy(this);
        }
        #endregion
    }
}
