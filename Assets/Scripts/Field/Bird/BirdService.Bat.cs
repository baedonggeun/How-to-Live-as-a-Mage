using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    // 박쥐: 저녁에 동굴 어귀에서 하나씩 떼로 나와 그 앞 하늘을 돌고, 밤에는 넓게 날아다니다가, 새벽에 동굴로 돌아감. 수는 생태계가 셈
    public sealed partial class BirdService
    {
        /// <summary>저녁에 어귀 앞에 모여 도는 반지름 (m. 높이는 까마귀처럼 파티까지의 거리에 맞춤), 밤에 넓게 흩어져 도는 반지름과 높이 (m)</summary>
        const float DuskRadius = 16f;
        const float NightRadius = 140f;
        const float NightHeight = 22f;

        /// <summary>나는 속도 (m/s)</summary>
        const float BatSpeed = 10f;

        /// <summary>동굴 하나와 거기서 나온 박쥐</summary>
        sealed class Colony
        {
            /// <summary>동굴</summary>
            public RoostSpec Roost;

            /// <summary>나와 있는 박쥐</summary>
            public readonly List<BirdController> Bats = new();
        }

        /// <summary>박쥐가 사는 동굴</summary>
        readonly List<Colony> _colonies = new();

        /// <summary>저녁에 그 동굴에서 나올 박쥐 수를 묻는 함수 (박쥐 자리 id. 상태가 생태계에 이음)</summary>
        public Func<string, int> BatsAt { get; set; } = _ => 0;

        /// <summary>박쥐 하나가 맞아 떨어짐 (박쥐 자리 id)</summary>
        public event Action<string> BatDowned;

        #region SetRoosts - 박쥐가 사는 동굴을 받음 (들어올 때 한 번)
        /// <param name="roosts">동굴</param>
        public void SetRoosts(IEnumerable<RoostSpec> roosts)
        {
            _colonies.Clear();
            foreach (RoostSpec roost in roosts) _colonies.Add(new Colony { Roost = roost });
        }
        #endregion

        #region CheckBats - 동굴마다: 멀면 치움. 저녁이면 한 번에 하나씩 어귀에서 나오고, 밤이면 벌써 다 나와 있음. 낮에는 안 나옴 (나와 있던 것은 동굴로 돌아가는 중)
        /// <param name="arrived">파티가 막 들어왔거나 옮겨졌는지</param>
        void CheckBats(bool arrived)
        {
            // 박쥐 데이터, 나와 있을 때인지
            BirdSO bat = _view.Bat;
            bool isOut = _hour is DayPart.Evening or DayPart.Night;
            foreach (Colony colony in _colonies)
            {
                Vector3 mouth = colony.Roost.Mouth.position;
                float distance = HerdCalculator.FlatDistance(mouth, _party);
                if (IsFar(distance, bat.Sight) || (arrived && !isOut)) RemoveAll(colony.Bats);
                // 이 동굴에서 나와 있을 수, 한꺼번에 놓을지
                int count = isOut && distance <= bat.Sight + Margin ? BatsAt(colony.Roost.Id) : 0;
                bool flying = _hour == DayPart.Night;
                while (colony.Bats.Count < count)
                {
                    colony.Bats.Add(Spawn(bat, null, flying ? OverGround(BatPoint(colony, colony.Bats.Count, 0f)) : mouth));
                    if (!flying) break;
                }
                EnlargeFar(colony.Bats);
            }
        }
        #endregion

        #region FlyBats - 나와 있는 박쥐가 제자리를 돎. 새벽과 낮에는 어귀로 날아가서 들어감 (없어짐)
        /// <param name="dt">프레임 시간 (초)</param>
        void FlyBats(float dt)
        {
            // 동굴로 돌아가는 때인지
            bool homing = _hour is DayPart.Dawn or DayPart.Day;
            foreach (Colony colony in _colonies)
                for (int i = colony.Bats.Count - 1; i >= 0; i--)
                {
                    // 갈 자리, 곧 지나갈 자리
                    Vector3 mouth = colony.Roost.Mouth.position;
                    Vector3 goal = homing ? mouth : BatPoint(colony, i, 0f);
                    Vector3 ahead = homing ? mouth : BatPoint(colony, i, AheadSeconds);
                    if (!colony.Bats[i].Follow(goal, ahead, BatSpeed * FollowPace, dt) || !homing) continue;
                    Remove(colony.Bats[i]);
                    colony.Bats.RemoveAt(i);
                }
        }
        #endregion

        #region BatPoint - 동굴에서 나온 몇 번째 박쥐가 있을 자리 (어귀 앞 하늘. 저녁에는 모여서, 밤에는 넓게 흩어져서 돎)
        /// <param name="colony">동굴</param>
        /// <param name="index">몇 번째인지</param>
        /// <param name="later">몇 초 뒤의 자리인지 (지금이면 0)</param>
        Vector3 BatPoint(Colony colony, int index, float later)
        {
            // 어귀, 지금 도는 반지름과 높이 (저녁에는 파티가 다가올수록 낮음)
            Transform mouth = colony.Roost.Mouth;
            (float radius, float height) = _hour == DayPart.Night ? (NightRadius, NightHeight) : (DuskRadius, BirdCalculator.CircleHeight(HerdCalculator.FlatDistance(mouth.position, _party)));
            return mouth.position + mouth.forward * radius + Vector3.up * height + BirdCalculator.Orbit(index, _time + later, radius, BatSpeed);
        }
        #endregion

        #region LeaveBats - 맞은 박쥐를 그 동굴에서 빼고 알림 (박쥐가 아니면 아무 일 없음). 남은 박쥐는 그대로 낢
        /// <param name="bird">맞은 새</param>
        void LeaveBats(BirdController bird)
        {
            foreach (Colony colony in _colonies)
            {
                if (colony.Bats.Remove(bird)) BatDowned?.Invoke(colony.Roost.Id);
            }
        }
        #endregion
    }
}
