using System;
using UnityEngine;

namespace Mage
{
    /// <summary>무리의 조 하나가 하루 동안 맡는 일 (HerdSO 인스펙터 칸. 경비, 정찰조, 채집조, 사냥패…): 때마다 있을 곳과 하는 일</summary>
    [Serializable]
    public sealed class DutyEntry
    {
        /// <summary>이 몬스터가 든 조가 먼저 맡음 (홉고블린이 이끄는 정찰조, 사냥꾼이 든 사냥패. 비우면 아무 조나)</summary>
        [SerializeField] MonsterSO _lead;

        /// <summary>낮</summary>
        [SerializeField] HauntEntry _day;

        /// <summary>저녁</summary>
        [SerializeField] HauntEntry _evening;

        /// <summary>밤</summary>
        [SerializeField] HauntEntry _night;

        /// <summary>새벽</summary>
        [SerializeField] HauntEntry _dawn;

        /// <summary>비가 오면 때와 상관없이 따로 하는 일이 있는지</summary>
        [SerializeField] bool _mindsRain;

        /// <summary>비가 올 때</summary>
        [SerializeField] HauntEntry _rain;

        /// <summary>이 몬스터가 든 조가 먼저 맡음 (없으면 null)</summary>
        public MonsterSO Lead => _lead;

        /// <summary>사는 자리에서 가장 멀리 나가는 거리 (m, 때를 다 봐서. 파티를 찾아가는 거리까지)</summary>
        public float Reach
        {
            get
            {
                // 지금까지 가장 먼 거리
                float reach = 0f;
                foreach (HauntEntry haunt in new[] { _day, _evening, _night, _dawn, _rain })
                    if (haunt != _rain || _mindsRain) reach = Mathf.Max(reach, haunt.Far > 0f ? haunt.Far + haunt.Radius : 0f, haunt.Visit);
                return reach;
            }
        }

        #region At - 그 때에 있을 곳과 하는 일
        /// <param name="part">때</param>
        /// <param name="isRaining">비가 오는지</param>
        public HauntEntry At(DayPart part, bool isRaining) => isRaining && _mindsRain ? _rain : part switch
        {
            DayPart.Evening => _evening,
            DayPart.Night => _night,
            DayPart.Dawn => _dawn,
            _ => _day,
        };
        #endregion
    }
}
