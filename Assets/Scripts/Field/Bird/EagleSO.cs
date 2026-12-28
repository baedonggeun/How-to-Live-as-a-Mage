using UnityEngine;

namespace Mage
{
    /// <summary>독수리 데이터: 몸은 다른 나는 몬스터와 같은 적 프리팹이고, 때마다 둥지에서 하는 일</summary>
    [CreateAssetMenu(fileName = "Eagle", menuName = "Mage/Eagle")]
    public sealed class EagleSO : ScriptableObject
    {
        /// <summary>몬스터 데이터</summary>
        [SerializeField] MonsterSO _monster;

        /// <summary>몸 프리팹</summary>
        [SerializeField] EnemyController _prefab;

        /// <summary>둥지에 앉은 것이 눈에 보이는 거리 (m). 이보다 조금 먼 데서 미리 놓음</summary>
        [SerializeField, Min(1f)] float _sight = 80f;

        /// <summary>둥지를 지킬 때 하는 일 (다가온 사람에게 덤빔)</summary>
        [SerializeField] HauntEntry _guard;

        /// <summary>비가 오거나 밤일 때 하는 일 (둥지에 가만히 있음)</summary>
        [SerializeField] HauntEntry _shelter;

        /// <summary>몬스터 데이터</summary>
        public MonsterSO Monster => _monster;

        /// <summary>몸 프리팹</summary>
        public EnemyController Prefab => _prefab;

        /// <summary>둥지에 앉은 것이 눈에 보이는 거리 (m)</summary>
        public float Sight => _sight;

        /// <summary>둥지를 지킬 때 하는 일</summary>
        public HauntEntry Guard => _guard;

        /// <summary>비가 오거나 밤일 때 하는 일</summary>
        public HauntEntry Shelter => _shelter;
    }
}
