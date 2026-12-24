#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Mage
{
    /// <summary>생태계 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 섬에 몇 마리가 어떻게 사는지 값 줄, 씨앗을 골라 새 섬으로 (두 씬 상태가 씀)</summary>
    public sealed partial class EcosystemService
    {
        /// <summary>새 섬을 뽑을 난수 씨앗</summary>
        [DebugControl("생태계", "새 섬 씨앗")]
        int DebugSeed { get; set; } = 1;

        #region DebugDay - 며칠째까지 셌는지
        [DebugControl("생태계", "센 날")]
        string DebugDay => string.Format(CultureInfo.InvariantCulture, "{0}일째 ({1})", _data.Day, _data.Rain ? "비" : "맑음");
        #endregion

        #region DebugGoblins - 고블린 동굴과 초소마다 수, 부족의 단계와 새 왕을 기다리는지
        [DebugControl("생태계", "고블린")]
        string DebugGoblins => string.Format(CultureInfo.InvariantCulture, "{0} / 초소 {1}{2}", DebugList(HerdKind.Goblin), DebugList(HerdKind.GoblinPost),
            _data.Of(HerdKind.Goblin).Exists(cave => cave.Kingless) ? string.Format(CultureInfo.InvariantCulture, " / 새 왕 {0:P0}", _data.KingProgress) : string.Empty);
        #endregion

        #region DebugOrcs - 오크 야영지마다 수와 단계
        [DebugControl("생태계", "오크")]
        string DebugOrcs => string.Format(CultureInfo.InvariantCulture, "모두 {0} ({1}) / {2}", Total(HerdKind.Orc), _data.OrcStage == ColonyStage ? "군락" : _data.OrcStage > 0 ? "부락" : "야영지", DebugList(HerdKind.Orc));
        #endregion

        #region DebugSlimes - 흩어진 슬라임과 늪에 모인 수, 퀸이 있는지
        [DebugControl("생태계", "슬라임")]
        string DebugSlimes => string.Format(CultureInfo.InvariantCulture, "흩어짐 {0} / 늪 {1}{2}", _data.Of(HerdKind.Slime).Sum(site => site.Count), Swamp.Count, Swamp.HasQueen ? " + 퀸" : string.Empty);
        #endregion

        #region DebugBeasts - 나머지 종의 수
        [DebugControl("생태계", "나머지")]
        string DebugBeasts => string.Join(" · ", new[]
        {
            (HerdKind.Rabbit, "토끼"), (HerdKind.Deer, "사슴"), (HerdKind.Goat, "산양"), (HerdKind.Boar, "멧돼지"), (HerdKind.Beaver, "비버"), (HerdKind.Wolf, "늑대"), (HerdKind.Leopard, "표범"), (HerdKind.Spider, "거미"),
            (HerdKind.Owlbear, "아울베어"), (HerdKind.Harpy, "하피"), (HerdKind.Wyvern, "와이번"), (HerdKind.Mutant, "변이 짐승"), (HerdKind.CrystalWorm, "웜"), (HerdKind.Salamander, "샐러맨더"), (HerdKind.Dryad, "드라이어드"), (HerdKind.Treant, "트렌트"),
        }.Select(kind => string.Format(CultureInfo.InvariantCulture, "{0} {1}", kind.Item2, Total(kind.Item1))));
        #endregion

        #region DebugShut - 고블린이나 오크가 땅을 차지해 달아난 자리
        [DebugControl("생태계", "차지당한 자리")]
        string DebugShut
        {
            get
            {
                // 차지당한 자리 id
                List<string> shut = Fleeing.SelectMany(kind => _data.Of(kind)).Where(site => site.Shut).Select(site => site.Id).ToList();
                return shut.Count == 0 ? "없음" : string.Join(", ", shut);
            }
        }
        #endregion

        #region DebugList - 자리마다 '자리 id 수' (빈자리는 뺌)
        /// <param name="kind">종</param>
        string DebugList(HerdKind kind)
        {
            // 누가 사는 자리만
            List<HabitatEntry> sites = _data.Of(kind).FindAll(site => site.Count > 0);
            return sites.Count == 0 ? "없음" : string.Join(", ", sites.Select(site => string.Format(CultureInfo.InvariantCulture, "{0} {1}", site.Id, site.Count)));
        }
        #endregion

        #region DebugRestart - 고른 씨앗으로 섬을 새로 뽑고 오늘까지 셈. 한 일 (디버그 패널, 상태가 부름)
        /// <param name="today">오늘이 며칠째인지</param>
        public string DebugRestart(int today)
        {
            Create(unchecked((uint)DebugSeed));
            CountTo(today);
            return string.Format(CultureInfo.InvariantCulture, "씨앗 {0}로 새 섬. {1}일째까지 셈", DebugSeed, _data.Day);
        }
        #endregion
    }
}
#endif
