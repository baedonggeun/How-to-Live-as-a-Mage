using UnityEngine;

namespace Mage
{
    // 북의 효과가 남아 있는 표시: 북소리를 들은 동안 켜 두는 도형
    public sealed partial class EnemyController
    {
        /// <summary>북의 효과가 남은 동안 켜는 도형 (꺼 둔 자식. 북소리를 안 듣는 종은 비워 둠. 인스펙터에서만 연결)</summary>
        [SerializeField] GameObject _drumMark;

        #region ShowDrum - 북의 효과가 남아 있으면 표시를 켜고, 아니면 끔
        void ShowDrum()
        {
            if (_drumMark != null) _drumMark.SetActive(_unit.HearsDrum);
        }
        #endregion
    }
}
