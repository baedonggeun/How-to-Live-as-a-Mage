using UnityEngine;

namespace Mage
{
    // 밀려남: 홉고블린의 몽둥이나 물 주문에 맞으면 잠깐 미끄러짐
    public sealed partial class MercenaryController
    {
        /// <summary>더 밀려날 거리·방향 (월드)</summary>
        Vector3 _push;

        #region OnPushed - 몸이 밀림 (몸 알림): 미끄러질 거리를 더함
        /// <param name="offset">밀 거리·방향 (월드)</param>
        void OnPushed(Vector3 offset) => _push += offset;
        #endregion

        #region Slide - 남은 거리를 이번 프레임만큼 미끄러짐 (걸을 수 있는 땅 위로만. 바위·벽에 막히면 그 앞까지)
        /// <param name="dt">프레임 시간 (초)</param>
        void Slide(float dt)
        {
            if (_push == Vector3.zero) return;
            // 이번 프레임 뒤에 더 밀려날 거리
            Vector3 left = Vector3.MoveTowards(_push, Vector3.zero, FieldUnitController.PushSpeed * dt);
            if (_agent.isOnNavMesh) _agent.Move(_push - left);
            _push = left;
        }
        #endregion
    }
}
