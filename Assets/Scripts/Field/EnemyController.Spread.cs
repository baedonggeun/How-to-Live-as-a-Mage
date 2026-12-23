using UnityEngine;

namespace Mage
{
    // 번짐에 사는 몬스터 (샐러맨더): 차원문 번짐 안에 들어온 사람만 알아채고 쫓음. 번짐 밖에서 때린 사람은 밖까지 쫓아가고, 놓치면 원래 집으로 돌아감. 번짐 밖에 있는 동안은 식어서 느림
    public sealed partial class EnemyController
    {
        /// <summary>차원문 번짐 안에서만 사는지</summary>
        [SerializeField] bool _livesInSpread;

        /// <summary>번짐 밖에서 맞아서 밖까지 쫓는 중인지 (놓치면 지움)</summary>
        bool _provoked;

        /// <summary>번짐 안에 들어온 사람만 노리는지</summary>
        bool OnlyInSpread => _livesInSpread && !_provoked;

        #region FeelSpread - 살필 차례마다: 번짐에 사는 몬스터가 번짐 밖에 있으면 식음
        void FeelSpread()
        {
            if (_livesInSpread && !_service.InSpread(transform.position)) _unit.ApplyStatus(FieldStatus.Chill, null);
        }
        #endregion
    }
}
