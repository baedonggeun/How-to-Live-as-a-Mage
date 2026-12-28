using UnityEngine;
using UnityEngine.Localization;

namespace Mage
{
    /// <summary>새 한 가지 (갈매기·꿩·메추라기·학·까마귀·박쥐·작은 새). 하는 일은 다 같고 모습과 거리만 다름. 먼저 덤비는 독수리는 EagleSO</summary>
    [CreateAssetMenu(fileName = "Bird", menuName = "Mage/Bird")]
    public sealed class BirdSO : ScriptableObject
    {
        /// <summary>이름 (Monster 테이블 monster.{id}.name. 겨눌 때 보임)</summary>
        [SerializeField] LocalizedString _name;

        /// <summary>몸 프리팹</summary>
        [SerializeField] BirdController _prefab;

        /// <summary>눈에 보이는 거리 (m). 이보다 조금 먼 데서 미리 놓아서, 나타나는 순간이 안 보임</summary>
        [SerializeField, Min(1f)] float _sight = 60f;

        /// <summary>누가 이만큼 다가오면 날아감 (m). 0이면 다가와도 안 날아감</summary>
        [SerializeField, Min(0f)] float _startle;

        /// <summary>모여 있을 때 옆 새와 떨어진 거리 (m)</summary>
        [SerializeField, Min(0f)] float _spacing = 1f;

        /// <summary>이름</summary>
        public LocalizedString Name => _name;

        /// <summary>몸 프리팹</summary>
        public BirdController Prefab => _prefab;

        /// <summary>눈에 보이는 거리 (m)</summary>
        public float Sight => _sight;

        /// <summary>누가 이만큼 다가오면 날아감 (m). 0이면 다가와도 안 날아감</summary>
        public float Startle => _startle;

        /// <summary>모여 있을 때 옆 새와 떨어진 거리 (m)</summary>
        public float Spacing => _spacing;
    }
}
