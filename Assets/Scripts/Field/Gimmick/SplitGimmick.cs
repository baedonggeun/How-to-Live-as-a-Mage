using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mage
{
    /// <summary>기믹 '둘로 나뉘기' (슬라임): 칼에 베이거나 사람을 잡은 채 크게 다치면, 출렁이다가 작은 몬스터 둘로 갈라짐. 얼었거나 타는 중이면 안 나뉘고, 출렁이는 동안 얼거나 타도 그만둠. 원래 몸은 안 보이고 안 맞는 채로 남아 있다가 둘이 다 쓰러지면 같이 쓰러짐 (의뢰는 그때 한 마리로 셈)</summary>
    public sealed partial class SplitGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum SplitStep
        {
            /// <summary>출렁이기</summary>
            Wobble,

            /// <summary>갈라진 채로 있기 (원래 몸은 안 보임)</summary>
            Parted,
        }

        /// <summary>갈라진 몬스터 프리팹 (이 기믹이 안 붙은 것. 인스펙터에서만 연결)</summary>
        [SerializeField] EnemyController _piecePrefab;

        /// <summary>갈라진 몬스터 데이터 (인스펙터에서만 연결)</summary>
        [SerializeField] MonsterSO _pieceMonster;

        /// <summary>출렁이는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _wobbleSeconds = 0.5f;

        /// <summary>갈라진 둘이 원래 자리에서 양옆으로 떨어지는 거리 (m)</summary>
        [SerializeField, Min(0f)] float _apart = 0.9f;

        /// <summary>갈라진 둘</summary>
        readonly List<EnemyController> _pieces = new();

        /// <summary>지금 단계</summary>
        SplitStep _step;

        /// <summary>출렁이는 남은 시간 (초)</summary>
        float _left;

        /// <summary>방금 칼에 베였는지</summary>
        bool _cut;

        /// <summary>갈라진 다음에는 다른 기믹으로 안 넘어감</summary>
        public override bool Locked => _step == SplitStep.Parted;

        /// <summary>갈라진 다음의 원래 몸은 안 싸움 (갈라진 둘이 싸움)</summary>
        public override bool Fights => _step == SplitStep.Wobble;

        /// <summary>얼었거나 타는 중이라 못 나뉘는지</summary>
        bool Stiff => Body.Unit.HasStatus(FieldStatus.Burn) || Body.Unit.HasStatus(FieldStatus.Freeze);

        #region Bind - 안 갈라진 몸으로 시작하고 (다시 일어난 몸은 다시 보이게), 칼에 베이는지 듣기 시작
        /// <param name="body">이 기믹을 하는 몸</param>
        /// <param name="field">현장 규칙</param>
        public override void Bind(EnemyController body, FieldService field)
        {
            Unlisten();
            base.Bind(body, field);
            _step = SplitStep.Wobble;
            _cut = false;
            _pieces.Clear();
            if (body.Unit.Cover != FieldCover.Open) body.SetCover(FieldCover.Open);
            body.Unit.Cut += OnCut;
        }
        #endregion

        #region CanStart - 칼에 베였거나 사람을 잡은 채 크게 다쳤고, 타거나 얼지 않았는지
        public override bool CanStart() => (_cut || Body.IsWounded) && !Stiff;
        #endregion

        #region Enter - 출렁이기부터 (잡고 있던 사람은 몸이 벌써 놓았음)
        public override void Enter()
        {
            _cut = false;
            _step = SplitStep.Wobble;
            _left = _wobbleSeconds;
            Body.BeginStep(EnemyPose.Wobble);
        }
        #endregion

        #region Tick - 제자리에서 출렁이다가 갈라짐. 출렁이는 동안 타거나 얼면 그만둠. 갈라진 다음에는 둘이 다 쓰러졌는지 보고 같이 쓰러짐
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            if (_step == SplitStep.Parted)
            {
                if (Body.Sensing && !AnyPieceAlive()) Body.Unit.TakeDamage(float.MaxValue, null);
                return true;
            }
            if (Stiff) return false;
            Body.Halt();
            _left -= dt * Body.Unit.AttackRate;
            if (_left <= 0f) Part();
            return true;
        }
        #endregion

        #region Part - 원래 몸을 숨기고 양옆에 작은 몬스터를 하나씩 놓음. 알아챈 사람이 있으면 바로 쫓음
        void Part()
        {
            // 알아챈 사람 (없으면 null)
            FieldUnitController target = Body.Noticed;
            _step = SplitStep.Parted;
            Body.SetCover(FieldCover.Inside);
            Body.Leave();
            for (int side = -1; side <= 1; side += 2)
            {
                // 갈라진 하나
                EnemyController piece = Instantiate(_piecePrefab, FieldService.Sample(Body.transform.position + Body.transform.right * (side * _apart)), Body.transform.rotation);
                SceneManager.MoveGameObjectToScene(piece.gameObject, gameObject.scene);
                piece.Init(_pieceMonster, Field, string.Empty, Body.Pack);
                if (target != null) piece.Wake(target);
                _pieces.Add(piece);
            }
        }
        #endregion

        #region AnyPieceAlive - 갈라진 것 중 아직 산 것이 있는지 (치워진 것은 안 셈)
        bool AnyPieceAlive()
        {
            foreach (EnemyController piece in _pieces)
                if (piece != null && piece.Unit.IsAlive) return true;
            return false;
        }
        #endregion

        #region OnCut - 칼에 베임: 타거나 얼지 않았고 아직 안 갈라졌으면 다음 프레임에 바로 나뉨
        /// <param name="unit">베인 몸 (이 적)</param>
        void OnCut(FieldUnitController unit)
        {
            if (Stiff || _step == SplitStep.Parted) return;
            _cut = true;
            Body.Recheck();
        }
        #endregion

        #region Unlisten - 듣기를 그만둠 (안 듣고 있으면 아무 일 없음)
        void Unlisten()
        {
            if (Body != null) Body.Unit.Cut -= OnCut;
        }
        #endregion

        #region OnDestroy - 듣기를 그만둠
        void OnDestroy() => Unlisten();
        #endregion
    }
}
