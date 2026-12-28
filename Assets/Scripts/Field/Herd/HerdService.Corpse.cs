using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage
{
    // 시체: 쓰러진 곳에 며칠 누워 있음. 무리처럼 가까이 가면 놓고 멀어지면 치움
    public sealed partial class HerdService
    {
        /// <summary>시체가 남는 날 (일, 임시. 생태계에서 짐승이 시체를 먹을 수 있는 날과 같음)</summary>
        const int CorpseDays = 3;

        /// <summary>현장에 놓인 시체 (기록 → 몸)</summary>
        readonly Dictionary<CorpseEntry, EnemyController> _bodies = new();

        /// <summary>쓰러뜨렸거나 안 보는 데서 잡힌 것의 시체 (쓰러진 차례)</summary>
        public IReadOnlyList<CorpseEntry> Corpses => _data.Corpses;

        #region LayCorpses - 안 보는 데서 잡힌 것 가운데 아직 안 받은 날 것을 시체로 적음 (들어올 때, 하루가 지났을 때). 파티 눈앞이면 갑자기 생기니 안 적음. 섬에 안 나타나는 종(박쥐)도 안 적음
        /// <param name="kills">잡힌 것: 살던 자리 id, 거기서 떨어진 거리(m), 쓰러진 날</param>
        public void LayCorpses(IEnumerable<(string Id, Vector3 Offset, int Day)> kills)
        {
            if (kills == null) throw new System.ArgumentNullException(nameof(kills));
            // 어느 날 것까지 받는지
            int latest = _data.CorpseDay;
            foreach ((string id, Vector3 offset, int day) in kills)
            {
                if (day <= _data.CorpseDay || !_byId.TryGetValue(id, out Herd herd)) continue;
                latest = Mathf.Max(latest, day);
                // 그 무리의 보통 몬스터, 누울 자리
                HerdRoleEntry role = FindRest(herd.Data);
                Vector3 center = herd.Point.transform.position;
                Vector3 at = SampleNear(center, offset, center);
                if (role != null && HerdCalculator.FlatDistance(at, _party) > role.Sight) _data.Corpses.Add(new CorpseEntry(role, day, at));
            }
            _data.CorpseDay = latest;
        }
        #endregion

        #region FindRest - 무리에서 남는 수를 채우는 보통 몬스터 (없으면 null)
        /// <param name="data">무리 데이터</param>
        static HerdRoleEntry FindRest(HerdSO data)
        {
            foreach (HerdRoleEntry role in data.Roles)
                if (role.IsRest) return role;
            return null;
        }
        #endregion

        #region KeepCorpse - 쓰러진 몬스터를 시체로 적음. 사냥하는 때면 시체를 먹는 짐승이 그리로 갈지 다시 정함
        /// <param name="enemy">쓰러진 몬스터</param>
        /// <param name="role">무엇으로 나왔는지</param>
        void KeepCorpse(EnemyController enemy, HerdRoleEntry role)
        {
            var corpse = new CorpseEntry(role, _today(), enemy.transform.position);
            _data.Corpses.Add(corpse);
            _bodies[corpse] = enemy;
            foreach (Herd herd in _herds)
                foreach (Squad squad in herd.Squads)
                    if (herd.Data.Scavenges && squad.Haunt != null && squad.Haunt.Has(HauntHabit.Hunts)) squad.IsDue = true;
        }
        #endregion

        #region FindCorpse - 그 몬스터가 쓰러져 남긴 시체 기록
        /// <param name="body">쓰러진 몬스터</param>
        CorpseEntry FindCorpse(EnemyController body)
        {
            foreach (KeyValuePair<CorpseEntry, EnemyController> pair in _bodies)
                if (pair.Value == body) return pair.Key;
            return null;
        }
        #endregion

        #region CheckCorpses - 멀어진 시체를 치우고, 날이 지난 시체는 안 보일 때 없앰
        void CheckCorpses()
        {
            for (int i = _data.Corpses.Count - 1; i >= 0; i--)
            {
                CorpseEntry corpse = _data.Corpses[i];
                if (_bodies.TryGetValue(corpse, out EnemyController body))
                {
                    if (body != null) corpse.At = body.transform.position;
                    if (HerdCalculator.FlatDistance(corpse.At, _party) <= corpse.Role.Sight * HideRatio) continue;
                    Remove(body);
                    _bodies.Remove(corpse);
                }
                if (IsGone(corpse)) _data.Corpses.RemoveAt(i);
            }
        }
        #endregion

        #region PlaceCorpse - 가까이 온 시체를 하나 놓음. 더 없으면 false
        bool PlaceCorpse()
        {
            foreach (CorpseEntry corpse in _data.Corpses)
            {
                if (_bodies.ContainsKey(corpse) || IsGone(corpse) || HerdCalculator.FlatDistance(corpse.At, _party) > corpse.Role.Sight) continue;
                // 놓은 시체 (하늘에서 쓰러진 것은 바로 아래 땅에)
                EnemyController body = Object.Instantiate(corpse.Role.Prefab != null ? corpse.Role.Prefab : _prefab, FieldService.Sample(FieldService.Below(corpse.At)), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                body.InitCorpse(corpse.Role.Monster, string.Empty, 0);
                _bodies[corpse] = body;
                CorpseSpawned?.Invoke(body);
                return true;
            }
            return false;
        }
        #endregion

        #region IsGone - 날이 지나 없어질 시체인지
        /// <param name="corpse">시체</param>
        bool IsGone(CorpseEntry corpse) => _today() - corpse.Day >= CorpseDays;
        #endregion
    }
}
