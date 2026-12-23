using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '노래로 홀리기' (하피): 무리에서 하나가 하늘에 떠서 노래해, 모험가 둘까지 가까운 벼랑 끝으로 걸어가 떨어지게 함 (벼랑이 없으면 노래하는 하피 밑으로). 노래하는 하피가 맞으면 바로 끊기고, 무리는 20초 동안 다시 안 함. 플레이어는 안 홀림</summary>
    public sealed partial class SongGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum SongStep
        {
            /// <summary>노래 시작하기 (준비)</summary>
            Begin,

            /// <summary>노래하기 (홀려서 걷게 함)</summary>
            Sing,

            /// <summary>노래가 끊김 (후딜)</summary>
            Broken,
        }

        /// <summary>노래하러 가는 속도 (m/s)</summary>
        const float HoverSpeed = 6f;

        /// <summary>노래가 들리는 거리 (m). 이 안의 모험가를 홀림</summary>
        [SerializeField, Min(0f)] float _hearDistance = 25f;

        /// <summary>벼랑을 찾는 거리 (m)</summary>
        [SerializeField, Min(0f)] float _brinkDistance = 25f;

        /// <summary>한 번에 홀리는 수 (명)</summary>
        [SerializeField, Min(1)] int _count = 2;

        /// <summary>노래하는 높이 (m)</summary>
        [SerializeField, Min(0f)] float _height = 6f;

        /// <summary>노래를 시작하는 시간 (초, 준비)</summary>
        [SerializeField, Min(0f)] float _beginSeconds = 1f;

        /// <summary>끊긴 다음 못 움직이는 시간 (초, 후딜)</summary>
        [SerializeField, Min(0f)] float _brokenSeconds = 1f;

        /// <summary>끊기거나 끝난 다음 무리가 다시 노래하기까지 (초)</summary>
        [SerializeField, Min(0f)] float _restSeconds = 20f;

        /// <summary>둘레 사람, 홀린 사람, 무리를 담는 목록 (다시 씀)</summary>
        readonly List<FieldUnitController> _people = new();
        readonly List<FieldUnitController> _charmed = new();
        readonly List<EnemyController> _pack = new();

        /// <summary>지금 단계</summary>
        SongStep _step;

        /// <summary>지금 단계의 남은 시간 (초)</summary>
        float _left;

        /// <summary>노래하는 자리</summary>
        Vector3 _perch;

        /// <summary>마지막으로 끝난 시각 (게임 시간, 초)</summary>
        float _endedAt = float.NegativeInfinity;

        /// <summary>지금 노래하는 중인지 (무리에서 하나만 함)</summary>
        public bool IsSinging { get; private set; }

        #region Bind - 맞는지 듣기 시작
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            Unlisten();
            base.Bind(body, field);
            body.Unit.Damaged += OnDamaged;
        }
        #endregion

        #region CanStart - 하늘에서 파티를 알아챘고, 홀릴 모험가가 있고, 무리가 노래한 지 오래됐는지
        public override bool CanStart()
        {
            if (!Body.IsAloft || Body.Noticed == null) return false;
            Field.FindPack(Body, EnemyController.GiveUpDistance, _pack);
            foreach (EnemyController mate in _pack)
                if (mate.TryGetComponent(out SongGimmick song) && (song.IsSinging || Time.time - song._endedAt < _restSeconds)) return false;
            FindListeners();
            return _people.Count > 0;
        }
        #endregion

        #region FindListeners - 노래가 들리는, 홀릴 수 있는 모험가를 담음 (마법사와 벌써 홀린 사람은 뺌)
        void FindListeners()
        {
            Field.FindInRadius(FieldTeam.Party, Body.transform.position, _hearDistance, _people);
            for (int i = _people.Count - 1; i >= 0; i--)
                if (_people[i] == Field.Player || _people[i].IsCharmed) _people.RemoveAt(i);
        }
        #endregion

        #region Enter - 노래할 자리를 정하고 노래 시작하기부터
        public override void Enter()
        {
            IsSinging = true;
            _perch = FieldService.Below(Body.transform.position) + Vector3.up * _height;
            Begin(SongStep.Begin, EnemyPose.Warn, _beginSeconds);
        }
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">시작할 단계</param>
        /// <param name="pose">그 단계의 자세</param>
        /// <param name="seconds">그 단계의 시간 (초)</param>
        void Begin(SongStep step, EnemyPose pose, float seconds)
        {
            _step = step;
            _left = seconds;
            Body.BeginStep(pose);
        }
        #endregion

        #region Tick - 자리에 떠서 노래함. 홀린 사람이 다 떨어지거나 쓰러졌으면 끝. 끊겼으면 잠깐 멈췄다가 끝
        /// <param name="dt">이번 프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            if (!Body.IsAloft) return false;
            _left -= dt * Body.Unit.AttackRate;
            Body.Fly(_perch, HoverSpeed, dt);
            switch (_step)
            {
                case SongStep.Begin:
                    if (_left > 0f) return true;
                    Charm();
                    Begin(SongStep.Sing, EnemyPose.Aim, 0f);
                    return true;
                case SongStep.Sing:
                    if (!Body.Sensing) return true;
                    for (int i = _charmed.Count - 1; i >= 0; i--)
                        if (_charmed[i] == null || !_charmed[i].IsAlive || !_charmed[i].IsCharmed) _charmed.RemoveAt(i);
                    return _charmed.Count > 0;
                default:
                    return _left > 0f;
            }
        }
        #endregion

        #region Charm - 들리는 모험가를 정한 수까지 홀려서 저마다 가까운 벼랑 끝으로 걷게 함 (벼랑이 없으면 이 하피 밑으로)
        void Charm()
        {
            FindListeners();
            foreach (FieldUnitController person in _people)
            {
                if (_charmed.Count >= _count) return;
                // 그 사람이 걸어갈 끝과 벼랑 밖
                bool cliff = FieldService.FindBrink(person.transform.position, _brinkDistance, out Vector3 brink, out Vector3 outward);
                person.Charm(cliff ? brink : FieldService.Below(_perch), outward);
                _charmed.Add(person);
            }
        }
        #endregion

        #region Release - 홀린 사람을 다 깨움
        void Release()
        {
            foreach (FieldUnitController person in _charmed)
                if (person != null) person.Uncharm();
            _charmed.Clear();
        }
        #endregion

        #region Exit - 노래가 끝남: 홀린 사람을 깨우고 끝난 때를 적음
        public override void Exit()
        {
            Release();
            IsSinging = false;
            _endedAt = Time.time;
        }
        #endregion

        #region OnDamaged - 노래하다 맞으면 바로 끊김
        /// <param name="unit">이 몸</param>
        /// <param name="amount">깎인 체력</param>
        /// <param name="source">때린 몸</param>
        void OnDamaged(FieldUnitController unit, float amount, FieldUnitController source)
        {
            if (!IsSinging || _step == SongStep.Broken) return;
            Release();
            Begin(SongStep.Broken, EnemyPose.Stuck, _brokenSeconds);
        }
        #endregion

        #region Unlisten - 듣기를 그만둠 (안 듣고 있으면 아무 일 없음)
        void Unlisten()
        {
            if (Body != null) Body.Unit.Damaged -= OnDamaged;
        }
        #endregion

        #region OnDestroy - 홀린 사람을 깨우고 듣기를 그만둠
        void OnDestroy()
        {
            Release();
            Unlisten();
        }
        #endregion
    }
}
