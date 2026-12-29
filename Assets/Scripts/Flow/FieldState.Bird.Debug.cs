#if UNITY_EDITOR
using System.Globalization;
using UnityEngine;

namespace Mage
{
    /// <summary>숲 상태의 새 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 땅마다 앉은 새·독수리 둥지 앞으로 가기, 까마귀가 모이는 세 가지 만들기, 박쥐 떼가 나오는 동굴로 가기 (새 떼 예고는 새 캡슐에 있음)</summary>
    public sealed partial class FieldState
    {
        /// <summary>앉은 새가 날아가는 거리보다 더 떨어져 설 거리 (m)</summary>
        const float DebugBirdGap = 15f;

        /// <summary>까마귀를 볼 시체와 금화를 놓을 거리 (m, 보는 쪽)</summary>
        const float DebugCrowGap = 60f;

        /// <summary>모험가를 묶은 거미굴을 볼 거리 (m. 까마귀가 다시 모이는 80m 밖)</summary>
        const float DebugTiedGap = 95f;

        /// <summary>박쥐가 나오는 동굴을 볼 거리 (m)</summary>
        const float DebugBatGap = 40f;

        /// <summary>시체가 남는 날 (누를 때마다 하루씩 더 지난 시체)</summary>
        const int DebugCorpseDays = 3;

        /// <summary>시체를 놓은 횟수</summary>
        int _debugCorpses;

        #region DebugMoveNextBird - 마법사·용병을 다음 땅의 가까운 앉은 새 앞으로 (누를 때마다 다음 땅. 날아가는 거리보다 15m 밖)
        [DebugControl("새", "다음 땅의 새 앞으로")]
        string DebugMoveNextBird()
        {
            if (DebugBusy) return "지금은 안 됨";
            // 다음 땅의 앉는 자리
            BirdSpotView spot = _birds.DebugNextSpot();
            return spot == null ? "앉는 자리 없음" : DebugMoveNear(spot.transform.position, spot.transform.forward,
                string.Format(CultureInfo.InvariantCulture, "{0}의 {1} {2}마리 앞으로 ({3:F0}m 안으로 가면 날아감. 밤에는 없음)", _land.DebugNameAt(spot.transform.position), spot.Bird.Name.GetLocalizedString(), spot.Count, spot.Bird.Startle),
                spot.Bird.Startle + DebugBirdGap);
        }
        #endregion

        #region DebugMoveNextNest - 마법사·용병을 다음 독수리 둥지 50m 앞으로 (누를 때마다 다음 둥지)
        [DebugControl("새", "다음 독수리 둥지 앞으로")]
        string DebugMoveNextNest()
        {
            if (DebugBusy) return "지금은 안 됨";
            // 다음 둥지
            EagleNestView nest = _birds.DebugNextNest();
            return nest == null ? "둥지 없음" : DebugMoveNear(nest.transform.position, nest.transform.forward, "독수리 둥지 50m 앞으로 (30m 안으로 가면 덤빔. 비가 오거나 밤이면 안 덤빔)");
        }
        #endregion

        #region DebugCrowsOverCorpse - 보는 쪽 60m에 사슴 시체를 놓음 (누를 때마다 하루씩 더 지난 것: 까마귀 셋, 여섯, 아홉)
        [DebugControl("새", "까마귀: 앞에 시체 놓기")]
        string DebugCrowsOverCorpse()
        {
            if (DebugBusy) return "지금은 안 됨";
            // 쓰러진 지 지난 날
            int days = _debugCorpses++ % DebugCorpseDays;
            _herds.DebugLayCorpse(DebugAhead(), days);
            return string.Format(CultureInfo.InvariantCulture, "60m 앞에 {0}일째 사슴 시체 (까마귀 {1}마리. 가까운 까마귀와 40m 안이면 한 떼로 모임)", days + 1, BirdCalculator.Crows(1f, days));
        }
        #endregion

        #region DebugCrowsOverGold - 보는 쪽 60m에 마법사가 떨어뜨린 것처럼 금화를 놓음
        [DebugControl("새", "까마귀: 앞에 떨어진 물건 놓기")]
        string DebugCrowsOverGold()
        {
            if (DebugBusy) return "지금은 안 됨";
            _loot.DebugDropAt(DebugAhead());
            return "60m 앞에 떨어진 금화 (주우면 까마귀가 떠남)";
        }
        #endregion

        #region DebugCrowsOverDen - 모험가 하나를 가까운 거미굴에 묶고 마법사를 그 굴이 보이는 95m 밖으로
        [DebugControl("새", "까마귀: 모험가를 묶고 거미굴 앞으로")]
        string DebugCrowsOverDen()
        {
            if (DebugBusy) return "지금은 안 됨";
            // 묶을 굴
            DenView den = _service.NearestDen(_view.Player.transform.position);
            string tied = _party.DebugTieOne();
            return den == null || !_party.HasTied(den) ? tied : tied + " → " + DebugMoveNear(den.transform.position, den.Mouth.position - den.transform.position, "그 굴이 보이는 95m 밖으로", DebugTiedGap);
        }
        #endregion

        #region DebugMoveNextRoost - 저녁으로 바꾸고 마법사·용병을 박쥐가 사는 다음 동굴 40m 앞으로 (누를 때마다 다음 동굴)
        [DebugControl("새", "저녁 박쥐 떼가 나오는 동굴 앞으로")]
        string DebugMoveNextRoost()
        {
            if (DebugBusy) return "지금은 안 됨";
            // 다음 동굴 (없으면 null)
            RoostSpec? roost = _birds.DebugNextRoost();
            if (roost == null) return "박쥐가 사는 동굴 없음";
            _view.Clock.DebugGoTo(DayPart.Evening);
            return DebugMoveNear(roost.Value.Mouth.position, roost.Value.Mouth.forward, string.Format(CultureInfo.InvariantCulture, "박쥐 {0}마리가 사는 동굴 40m 앞으로 (저녁이라 하나씩 나옴. 고개를 들면 보임)", _ecosystem.BatsAt(roost.Value.Id)), DebugBatGap);
        }
        #endregion

        #region DebugAhead - 마법사가 보는 쪽 60m의 땅
        Vector3 DebugAhead() => FieldService.GroundAt(_view.Player.transform.position + _view.Player.transform.forward * DebugCrowGap);
        #endregion
    }
}
#endif
