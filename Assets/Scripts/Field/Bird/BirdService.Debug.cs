#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Mage
{
    /// <summary>섬의 새 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 나와 있는 새와 박쥐 값 줄, 새 떼 예고, 잡은 기록 지우기, 차례로 가 볼 앉는 자리와 둥지와 박쥐 동굴 (숲 상태가 씀)</summary>
    public sealed partial class BirdService
    {
        /// <summary>예고할 때 몬스터가 있는 것으로 칠 거리 (m, 보는 쪽)</summary>
        const float DebugWarnGap = 70f;

        /// <summary>마지막으로 가 본 땅, 둥지, 동굴 번호</summary>
        int _debugLand = -1;
        int _debugNest = -1;
        int _debugRoost = -1;

        #region DebugStatus - 나와 있는 새: 앉은 떼와 마리, 독수리, 까마귀 떼마다 수, 박쥐, 날아가는 중, 떨어진 고기, 사흘 안에 잡은 수
        [DebugControl("새", "나와 있는 새")]
        string DebugStatus => string.Format(CultureInfo.InvariantCulture, "앉은 새 {0}떼 {1} · 독수리 {2} · 까마귀 {3}떼 ({4}) · 박쥐 {5} · 날아가는 중 {6} · 고기 {7} · 잡은 것 {8}",
            _perches.Count(perch => perch.Birds.Count > 0), _perches.Sum(perch => perch.Birds.Count), _eagles.Count(eagle => eagle.Body != null),
            _crows.Count, string.Join(" ", _crows.Select(flock => flock.Birds.Count)), _colonies.Sum(colony => colony.Bats.Count), _leaving.Count, _meat.Count, _data.Caught.Count);
        #endregion

        #region DebugNearest - 가장 가까운 앉는 자리: 어떤 새, 앉은 수 / 앉는 수, 거리, 날아가서 비었는지
        [DebugControl("새", "가까운 앉는 자리")]
        string DebugNearest
        {
            get
            {
                // 가장 가까운 자리
                Perch perch = _perches.OrderBy(next => HerdCalculator.FlatDistance(next.Spot.transform.position, _party)).FirstOrDefault();
                return perch == null ? "-" : string.Format(CultureInfo.InvariantCulture, "{0} {1}/{2} · {3:F0}m{4}",
                    perch.Spot.Bird.name, perch.Birds.Count, perch.Spot.Count, HerdCalculator.FlatDistance(perch.Spot.transform.position, _party), perch.HasLeft ? " · 날아감 (멀어졌다 오면 다시 앉음)" : string.Empty);
            }
        }
        #endregion

        #region DebugBats - 나와 있는 박쥐 수와, 사는 동굴에서 떨어진 거리 (가장 가까운 것 ~ 가장 먼 것. 밤에는 어두워서 눈으로 안 보임)
        [DebugControl("새", "나와 있는 박쥐")]
        string DebugBats
        {
            get
            {
                // 박쥐마다 동굴 어귀까지 (m)
                float[] gaps = _colonies.SelectMany(colony => colony.Bats.Select(bat => HerdCalculator.FlatDistance(bat.transform.position, colony.Roost.Mouth.position))).ToArray();
                return gaps.Length == 0 ? "없음" : string.Format(CultureInfo.InvariantCulture, "{0}마리 · 동굴에서 {1:F0}~{2:F0}m", gaps.Length, gaps.Min(), gaps.Max());
            }
        }
        #endregion

        #region DebugWarn - 보는 쪽 70m에 찾아오는 몬스터가 온 것으로 쳐서 새 떼를 날림
        [DebugControl("새", "새 떼 예고 띄우기 (보는 쪽 70m)")]
        string DebugWarn()
        {
            Vector3 at = _party + _field.Player.transform.forward * DebugWarnGap;
            if (_hour == DayPart.Night) return "밤에는 안 날아오름";
            if (!HasBirds(at)) return "새가 없는 땅(골짜기·벼랑길·화산)이라 안 날아오름";
            Warn(at);
            return "보는 쪽 70m에서 새 떼가 날아오름";
        }
        #endregion

        #region DebugForget - 잡은 새 기록을 지우고 (사흘이 지난 것처럼) 둘레의 새와 독수리를 바로 다시 앉힘. 누가 곁에 서 있는 자리는 비워 두고, 멀어졌다 오면 앉아 있음
        [DebugControl("새", "잡은 새 다시 오게")]
        public string DebugForget()
        {
            // 지운 수
            int count = _data.Caught.Count;
            _data.Caught.Clear();
            foreach (Perch perch in _perches)
            {
                RemoveAll(perch.Birds);
                perch.HasLeft = _field.NearestThreat(perch.Spot.transform.position, perch.Spot.Bird.Startle) != null;
            }
            CheckPerches(true);
            CheckEagles(true);
            return string.Format(CultureInfo.InvariantCulture, "잡은 기록 {0}개를 지우고 다시 앉힘 (바로 옆자리는 100m 멀어졌다 오면 앉아 있음)", count);
        }
        #endregion

        #region DebugNextSpot - 누를 때마다 다음 땅에서 파티와 가장 가까운 앉는 자리 (없으면 null)
        public BirdSpotView DebugNextSpot()
        {
            // 땅과 새마다의 자리 (씬에 놓인 차례)
            IGrouping<(int, BirdSO), BirdSpotView>[] lands = _perches.Select(perch => perch.Spot).GroupBy(spot => (LandAt(spot.transform.position), spot.Bird)).ToArray();
            if (lands.Length == 0) return null;
            _debugLand = (_debugLand + 1) % lands.Length;
            return lands[_debugLand].OrderBy(spot => HerdCalculator.FlatDistance(spot.transform.position, _party)).First();
        }
        #endregion

        #region DebugNextNest - 누를 때마다 다음 독수리 둥지 (없으면 null)
        public EagleNestView DebugNextNest()
        {
            if (_view.Nests.Count == 0) return null;
            _debugNest = (_debugNest + 1) % _view.Nests.Count;
            return _view.Nests[_debugNest];
        }
        #endregion

        #region DebugNextRoost - 누를 때마다 박쥐가 사는 다음 동굴 (없으면 null)
        public RoostSpec? DebugNextRoost()
        {
            // 박쥐가 사는 동굴
            List<Colony> lived = _colonies.FindAll(colony => BatsAt(colony.Roost.Id) > 0);
            if (lived.Count == 0) return null;
            _debugRoost = (_debugRoost + 1) % lived.Count;
            return lived[_debugRoost].Roost;
        }
        #endregion
    }
}
#endif
