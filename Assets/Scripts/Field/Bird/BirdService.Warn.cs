using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Mage
{
    // 새 떼 예고: 몬스터가 파티를 찾아 가까이 오면 그쪽에서 새 떼가 날아오름. 밤에는 없고, 앉는 새가 없는 땅(골짜기·벼랑길·화산)에서도 없음
    public sealed partial class BirdService
    {
        /// <summary>오는 곳에서 이만큼 안에 앉아 있던 떼가 날아오름 (m). 그런 떼가 없으면 작은 새 떼</summary>
        const float WarnReach = 40f;

        /// <summary>나무와 풀숲에서 날아오르는 작은 새의 수, 숨어 있던 높이 (m)</summary>
        const int SmallCount = 12;
        const float SmallHeight = 2.5f;

        /// <summary>막 날아오르는 작은 새 (다시 씀)</summary>
        readonly List<BirdController> _startled = new();

        /// <summary>그 자리가 어느 땅인지 묻는 함수 (땅 번호. 상태가 땅 지도에 이음)</summary>
        public Func<Vector3, int> LandAt { get; set; } = _ => 0;

        #region Warn - 몬스터가 거기까지 옴: 가까이 앉아 있던 떼가 날아오르고, 없으면 나무와 풀숲에서 작은 새 떼가 날아오름
        /// <param name="at">몬스터가 있는 곳</param>
        public void Warn(Vector3 at)
        {
            if (_hour == DayPart.Night || !HasBirds(at)) return;
            // 가장 가까운 앉아 있는 떼 (없으면 null)
            Perch perch = null;
            float best = WarnReach;
            foreach (Perch next in _perches)
            {
                float distance = HerdCalculator.FlatDistance(next.Spot.transform.position, at);
                if (next.Birds.Count == 0 || distance > best) continue;
                perch = next;
                best = distance;
            }
            if (perch != null)
            {
                Flush(perch, at);
                return;
            }
            // 숨어 있던 데의 땅, 떼를 통째로 돌린 각도
            Vector3 ground = FieldService.GroundAt(at);
            float turn = Random.Range(0f, 360f);
            for (int i = 0; i < SmallCount; i++) _startled.Add(Spawn(_view.Small, null, ground + Vector3.up * SmallHeight + HerdCalculator.Spot(i, _view.Small.Spacing, turn)));
            Launch(_startled, at + (at - _party));
        }
        #endregion

        #region HasBirds - 새가 앉는 땅인지 (그 땅에 앉는 자리나 독수리 둥지가 하나라도 있음)
        /// <param name="at">볼 자리</param>
        bool HasBirds(Vector3 at)
        {
            // 볼 땅
            int land = LandAt(at);
            return _perches.Exists(perch => LandAt(perch.Spot.transform.position) == land) || _eagles.Exists(eagle => LandAt(eagle.Seat.position) == land);
        }
        #endregion
    }
}
