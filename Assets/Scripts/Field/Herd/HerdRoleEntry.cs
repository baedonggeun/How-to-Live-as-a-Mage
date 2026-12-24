using System;
using UnityEngine;

namespace Mage
{
    /// <summary>무리를 이루는 몬스터 한 가지 (HerdSO 인스펙터 칸): 몇 마리마다 하나씩 섞이는지, 몇 m 앞에서 나타나는지</summary>
    [Serializable]
    public sealed class HerdRoleEntry
    {
        /// <summary>몬스터 데이터</summary>
        [SerializeField] MonsterSO _monster;

        /// <summary>몬스터 프리팹 (비우면 공용 적 프리팹)</summary>
        [SerializeField] EnemyController _prefab;

        /// <summary>몇 마리마다 하나인지 (0이면 남는 수를 다 채움. 무리마다 하나는 0이어야 함)</summary>
        [SerializeField, Min(0)] int _every;

        /// <summary>한 무리에 가장 많은 수 (0이면 한도 없음)</summary>
        [SerializeField, Min(0)] int _most;

        /// <summary>나타나는 거리 (m). 몸 높이의 220배쯤이라 그 거리에서는 4픽셀로 보여서 나타나는 순간이 안 보임 (나는 것은 하늘을 등져서 더 멈)</summary>
        [SerializeField, Min(1f)] float _sight = 200f;

        /// <summary>몬스터 데이터</summary>
        public MonsterSO Monster => _monster;

        /// <summary>몬스터 프리팹 (없으면 null)</summary>
        public EnemyController Prefab => _prefab;

        /// <summary>나타나는 거리 (m)</summary>
        public float Sight => _sight;

        /// <summary>남는 수를 다 채우는지</summary>
        public bool IsRest => _every == 0;

        #region CountIn - 그만큼 사는 무리에 이 몬스터가 몇 마리인지 (남는 수를 채우는 것이면 0)
        /// <param name="total">무리의 수</param>
        public int CountIn(int total) => IsRest ? 0 : _most > 0 ? Mathf.Min(_most, total / _every) : total / _every;
        #endregion
    }
}
