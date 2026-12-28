using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Mage
{
    // 땅마다 앉는 새: 정해진 자리에 앉아 있다가 누가 다가오거나 맞으면 한꺼번에 날아감. 파티가 멀어지면 다시 앉고, 잡은 새는 사흘 뒤에 옴. 밤에는 없음
    public sealed partial class BirdService
    {
        /// <summary>잡은 새가 다시 오는 날 (일)</summary>
        const int CaughtDays = 3;

        /// <summary>앉을 땅을 찾는 거리 (m)</summary>
        const float SeatReach = 3f;

        /// <summary>앉는 자리 하나와 거기 앉은 새</summary>
        sealed class Perch
        {
            /// <summary>앉는 자리</summary>
            public BirdSpotView Spot;

            /// <summary>앉아 있는 새 (날아가면 빔)</summary>
            public readonly List<BirdController> Birds = new();

            /// <summary>놀라서 날아갔는지 (파티가 멀어지거나 밤이 지나면 꺼짐)</summary>
            public bool HasLeft;
        }

        /// <summary>앉는 자리</summary>
        readonly List<Perch> _perches = new();

        #region FindPerches - 씬의 앉는 자리를 모음 (어떤 새인지 빈 자리는 경고 후 건너뜀)
        void FindPerches()
        {
            foreach (BirdSpotView spot in _view.Spots)
            {
                if (spot != null && spot.Bird != null) _perches.Add(new Perch { Spot = spot });
                else Debug.LogWarning("[Field] 비었거나 어떤 새인지 없는 앉는 자리", spot);
            }
        }
        #endregion

        #region CheckPerches - 자리마다: 파티가 멀어지면 날아간 새가 돌아온 것으로 치고, 더 멀면 치움. 밤이 되면 날아감. 놓을 거리면 앉히고, 누가 다가왔으면 날아감
        /// <param name="arrived">파티가 막 들어왔거나 옮겨졌는지</param>
        void CheckPerches(bool arrived)
        {
            foreach (Perch perch in _perches)
            {
                // 새 데이터, 자리, 파티까지 거리
                BirdSO bird = perch.Spot.Bird;
                Vector3 at = perch.Spot.transform.position;
                float distance = HerdCalculator.FlatDistance(at, _party);
                if (distance > bird.Sight + Margin) perch.HasLeft = false;
                if (perch.Birds.Count == 0)
                {
                    if (!perch.HasLeft && _hour != DayPart.Night && CanPlace(distance, bird.Sight, arrived)) Seat(perch);
                    continue;
                }
                if (IsFar(distance, bird.Sight))
                {
                    RemoveAll(perch.Birds);
                    continue;
                }
                // 다가온 몸 (없으면 null)
                FieldUnitController threat = _field.NearestThreat(at, bird.Startle);
                if (threat != null) Flush(perch, threat.transform.position);
                else if (_hour == DayPart.Night) Flush(perch, at);
            }
        }
        #endregion

        #region Seat - 자리에 새를 앉힘 (사흘 안에 잡은 만큼은 뺌. 앉을 땅이 없으면 가운데 가까이)
        /// <param name="perch">앉는 자리</param>
        void Seat(Perch perch)
        {
            // 가운데, 떼를 통째로 돌린 각도, 앉을 수
            Vector3 center = perch.Spot.transform.position;
            float turn = Random.Range(0f, 360f);
            int count = perch.Spot.Count - CaughtAt(center);
            for (int i = 0; i < count; i++)
            {
                // 앉으려는 데, 거기서 가까운 걸을 수 있는 땅
                Vector3 wanted = center + HerdCalculator.Spot(i, perch.Spot.Bird.Spacing, turn);
                Vector3 ground = NavMesh.SamplePosition(wanted, out NavMeshHit hit, SeatReach, NavMesh.AllAreas) && HerdCalculator.Fits(center, wanted, hit.position) ? hit.position : center;
                perch.Birds.Add(Spawn(perch.Spot.Bird, perch.Spot, FieldService.Below(ground)));
            }
        }
        #endregion

        #region CaughtAt - 그 자리에서 사흘 안에 잡은 수 (사흘이 지난 것은 지움)
        /// <param name="at">앉는 자리</param>
        int CaughtAt(Vector3 at)
        {
            // 오늘, 그 자리에서 잡은 수
            int today = _today();
            int count = 0;
            for (int i = _data.Caught.Count - 1; i >= 0; i--)
            {
                if (today - _data.Caught[i].Day >= CaughtDays) _data.Caught.RemoveAt(i);
                else if (_data.Caught[i].At == at) count++;
            }
            return count;
        }
        #endregion

        #region Flush - 앉아 있던 떼가 놀라 날아감
        /// <param name="perch">앉는 자리</param>
        /// <param name="from">놀라게 한 것이 있는 곳</param>
        void Flush(Perch perch, Vector3 from)
        {
            perch.HasLeft = true;
            Launch(perch.Birds, from);
        }
        #endregion

        #region LeavePerch - 앉아 있다가 맞은 새를 그 떼에서 빼고, 남은 새는 파티 반대쪽으로 날아감 (앉은 새가 아니면 아무 일 없음)
        /// <param name="bird">맞은 새</param>
        void LeavePerch(BirdController bird)
        {
            foreach (Perch perch in _perches)
                if (perch.Birds.Remove(bird)) Flush(perch, _party);
        }
        #endregion
    }
}
