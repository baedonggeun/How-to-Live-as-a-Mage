#if UNITY_EDITOR
using System.Globalization;
using UnityEngine;

namespace Mage
{
    /// <summary>떨어진 금화 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 떨어진 금화 값 줄, 줍는 고블린과 하피 옆에 금화 놓기 (놓기는 자기 Place 경로, 몬스터는 받은 현장 규칙의 적 목록에서 고름)</summary>
    public sealed partial class FieldLootHandler
    {
        /// <summary>놓을 금화</summary>
        const int DebugGold = 100;

        /// <summary>고른 몬스터에서 금화까지 거리 (m, 마법사 반대쪽)</summary>
        const float DebugGoldGap = 6f;

        /// <summary>고르는 몬스터가 마법사에게서 알아채는 거리보다 더 떨어져 있어야 하는 여유 (m, 용병이 앞설 때)</summary>
        const float DebugPartyMargin = 6f;

        #region DebugStatus - 떨어진 금화와 자리 (없으면 없음)
        [DebugControl("숲", "떨어진 금화")]
        string DebugStatus => _data.Gold > 0
            ? string.Format(CultureInfo.InvariantCulture, "{0} · ({1:F0}, {2:F0})", _data.Gold, _data.Position.x, _data.Position.z)
            : "없음";
        #endregion

        #region DebugDropNearGoblin - 줍는 고블린 옆에 금화 100을 놓음
        [DebugControl("숲", "고블린 옆에 금화 100")]
        string DebugDropNearGoblin() => DebugDropNear("고블린", enemy => enemy.Monster.PicksUpItems);
        #endregion

        #region DebugDropNearHarpy - 떠 있는 하피 아래에 금화 100을 놓음
        [DebugControl("숲", "하피 옆에 금화 100")]
        string DebugDropNearHarpy() => DebugDropNear("하피", enemy => enemy.IsAloft && enemy.TryGetComponent(out HoardGimmick _));
        #endregion

        #region DebugDropAt - 그 자리에 금화 100을 놓음 (까마귀가 모이는 것을 볼 때. 숲 상태가 씀)
        /// <param name="at">놓을 자리</param>
        public void DebugDropAt(Vector3 at) => Place(FieldService.Sample(at), DebugGold);
        #endregion

        #region DebugDropNear - 보관 장소와 같은 층의 안 쫓고 빈손인 줍는 몬스터 중 마법사가 알아챌 거리 밖에서 가장 가까운 것의 6m 옆(마법사 반대쪽)에 금화 100을 놓음 (앞의 떨어진 금화는 사라짐)
        /// <param name="kind">줍는 몬스터 이름</param>
        /// <param name="isPicker">그 몬스터인지</param>
        string DebugDropNear(string kind, System.Func<EnemyController, bool> isPicker)
        {
            // 마법사 자리
            Vector3 from = _field.Player.transform.position;
            // 고른 몬스터와 마법사까지 평면 거리 제곱
            EnemyController best = null;
            float bestSq = float.MaxValue;
            foreach (EnemyController enemy in _field.DebugEnemies)
            {
                if (enemy == null || !enemy.Unit.IsAlive || !isPicker(enemy) || enemy.Target != null || enemy.CarriedGold > 0) continue;
                if (_field.StashPoint != null && !FieldService.SameLevel(enemy.transform.position, _field.StashPoint.position)) continue;
                // 마법사까지 평면 거리 제곱
                float sq = Vector3.ProjectOnPlane(enemy.transform.position - from, Vector3.up).sqrMagnitude;
                // 알아챌 거리 + 여유
                float far = enemy.Monster.AggroRange + DebugPartyMargin;
                if (sq <= far * far || sq >= bestSq) continue;
                best = enemy;
                bestSq = sq;
            }
            if (best == null) return string.Format(CultureInfo.InvariantCulture, "알맞은 {0} 없음 (모두 파티 가까이 있거나 쫓는 중·나르는 중)", kind);
            // 마법사 반대쪽 평면 방향
            Vector3 away = Vector3.ProjectOnPlane(best.transform.position - from, Vector3.up).normalized;
            Place(FieldService.Sample(FieldService.Below(best.transform.position + away * DebugGoldGap)), DebugGold);
            return string.Format(CultureInfo.InvariantCulture, "{0:F0}m 앞 {3} 옆에 금화 {1}. 그 거리에서 지켜봐 ({3} {2:F0}m 안으로 가면 금화 대신 파티를 쫓음)", Mathf.Sqrt(bestSq), DebugGold, best.Monster.AggroRange, kind);
        }
        #endregion
    }
}
#endif
