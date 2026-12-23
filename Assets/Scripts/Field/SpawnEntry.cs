using System;
using UnityEngine;

namespace Mage
{
    /// <summary>적 자리에 놓을 몬스터 한 가지와 수 (SpawnPointView 인스펙터 칸). 무리 하나에 여러 가지를 섞을 수 있음 (멧돼지 어른과 새끼)</summary>
    [Serializable]
    public sealed class SpawnEntry
    {
        /// <summary>놓을 몬스터</summary>
        [SerializeField] MonsterSO _monster;

        /// <summary>몬스터 프리팹 (비우면 놓는 캡슐이 받은 공용 적 프리팹)</summary>
        [SerializeField] EnemyController _prefab;

        /// <summary>놓을 수</summary>
        [SerializeField, Min(1)] int _count = 1;

        /// <summary>놓을 몬스터</summary>
        public MonsterSO Monster => _monster;

        /// <summary>몬스터 프리팹 (없으면 null)</summary>
        public EnemyController Prefab => _prefab;

        /// <summary>놓을 수</summary>
        public int Count => _count;
    }
}
