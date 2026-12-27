using UnityEngine;

namespace Mage
{
    /// <summary>파티를 먼저 본 무리가 수를 견줘 함께 고르는 꾀</summary>
    public enum WildScheme
    {
        /// <summary>없음 (바로 싸움)</summary>
        None,

        /// <summary>파티보다 적음: 떨어져서 뒤를 밟고, 하나는 굴에 알리러 감</summary>
        Tail,

        /// <summary>수가 비슷함: 앞쪽 길목에 숨었다가 덮침</summary>
        Ambush,

        /// <summary>훨씬 많음: 뿔나팔을 불고 다 함께 덤빔</summary>
        Raid,
    }

    // 꾀 (전초기지 밖을 돌아다니는 고블린만): 파티를 멀리서 먼저 보면 둘레의 동료와 함께 고른 일. 그 일은 뒤밟기·길목에 숨기·뿔나팔 기믹이 하고, 하나라도 들키면 다 같이 싸움
    public sealed partial class EnemyController
    {
        /// <summary>이보다 가까우면 맞닥뜨린 것 (m, 임시). 꾀를 부릴 새 없이 싸움</summary>
        public const float MeetDistance = 14f;

        /// <summary>쉬는 곳에서 이만큼은 나와 있어야 꾀를 씀 (m, 임시). 굴 앞을 지키던 몸은 그 자리에서 싸움</summary>
        const float LeaveDistance = 30f;

        /// <summary>꾀를 그만둔 다음 멀리 있는 파티를 모른 척하는 시간 (초, 임시)</summary>
        const float BoredSeconds = 60f;

        /// <summary>멀리 있는 파티를 모른 척할 남은 시간 (초)</summary>
        float _bored;

        /// <summary>지금 하기로 한 꾀</summary>
        public WildScheme Scheme { get; private set; }

        /// <summary>숨을 자리 (길목에 숨기로 했을 때)</summary>
        public Vector3 Hideaway { get; private set; }

        /// <summary>지금 하는 일이 꾀를 쓰는 일인지</summary>
        bool Schemes => _haunt != null && _haunt.Has(HauntHabit.Schemes);

        #region CanScheme - 그 사람을 먼저 본 것인지: 꾀를 쓰는 일을 하는 중이고, 쉬는 곳에서 나와 있고, 그 사람이 아직 멀리 있음
        /// <param name="seen">본 사람</param>
        bool CanScheme(FieldUnitController seen) => Schemes && FlatDistance(Lair) > LeaveDistance && DistanceTo(seen.transform.position) > MeetDistance;
        #endregion

        #region Plan - 무리가 고른 꾀를 받음 (현장 규칙이 둘레의 동료마다 부름). 쉬고 있었으면 깨어 그 사람을 알아챔
        /// <param name="scheme">꾀</param>
        /// <param name="target">본 사람</param>
        /// <param name="hideaway">숨을 자리</param>
        public void Plan(WildScheme scheme, FieldUnitController target, Vector3 hideaway)
        {
            Scheme = scheme;
            Hideaway = hideaway;
            if (_state == EnemyState.Chase) Recheck();
            else Wake(target);
        }
        #endregion

        #region Attack - 꾀를 그만두고 싸움 (들켰거나, 덮치거나, 뿔나팔을 다 붊)
        public void Attack()
        {
            if (Scheme == WildScheme.None) return;
            Scheme = WildScheme.None;
            Recheck();
        }
        #endregion

        #region Tire - 꾀를 그만두고 돌아감. 한동안은 맞닥뜨리지 않으면 모른 척함
        public void Tire()
        {
            GiveUp();
            _bored = BoredSeconds;
        }
        #endregion

        #region OnSpellHit - 파티의 주문에 맞음 (몸 알림. 피해가 없는 주문도): 꾀를 부리고 있었으면 들킴
        /// <param name="unit">이 적의 몸</param>
        /// <param name="element">주문 원소</param>
        /// <param name="source">쓴 사람 (없으면 null)</param>
        void OnSpellHit(FieldUnitController unit, SpellElement element, FieldUnitController source)
        {
            if (Scheme != WildScheme.None && source != null && source.Team == FieldTeam.Party) _service.Reveal(this);
        }
        #endregion
    }
}
