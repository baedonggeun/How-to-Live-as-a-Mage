using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Mage
{
    // 까마귀: 시체, 마법사가 떨어뜨린 물건, 모험가가 묶인 거미굴 위를 맴돎. 다가가면 흩어지고, 파티가 멀어지면 다시 모임. 밑에 있던 것이 없어지면 떠남. 밤에는 없음
    public sealed partial class BirdService
    {
        /// <summary>이만큼 가까운 데 있는 것끼리는 한 떼가 맴돎 (m)</summary>
        const float CrowMerge = 40f;

        /// <summary>흩어진 까마귀는 파티가 이보다 멀어지면 다시 모임 (m, 임시)</summary>
        const float CrowGather = 80f;

        /// <summary>맴도는 반지름 (m), 나는 속도 (m/s)</summary>
        const float CrowRadius = 16f;
        const float CrowSpeed = 9f;

        /// <summary>파티가 보는 데서 모일 때 날아오기 시작하는 거리 (m)</summary>
        const float CrowComing = 150f;

        /// <summary>한 곳을 맴도는 까마귀 떼</summary>
        sealed class CrowFlock
        {
            /// <summary>맴도는 곳 (땅), 모이는 수 (밑에 아무것도 없으면 0)</summary>
            public Vector3 At;
            public int Crows;

            /// <summary>파티가 잡은 수 (다시 안 채움)</summary>
            public int Lost;

            /// <summary>놀라 흩어졌는지 (파티가 멀어질 때까지 안 모임)</summary>
            public bool IsScattered;

            /// <summary>떠 있는 까마귀</summary>
            public readonly List<BirdController> Birds = new();
        }

        /// <summary>까마귀 떼</summary>
        readonly List<CrowFlock> _crows = new();

        /// <summary>까마귀가 모일 곳 (다시 씀)</summary>
        readonly List<CarrionSpec> _carrion = new();

        /// <summary>까마귀가 모일 곳을 채우는 함수 (상태가 시체와 떨어진 물건과 묶인 모험가를 이음)</summary>
        public Action<List<CarrionSpec>> FindCarrion { get; set; } = _ => { };

        #region CheckCrows - 모일 곳을 다시 보고, 떼마다: 멀면 치움. 떠 있을 수보다 많으면 떠나고 (밑에 아무것도 없음, 밤, 파티가 다가옴), 모자라면 모임
        /// <param name="arrived">파티가 막 들어왔거나 옮겨졌는지</param>
        void CheckCrows(bool arrived)
        {
            MatchCrows();
            // 까마귀 데이터
            BirdSO crow = _view.Crow;
            for (int i = _crows.Count - 1; i >= 0; i--)
            {
                CrowFlock flock = _crows[i];
                float distance = HerdCalculator.FlatDistance(flock.At, _party);
                if (IsFar(distance, crow.Sight)) RemoveAll(flock.Birds);
                if (distance <= crow.Startle) flock.IsScattered = true;
                else if (distance > CrowGather) flock.IsScattered = false;
                // 지금 떠 있을 수, 놓는 순간이 안 보이는지 (아니면 먼 데서 날아옴)
                int count = flock.IsScattered || _hour == DayPart.Night ? 0 : Mathf.Max(0, flock.Crows - flock.Lost);
                bool hidden = arrived || distance > crow.Sight;
                Scatter(flock, count);
                while (flock.Birds.Count < count && distance <= crow.Sight + Margin) flock.Birds.Add(Gather(flock, hidden));
                EnlargeFar(flock.Birds);
                if (flock.Crows == 0) _crows.RemoveAt(i);
            }
        }
        #endregion

        #region Scatter - 떼에서 그 수만 남기고 나머지는 파티 반대쪽으로 날아감 (넘치지 않으면 아무 일 없음)
        /// <param name="flock">떼</param>
        /// <param name="kept">남길 수</param>
        void Scatter(CrowFlock flock, int kept)
        {
            if (flock.Birds.Count <= kept) return;
            // 떠나는 까마귀
            List<BirdController> leaving = flock.Birds.GetRange(kept, flock.Birds.Count - kept);
            flock.Birds.RemoveRange(kept, leaving.Count);
            Launch(leaving, _party);
        }
        #endregion

        #region MatchCrows - 모일 곳마다 가까운 떼를 찾아 맡기고, 없으면 새 떼를 둠. 한 떼가 여럿을 맡으면 가장 많이 모일 것 위로 감
        void MatchCrows()
        {
            _carrion.Clear();
            FindCarrion(_carrion);
            foreach (CrowFlock flock in _crows) flock.Crows = 0;
            foreach (CarrionSpec carrion in _carrion)
            {
                if (carrion.Crows == 0) continue;
                // 이 자리를 맡을 가장 가까운 떼 (없으면 null)
                CrowFlock flock = null;
                float best = CrowMerge;
                foreach (CrowFlock next in _crows)
                {
                    float gap = HerdCalculator.FlatDistance(next.At, carrion.At);
                    if (gap > best) continue;
                    flock = next;
                    best = gap;
                }
                if (flock == null) _crows.Add(flock = new CrowFlock());
                if (carrion.Crows <= flock.Crows) continue;
                flock.At = carrion.At;
                flock.Crows = carrion.Crows;
            }
        }
        #endregion

        #region Gather - 까마귀 한 마리가 떼에 모임: 안 보일 때면 맴돌던 자리에 바로, 보이면 먼 하늘에서 내려옴 (높은 데서 와서 사이의 벼랑을 넘음)
        /// <param name="flock">떼</param>
        /// <param name="hidden">놓는 순간이 안 보이는지</param>
        BirdController Gather(CrowFlock flock, bool hidden)
        {
            // 떼에서 본 먼 하늘
            Vector3 sky = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * CrowComing + Vector3.up * BirdCalculator.HighCircle;
            return Spawn(_view.Crow, null, hidden ? CrowPoint(flock, flock.Birds.Count, 0f) : OverGround(flock.At + sky));
        }
        #endregion

        #region CircleCrows - 떠 있는 까마귀가 밑에 있는 것 위를 맴돎
        /// <param name="dt">프레임 시간 (초)</param>
        void CircleCrows(float dt)
        {
            foreach (CrowFlock flock in _crows)
                for (int i = 0; i < flock.Birds.Count; i++) flock.Birds[i].Follow(CrowPoint(flock, i, 0f), CrowPoint(flock, i, AheadSeconds), CrowSpeed * FollowPace, dt);
        }
        #endregion

        #region CrowPoint - 떼의 몇 번째 까마귀가 있을 자리 (파티가 다가올수록 낮음)
        /// <param name="flock">떼</param>
        /// <param name="index">몇 번째인지</param>
        /// <param name="later">몇 초 뒤의 자리인지 (지금이면 0)</param>
        Vector3 CrowPoint(CrowFlock flock, int index, float later) =>
            flock.At + Vector3.up * BirdCalculator.CircleHeight(HerdCalculator.FlatDistance(flock.At, _party)) + BirdCalculator.Orbit(index, _time + later, CrowRadius, CrowSpeed);
        #endregion

        #region LeaveCrows - 맞은 까마귀를 그 떼에서 빼고, 남은 까마귀는 흩어짐 (까마귀가 아니면 아무 일 없음)
        /// <param name="bird">맞은 새</param>
        void LeaveCrows(BirdController bird)
        {
            foreach (CrowFlock flock in _crows)
            {
                if (!flock.Birds.Remove(bird)) continue;
                flock.Lost++;
                flock.IsScattered = true;
                Scatter(flock, 0);
            }
        }
        #endregion
    }
}
