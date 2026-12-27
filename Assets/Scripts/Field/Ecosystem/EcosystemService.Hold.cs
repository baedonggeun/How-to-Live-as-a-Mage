using System;
using System.Collections.Generic;

namespace Mage
{
    // 지키는 자리: 파티 눈앞에 나와 있는 무리는 날이 바뀌어도 그대로이고, 받은 의뢰가 잡으라는 무리는 저절로 줄지 않음 (안 잡았는데 의뢰가 끝나지 않게)
    public sealed partial class EcosystemService
    {
        /// <summary>그 자리의 무리가 파티 눈앞에 나와 있는지 묻는 함수 (현장 상태가 이음)</summary>
        public Func<string, bool> IsOut { get; set; } = _ => false;

        /// <summary>받은 의뢰가 잡으라는 자리인지 묻는 함수 (상태가 이음)</summary>
        public Func<string, bool> IsWanted { get; set; } = _ => false;

        #region PassDay - 하루를 셈. 지키는 자리는 세기 전의 모습으로 되돌림 (나와 있는 자리는 늘, 의뢰 자리는 줄었을 때만. 얼마나 먹었는지는 센 대로 이어 감: 눈앞에서 사냥한 무리도 하루가 지나면 다시 배고파짐). 지키는 자리가 없으면 모형과 똑같음
        void PassDay()
        {
            // 지키는 자리의 세기 전 모습
            var before = new List<HabitatEntry>();
            foreach (HabitatEntry site in _byId.Values)
                if (IsOut(site.Id) || IsWanted(site.Id)) before.Add(site.Copy());
            Step();
            foreach (HabitatEntry old in before)
            {
                HabitatEntry now = _byId[old.Id];
                if (!IsOut(old.Id) && now.Count >= old.Count) continue;
                // 그 종이 사는 자리
                List<HabitatEntry> sites = _data.Of(old.Kind);
                old.Debt = now.Debt;
                sites[sites.IndexOf(now)] = old;
                _byId[old.Id] = old;
            }
        }
        #endregion
    }
}
