using System;
using UnityEngine;

namespace Mage
{
    /// <summary>무리를 이루는 몬스터 한 가지 (HerdSO 인스펙터 칸): 몇 마리마다 하나씩 섞이는지, 어느 단계부터 나오는지, 몇 m 앞에서 나타나는지</summary>
    [Serializable]
    public sealed class HerdRoleEntry
    {
        /// <summary>몬스터 데이터</summary>
        [SerializeField] MonsterSO _monster;

        /// <summary>몬스터 프리팹 (비우면 공용 적 프리팹)</summary>
        [SerializeField] EnemyController _prefab;

        /// <summary>우두머리인지 (족장·퀸. 무리에서 맨 앞에 적음). 우두머리가 있는 무리에 하나만 나오고 첫 조의 가운데에 섬. 켜면 아래 셋은 안 씀</summary>
        [SerializeField] bool _isLeader;

        /// <summary>몇 마리마다 하나인지 (0이면 남는 수를 다 채움. 우두머리 말고 무리마다 하나는 0이어야 함)</summary>
        [SerializeField, Min(0)] int _every;

        /// <summary>한 무리에 가장 많은 수 (0이면 한도 없음)</summary>
        [SerializeField, Min(0)] int _most;

        /// <summary>무리가 이 단계부터 나옴 (0이면 처음부터)</summary>
        [SerializeField, Min(0)] int _fromStage;

        /// <summary>나타나는 거리 (m). 몸 높이의 220배쯤이라 그 거리에서는 4픽셀로 보여서 나타나는 순간이 안 보임 (나는 것은 하늘을 등져서 더 멈)</summary>
        [SerializeField, Min(1f)] float _sight = 200f;

        /// <summary>몬스터 데이터</summary>
        public MonsterSO Monster => _monster;

        /// <summary>몬스터 프리팹 (없으면 null)</summary>
        public EnemyController Prefab => _prefab;

        /// <summary>나타나는 거리 (m)</summary>
        public float Sight => _sight;

        /// <summary>우두머리인지</summary>
        public bool IsLeader => _isLeader;

        /// <summary>남는 수를 다 채우는지</summary>
        public bool IsRest => !_isLeader && _every == 0;

        #region CountIn - 그 무리에 이 몬스터가 몇 마리인지 (남는 수를 채우는 것이면 0)
        /// <param name="habitat">무리의 지금 모습</param>
        public int CountIn(HabitatSpec habitat)
        {
            if (_isLeader) return habitat.HasLeader ? 1 : 0;
            if (IsRest || habitat.Stage < _fromStage) return 0;
            return _most > 0 ? Mathf.Min(_most, habitat.Count / _every) : habitat.Count / _every;
        }
        #endregion
    }
}
