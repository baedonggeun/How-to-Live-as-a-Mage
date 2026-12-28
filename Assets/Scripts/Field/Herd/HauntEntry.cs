using System;
using UnityEngine;

namespace Mage
{
    /// <summary>어느 때에 조가 있을 곳과 거기서 하는 일 (DutyEntry 인스펙터 칸)</summary>
    [Serializable]
    public sealed class HauntEntry
    {
        /// <summary>파티를 찾아가는 동안 도는 반지름 (m)</summary>
        const float VisitRadius = 6f;

        /// <summary>사는 자리에서 가장 가까운 거리 (m)</summary>
        [SerializeField, Min(0f)] float _near;

        /// <summary>사는 자리에서 가장 먼 거리 (m). 0이면 저마다 쉬는 곳에 있음</summary>
        [SerializeField, Min(0f)] float _far;

        /// <summary>거기서 돌아다니는 반지름 (m)</summary>
        [SerializeField, Min(0f)] float _radius;

        /// <summary>거기까지 가는 빠르기 (제 속도 대비)</summary>
        [SerializeField, Range(0f, 1f)] float _pace;

        /// <summary>한 곳에 머무는 시간 (초). 지나면 옆으로 돌아 다음 곳으로 감. 0이면 그 때가 끝날 때까지 한 곳</summary>
        [SerializeField, Min(0f)] float _stay;

        /// <summary>알아채는 거리와 듣는 거리 배율</summary>
        [SerializeField, Min(0f)] float _sense;

        /// <summary>하는 일</summary>
        [SerializeField] HauntHabit _habits;

        /// <summary>파티가 조에게서 이만큼 안에 있으면 찾아가 덤빌 수 있음 (m). 0이면 안 찾아감</summary>
        [SerializeField, Min(0f)] float _visit;

        /// <summary>쉬는 곳에서 이만큼 안에 있는 사람만 알아채고 쫓음 (m). 0이면 어디까지든 쫓음</summary>
        [SerializeField, Min(0f)] float _leash;

        /// <summary>사는 자리에서 가장 가까운 거리 (m)</summary>
        public float Near => _near;

        /// <summary>사는 자리에서 가장 먼 거리 (m). 0이면 저마다 쉬는 곳에 있음</summary>
        public float Far => _far;

        /// <summary>거기서 돌아다니는 반지름 (m)</summary>
        public float Radius => _radius;

        /// <summary>거기까지 가는 빠르기 (제 속도 대비)</summary>
        public float Pace => _pace;

        /// <summary>한 곳에 머무는 시간 (초). 0이면 그 때가 끝날 때까지 한 곳</summary>
        public float Stay => _stay;

        /// <summary>알아채는 거리와 듣는 거리 배율</summary>
        public float Sense => _sense;

        /// <summary>파티가 조에게서 이만큼 안에 있으면 찾아가 덤빌 수 있음 (m). 0이면 안 찾아감</summary>
        public float Visit => _visit;

        /// <summary>쉬는 곳에서 이만큼 안에 있는 사람만 알아채고 쫓음 (m). 0이면 어디까지든 쫓음</summary>
        public float Leash => _leash;

        #region Has - 그 일을 하는지
        /// <param name="habit">일</param>
        public bool Has(HauntHabit habit) => (_habits & habit) != 0;
        #endregion

        #region ForVisit - 이 때에 파티를 찾아가면 하는 일: 쉬거나 사냥하지 않고 파티 둘레를 봄. 꾀를 쓰는 종은 찾아가서도 씀
        public HauntEntry ForVisit() => new() { _radius = VisitRadius, _pace = 1f, _sense = Mathf.Max(1f, _sense), _habits = _habits & HauntHabit.Schemes };
        #endregion
    }
}
