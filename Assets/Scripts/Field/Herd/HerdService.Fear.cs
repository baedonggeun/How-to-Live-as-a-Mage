using UnityEngine;

namespace Mage
{
    // 겁 (0.25초마다): 놓여 있는 조가 겁내는 종을 알아채는 거리 안에서 보면 다 같이 달아남. 고블린처럼 많이 모이면 안 겁내는 종도 있음
    public sealed partial class HerdService
    {
        #region CheckFears - 겁내는 종이 있는 조마다, 그 종이 가까이 왔는지 봄
        void CheckFears()
        {
            foreach (Herd herd in _herds)
            {
                if (herd.Data.Fears.Count == 0 || herd.Placed == 0 || IsBrave(herd)) continue;
                foreach (Herd other in _herds)
                {
                    if (!herd.Data.IsAfraidOf(other.Data.Kind)) continue;
                    foreach (Squad threat in other.Squads)
                        foreach (Squad squad in herd.Squads) ScareBy(squad, threat);
                }
            }
        }
        #endregion

        #region IsBrave - 많이 모여서 겁내던 종도 안 겁내는 무리인지 (사는 수로 봄)
        /// <param name="herd">무리</param>
        static bool IsBrave(Herd herd) => herd.Data.BraveSize > 0 && herd.Left >= herd.Data.BraveSize;
        #endregion

        #region ScareBy - 저쪽 조의 하나가 이 조의 하나가 알아채는 거리 안에 있으면 이 조가 다 겁먹음 (벌써 겁먹었으면 아무 일 없음)
        /// <param name="squad">겁먹을 조</param>
        /// <param name="threat">무서운 조</param>
        static void ScareBy(Squad squad, Squad threat)
        {
            foreach (EnemyController body in squad.Alive.Keys)
            {
                if (body == null) continue;
                if (body.Threat != null) return;
                foreach (EnemyController other in threat.Alive.Keys)
                {
                    if (other == null || body.DistanceTo(other.transform.position) > body.Monster.AggroRange) continue;
                    body.Frighten(other, true);
                    Scare(squad, other);
                    return;
                }
            }
        }
        #endregion

        #region Scare - 조가 다 그 몬스터를 겁냄
        /// <param name="squad">겁먹을 조</param>
        /// <param name="threat">무서운 몬스터 (없으면 아무 일 없음)</param>
        static void Scare(Squad squad, EnemyController threat)
        {
            if (threat == null) return;
            foreach (EnemyController body in squad.Alive.Keys)
                if (body != null) body.Frighten(threat, false);
        }
        #endregion
    }
}
