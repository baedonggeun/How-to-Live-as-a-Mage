using UnityEngine;

namespace Mage
{
    // 겁 (전초기지 밖 무리만): 겁내는 종이나 사냥꾼을 보면(무리 캡슐이 알려 줌) 달아남. 알리고 달아나는 종은 그 기믹이 하고, 나머지는 여기서 그냥 멀어짐
    public sealed partial class EnemyController
    {
        /// <summary>사냥감으로 찍히면 사냥꾼보다 이만큼 느림 (사냥꾼의 속도 대비. 무리에서 뒤처져 따라잡히게)</summary>
        const float QuarryPace = 0.65f;

        /// <summary>겁내는 몬스터 (없으면 null)</summary>
        EnemyController _fear;

        /// <summary>사냥꾼에게 물려서 못 달아나는지</summary>
        bool _isCaught;

        /// <summary>사냥감으로 찍혔는지 (달아나도 숨을 곳에는 못 들어감)</summary>
        public bool IsQuarry { get; private set; }

        /// <summary>피할 몸: 알아챈 사람, 없으면 겁내는 몬스터 (둘 다 없으면 null)</summary>
        public FieldUnitController Threat => Noticed != null ? Noticed : IsAfraid ? _fear.Unit : null;

        /// <summary>달아나는 속도 (m/s, 상태 이상 배율 전). 사냥감으로 찍혔으면 사냥꾼보다 느리고, 물렸으면 0</summary>
        public float FleeSpeed => _isCaught ? 0f : IsQuarry && Noticed == null && IsAfraid ? Mathf.Min(Speed, _fear.Speed * QuarryPace) : Speed;

        /// <summary>겁내는 몬스터를 피하는 중인지</summary>
        bool IsAfraid => _fear != null && _fear.Unit.IsAlive;

        #region Frighten - 이 몬스터를 보고 겁먹음 (사람을 알아챘거나 하늘에 있거나 벌써 겁먹었으면 무시). 스스로 본 몬스터만 알리는 동작을 함
        /// <param name="threat">겁내는 몬스터</param>
        /// <param name="spotted">스스로 봤는지 (아니면 무리가 알려 줌)</param>
        public void Frighten(EnemyController threat, bool spotted)
        {
            if (_state != EnemyState.Idle || IsAloft || IsAfraid) return;
            _fear = threat;
            Spotted = spotted;
            _repath = 0f;
            Recheck();
        }
        #endregion

        #region Mark - 사냥감으로 찍거나, 사냥꾼이 그만둬서 풂
        /// <param name="isQuarry">사냥감인지</param>
        public void Mark(bool isQuarry)
        {
            IsQuarry = isQuarry;
            _isCaught = false;
        }
        #endregion

        #region FeelFear - 살필 차례에 봄: 겁내던 몬스터가 쓰러졌거나 치워졌거나 46m 넘게 멀어졌으면 마음을 놓고 있을 곳으로 돌아감
        void FeelFear()
        {
            if (ReferenceEquals(_fear, null) || (IsAfraid && DistanceTo(_fear.transform.position) <= GiveUpDistance)) return;
            Calm();
            if (_state == EnemyState.Idle) Depart();
        }
        #endregion

        #region Calm - 겁먹은 것을 잊음
        void Calm()
        {
            _fear = null;
            if (_state == EnemyState.Idle) Spotted = false;
        }
        #endregion

        #region RunAway - 겁내는 몬스터에게서 무리가 한쪽으로 멀어짐 (알리고 달아나는 기믹이 없는 종)
        void RunAway()
        {
            if (!WalkDue) return;
            // 겁내는 몬스터의 자리
            Vector3 threat = _fear.transform.position;
            Walk(Escape(threat, _service.PackOf(this).Center - threat), FleeSpeed);
        }
        #endregion
    }
}
