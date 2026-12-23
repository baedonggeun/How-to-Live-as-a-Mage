using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '룬 그려 주문 쓰기' (고블린 주술사): 알아챈 사람이 주문이 닿는 거리에 보이면, 쓸 줄 아는 주문 중 아무거나 하나를 골라 허공에 룬을 하나씩 그리고(준비) → 주문을 쓰고(때리기) → 손을 내림(후딜). 룬이 많은 주문일수록 오래 그림. 걷는 사람은 그대로 걸어갈 곳을 앞질러 겨눔. 다 그렸을 때 그 사람이 멀어졌거나 바위에 가려졌으면 룬만 사라지고 주문은 안 나감. 그리는 중에 쓰러지거나 달아나기로 넘어가도 룬이 사라짐</summary>
    public sealed partial class RuneCastGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum CastStep
        {
            /// <summary>허공에 룬 그리기 (준비)</summary>
            Draw,

            /// <summary>주문 쓰기 (때리기)</summary>
            Cast,

            /// <summary>손 내리기 (후딜)</summary>
            Lower,
        }

        /// <summary>그 사람 쪽으로 도는 속도 (도/초)</summary>
        const float TurnSpeed = 540f;

        /// <summary>주문을 쓴 자세를 보이는 시간 (초)</summary>
        const float CastSeconds = 0.15f;

        /// <summary>그리는 사이에 주문이 닿는 거리보다 이만큼 더 멀어지면 주문이 안 나감 (m)</summary>
        const float LostMargin = 6f;

        /// <summary>쓸 줄 아는 룬 주문 (혼자 던지는 룬)</summary>
        [SerializeField] RuneSO[] _runes;

        /// <summary>쓸 줄 아는 다중 룬 마법 (그 자리에 남는 필드 주문은 아직 못 씀: SpellFieldController가 적 편만 맞힘)</summary>
        [SerializeField] SpellSO[] _spells;

        /// <summary>주문 탄 프리팹 (SpellProjectile.prefab. 인스펙터에서만 연결)</summary>
        [SerializeField] SpellProjectileController _projectilePrefab;

        /// <summary>주문 필드 프리팹 (SpellField.prefab. 인스펙터에서만 연결)</summary>
        [SerializeField] SpellFieldController _fieldPrefab;

        /// <summary>주문이 나가는 곳 (몸 앞. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _hand;

        /// <summary>그리는 룬을 보이는 연출 (자식. 인스펙터에서만 연결)</summary>
        [SerializeField] RuneDrawSequence _drawing;

        /// <summary>주문이 닿는 거리 (m)</summary>
        [SerializeField, Min(0f)] float _range = 12f;

        /// <summary>룬 하나를 그리는 시간 (초, 준비)</summary>
        [SerializeField, Min(0.01f)] float _secondsPerRune = 1f;

        /// <summary>손을 내리는 시간 (초, 후딜)</summary>
        [SerializeField, Min(0f)] float _recoverSeconds = 1f;

        /// <summary>쓸 줄 아는 주문 (그릴 룬, 현장 값)</summary>
        readonly List<(IReadOnlyList<RuneSO> runes, FieldCastSpec cast)> _known = new();

        /// <summary>주문 효과 (맞히기)</summary>
        SpellEffectService _effects;

        /// <summary>지금 단계</summary>
        CastStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>고른 주문 (_known 차례)</summary>
        int _chosen;

        /// <summary>노리는 사람</summary>
        FieldUnitController _mark;

        /// <summary>노리는 사람이 걷는 속도 (m/s, 방향 포함. 살필 때마다 그사이 간 거리로 잼)</summary>
        Vector3 _walk;

        /// <summary>지난번 살필 때 노리는 사람이 있던 자리</summary>
        Vector3 _markAt;

        /// <summary>지난번 살핀 다음 흐른 시간 (초)</summary>
        float _sinceLook;

        /// <summary>고른 주문을 다 그리는 시간 (초)</summary>
        float DrawSeconds => _known[_chosen].runes.Count * _secondsPerRune;

        #region Bind - 주문 효과와 쓸 줄 아는 주문의 값을 미리 만들어 둠
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            base.Bind(body, field);
            _effects = new SpellEffectService(_projectilePrefab, _fieldPrefab, _hand, body.Unit, field);
            _known.Clear();
            foreach (RuneSO rune in _runes) _known.Add((new[] { rune }, FieldCastSpec.FromRune(rune, string.Empty, 1)));
            foreach (SpellSO spell in _spells) _known.Add((spell.Runes, FieldCastSpec.FromSpell(spell, string.Empty, spell.Runes.Count)));
        }
        #endregion

        #region CanStart - 쓸 줄 아는 주문이 있고, 알아챈 사람이 주문이 닿는 거리에 보이는지
        public override bool CanStart() => _known.Count > 0 && Body.Noticed != null && Reaches(Body.Noticed, _range);
        #endregion

        #region Reaches - 그 사람이 그 거리 안에 있고 바위·나무에 안 가려졌는지
        /// <param name="person">볼 사람</param>
        /// <param name="range">거리 (m)</param>
        bool Reaches(FieldUnitController person, float range) => Body.FlatDistance(person.transform.position) <= range && !Field.IsBlocked(_hand.position, person.AimPoint);
        #endregion

        #region Enter - 쓸 주문을 아무거나 고르고 룬 그리기부터
        public override void Enter()
        {
            _chosen = Random.Range(0, _known.Count);
            Mark(Body.Noticed);
            _drawing.Show(_known[_chosen].runes);
            Begin(CastStep.Draw, EnemyPose.Raise, DrawSeconds);
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        /// <param name="pose">자세</param>
        /// <param name="seconds">남은 시간 (초)</param>
        void Begin(CastStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Mark - 노리는 사람을 정함 (걷는 속도는 다음에 살필 때부터 잼)
        /// <param name="person">노릴 사람</param>
        void Mark(FieldUnitController person)
        {
            _mark = person;
            _markAt = person.transform.position;
            _walk = Vector3.zero;
            _sinceLook = 0f;
        }
        #endregion

        #region Tick - 제자리에서 지금 단계를 돌림 (상태 이상 공격 빠르기로 흐름). 손을 다 내렸으면 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            Body.Halt();
            _left -= dt * Body.Unit.AttackRate;
            switch (_step)
            {
                case CastStep.Draw:
                    return Draw(dt);
                case CastStep.Cast:
                    if (_left <= 0f) Begin(CastStep.Lower, EnemyPose.Spent, _recoverSeconds);
                    return true;
                default:
                    return _left > 0f;
            }
        }
        #endregion

        #region Draw - 노리는 사람을 보며 그린 만큼 룬을 보이고, 다 그렸으면 주문을 씀. 노리던 사람이 쓰러지면 다음 사람으로 바꾸고, 아무도 없으면 false
        /// <param name="dt">프레임 시간 (초)</param>
        bool Draw(float dt)
        {
            if (_mark == null || !_mark.IsAlive)
            {
                if (Body.Noticed == null) return false;
                Mark(Body.Noticed);
            }
            Look(dt);
            Body.Turn(_mark.transform.position - Body.transform.position, TurnSpeed, dt);
            _drawing.SetProgress(1f - _left / DrawSeconds);
            if (_left <= 0f) Cast();
            return true;
        }
        #endregion

        #region Look - 살필 차례면 노리는 사람이 걷는 속도를 잼
        /// <param name="dt">프레임 시간 (초)</param>
        void Look(float dt)
        {
            _sinceLook += dt;
            if (!Body.Sensing) return;
            // 지금 그 사람 자리
            Vector3 at = _mark.transform.position;
            _walk = Vector3.ProjectOnPlane(at - _markAt, Vector3.up) / _sinceLook;
            _markAt = at;
            _sinceLook = 0f;
        }
        #endregion

        #region Cast - 룬을 지우고, 노리는 사람이 아직 닿는 곳에 보이면 주문을 씀
        void Cast()
        {
            _drawing.Hide();
            // 쓸 주문
            FieldCastSpec cast = _known[_chosen].cast;
            if (Reaches(_mark, _range + LostMargin)) _effects.Apply(cast, _effects.AimAt(cast, _mark, _walk));
            Begin(CastStep.Cast, EnemyPose.Strike, CastSeconds);
        }
        #endregion

        #region Exit - 그리던 룬을 지움
        public override void Exit() => _drawing.Hide();
        #endregion
    }
}
