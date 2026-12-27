using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Mage.Tests
{
    // 찾아오는 무리: 평지 가운데에 파티가 서 있고 둘레에 무리를 놓고 봄. 시험에서는 몸이 안 걸어서, 나타난 다음 알아채는 것은 손으로 깨움
    public sealed partial class HerdServiceTests
    {
        /// <summary>찾아오는 무리와 싸우는 시간 (초)</summary>
        const float FightSeconds = 10f;

        /// <summary>파티가 걷는 속도 (m/s)</summary>
        const float WalkerSpeed = 5.6f;

        #region VisitorsComeByRegion - 하루에 지역 번호만큼, 누가 차지한 땅이면 하나 더 찾아옴. 다음 날은 다시 그만큼
        /// <param name="region">지역 번호</param>
        /// <param name="isClaimed">차지한 땅인지</param>
        /// <param name="expected">하루에 찾아올 수</param>
        [TestCase(0, false, 0)]
        [TestCase(1, false, 1)]
        [TestCase(1, true, 2)]
        [TestCase(2, false, 2)]
        [TestCase(3, false, 3)]
        public void VisitorsComeByRegion(int region, bool isClaimed, int expected) => OnPlain(() =>
        {
            Surround(region);
            _herds.IsClaimed = (id, distance) => isClaimed && id == "pack0" && distance < 520f;
            // 날짜를 멈춰 두고 이틀 치를 흘림 (늦게 와도 다 오게)
            Assert.That(Meetings(1200f), Is.EqualTo(expected));
            Assert.That(_data.Visits, Is.EqualTo(expected));
            _day = 2;
            Assert.That(Meetings(1200f), Is.EqualTo(expected));
        });
        #endregion

        #region VisitorsLeaveAMinute - 들어와서 1분, 싸움이 끝나고 1분은 아무도 안 찾아옴. 그다음에는 다른 무리가 옴
        [Test]
        public void VisitorsLeaveAMinute() => OnPlain(() =>
        {
            // 쉴 새 없이 올 만큼
            Surround(50);
            Quiet(59f);
            string first = NextVisitor(20f);
            Assert.That(_herds.DebugVisitors.ToArray(), Is.EqualTo(new[] { first }));
            for (int i = 0; i < 400 && Of(first).Count == 0; i++) Rest(Beat);
            foreach (EnemyController wolf in Of(first)) wolf.Wake(_field.Player);
            Rest(FightSeconds);
            Assert.That(_herds.DebugVisitors.ToArray(), Is.EqualTo(new[] { first }));
            foreach (EnemyController wolf in Of(first)) wolf.GiveUp();
            Quiet(59f);
            Assert.That(NextVisitor(20f), Is.Not.EqualTo(first));
        });
        #endregion

        #region UnevenFramesKeepTime - 프레임 시간이 셈하는 간격과 안 맞거나 더 길어도 시간이 안 밀림 (들어온 지 1분에 첫 무리)
        /// <param name="frame">프레임 시간 (초)</param>
        [TestCase(0.05f)]
        [TestCase(0.11f)]
        [TestCase(0.4f)]
        public void UnevenFramesKeepTime(float frame) => OnPlain(() =>
        {
            Surround(50);
            float time = 0f;
            for (; time < 90f && !_herds.DebugVisitors.Any(); time += frame) _herds.Step(Vector3.zero, frame);
            Assert.That(time, Is.EqualTo(60f).Within(0.5f));
        });
        #endregion

        #region OnlyHuntersNearEnoughCome - 찾아오는 종은 때마다 정한 거리 안에 있을 때만 옴. 초식 동물과 표범은 안 오고, 의뢰가 잡으라는 무리도 안 옴
        /// <param name="kind">종</param>
        /// <param name="part">때</param>
        /// <param name="distance">사는 자리까지 (m)</param>
        /// <param name="isWanted">의뢰가 잡으라는 무리인지</param>
        /// <param name="comes">오는지</param>
        [TestCase(HerdKind.Wolf, DayPart.Day, 400f, false, true)]
        [TestCase(HerdKind.Wolf, DayPart.Day, 900f, false, false)]
        [TestCase(HerdKind.Wolf, DayPart.Night, 900f, false, true)]
        [TestCase(HerdKind.Wolf, DayPart.Night, 900f, true, false)]
        [TestCase(HerdKind.Goblin, DayPart.Day, 210f, false, true)]
        [TestCase(HerdKind.Goblin, DayPart.Dawn, 210f, false, false)]
        [TestCase(HerdKind.Orc, DayPart.Day, 500f, false, true)]
        [TestCase(HerdKind.Orc, DayPart.Night, 600f, false, false)]
        [TestCase(HerdKind.Owlbear, DayPart.Night, 900f, false, true)]
        [TestCase(HerdKind.Owlbear, DayPart.Day, 300f, false, false)]
        [TestCase(HerdKind.Harpy, DayPart.Day, 600f, false, true)]
        [TestCase(HerdKind.Harpy, DayPart.Night, 200f, false, false)]
        [TestCase(HerdKind.Wyvern, DayPart.Day, 1100f, false, true)]
        [TestCase(HerdKind.Mutant, DayPart.Night, 600f, false, true)]
        [TestCase(HerdKind.Mutant, DayPart.Day, 600f, false, false)]
        [TestCase(HerdKind.Leopard, DayPart.Night, 200f, false, false)]
        [TestCase(HerdKind.Deer, DayPart.Day, 200f, false, false)]
        public void OnlyHuntersNearEnoughCome(HerdKind kind, DayPart part, float distance, bool isWanted, bool comes) => OnPlain(() =>
        {
            Station(part, 50, ("home", kind, 8, Vector3.forward * distance));
            _herds.IsWanted = _ => isWanted;
            bool came = false;
            for (float time = 0f; time < 120f; time += Beat)
            {
                Rest(Beat);
                came |= _herds.DebugVisitors.Any();
            }
            Assert.That(came, Is.EqualTo(comes));
        });
        #endregion

        #region OnlyThoseWhoCanMeetCome - 걸어가는 파티를 못 따라잡을 조는 안 오고, 앞쪽에 있는 조가 옴 (느린 조도 마주 오면 만남). 나는 종은 걷는 속도가 아니라 나는 속도로 따져서, 뒤에 있어도 따라옴
        /// <param name="kind">종</param>
        /// <param name="count">수</param>
        /// <param name="ahead">파티가 가는 앞쪽으로 얼마나 떨어져 사는지 (m. 0보다 작으면 뒤쪽)</param>
        /// <param name="comes">오는지</param>
        [TestCase(HerdKind.Orc, 8, 700f, true)]
        [TestCase(HerdKind.Orc, 8, 100f, false)]
        [TestCase(HerdKind.Wyvern, 1, 0f, true)]
        public void OnlyThoseWhoCanMeetCome(HerdKind kind, int count, float ahead, bool comes) => OnPlain(() =>
        {
            // 첫 무리가 떠날 수 있는 1분 동안 파티가 336m를 걸음
            Vector3 party = Vector3.back * 500f;
            _homes["home"] = new HabitatSpec(kind, count);
            _herds = Create(new[] { Point("home", party + Vector3.forward * ahead) });
            _herds.Region = () => 50;
            _herds.Open(party);
            bool came = false;
            for (float time = 0f; time < 75f; time += Beat)
            {
                _herds.Step(party += Vector3.forward * (WalkerSpeed * Beat), Beat);
                came |= _herds.DebugVisitors.Any();
            }
            Assert.That(came, Is.EqualTo(comes));
        });
        #endregion

        #region VisitorsCutAhead - 찾아오는 조는 걸어가는 파티의 앞쪽을 보고 오고, 나타난 다음에도 파티를 따라 쪽을 고침. 못 만나면 3분 남짓 뒤에 돌아가고, 오늘 수에 안 셈
        [Test]
        public void VisitorsCutAhead() => OnPlain(() =>
        {
            Vector3 party = Vector3.back * 500f;
            _part = DayPart.Night;
            _homes["home"] = new HabitatSpec(HerdKind.Wolf, 4);
            _herds = Create(new[] { Point("home", Vector3.right * 250f) });
            _herds.Region = () => 50;
            _herds.Open(party);
            for (int i = 0; i < 400 && (Of("home").Count == 0 || !_herds.DebugVisitors.Any()); i++) _herds.Step(party += Vector3.forward * (WalkerSpeed * Beat), Beat);
            Assert.That(_herds.DebugVisitors.Count(), Is.EqualTo(1));
            for (int i = 0; i < 3; i++)
            {
                for (float time = 0f; time < 4f; time += Beat) _herds.Step(party += Vector3.forward * (WalkerSpeed * Beat), Beat);
                Assert.That(Of("home").All(wolf => wolf.Home.z > party.z + 20f), Is.True);
            }
            for (float time = 0f; time < 200f; time += Beat) _herds.Step(party, Beat);
            Assert.That(_herds.DebugVisitors, Is.Empty);
            Assert.That(Of("home").All(wolf => HerdCalculator.FlatDistance(wolf.Home, Vector3.right * 250f) < 145f), Is.True);
            Assert.That(_data.Visits, Is.Zero);
        });
        #endregion

        #region VisitorsComeOverMidnight - 오는 동안 날이 바뀌어도 안 없어지고 마저 옴. 그동안은 나와 있는 무리로 쳐서 수도 안 바뀜
        [Test]
        public void VisitorsComeOverMidnight() => OnPlain(() =>
        {
            Surround(50);
            string first = NextVisitor(90f);
            Assert.That(Of(first), Is.Empty);
            Assert.That(_herds.IsOut(first), Is.True);
            _day = 2;
            Rest(1f);
            Assert.That(_herds.DebugVisitors.ToArray(), Is.EqualTo(new[] { first }));
            for (int i = 0; i < 400 && Of(first).Count == 0; i++) Rest(Beat);
            Assert.That(Of(first), Is.Not.Empty);
        });
        #endregion

        #region VisitorsTurnBackAtTheGap - 찾아오던 조는 파티가 걸어서 못 가는 데로 가면 돌아감 (벼랑 아래). 바로 곁까지 갈 수 있으면 마저 옴 (바위 위). 파티 동쪽 20m를 평지 끝에서 끝까지 가로지르는 폭 10m의 못 걷는 띠로 봄
        /// <param name="beyond">파티가 못 걷는 띠를 건너서 더 간 거리 (m)</param>
        /// <param name="comes">마저 오는지</param>
        [TestCase(5f, true)]
        [TestCase(60f, false)]
        public void VisitorsTurnBackAtTheGap(float beyond, bool comes) => OnGround(Ground((Vector3.right * 25f, new Vector3(10f, 20f, PlainSize))), () =>
        {
            Station(DayPart.Night, 50, ("home", HerdKind.Wolf, 4, Vector3.back * 400f));
            NextVisitor(90f);
            for (int i = 0; i < 400 && Of("home").Count < 4; i++) Rest(Beat);
            // 띠를 건너가서 멈춰 선 파티
            Vector3 party = Vector3.zero;
            while (party.x < 30f + beyond) _herds.Step(party += Vector3.right * (WalkerSpeed * Beat), Beat);
            for (float time = 0f; time < 12f; time += Beat) _herds.Step(party, Beat);
            Assert.That(Of("home").Count, Is.EqualTo(4));
            Assert.That(_herds.DebugVisitors.Any(), Is.EqualTo(comes));
            if (comes) Assert.That(Of("home").All(wolf => HerdCalculator.FlatDistance(wolf.Home, party) < 40f), Is.True);
        });
        #endregion

        #region CalledSquadsCome - 야영지에 알려지면 거기 남은 조가 다, 굴에 알려지면 가장 가까운 한 조가 파티에게 감. 의뢰가 잡으라는 무리도 부르면 옴. 오늘 찾아온 수에는 안 셈
        /// <param name="kind">종</param>
        /// <param name="count">수</param>
        /// <param name="all">다 부르는지</param>
        /// <param name="expected">올 조의 수</param>
        [TestCase(HerdKind.Orc, 8, true, 1)]
        [TestCase(HerdKind.Goblin, 12, false, 1)]
        [TestCase(HerdKind.Goblin, 12, true, 2)]
        public void CalledSquadsCome(HerdKind kind, int count, bool all, int expected) => OnPlain(() =>
        {
            Station(DayPart.Day, 0, ("home", kind, count, Vector3.forward * 150f));
            _herds.IsWanted = _ => true;
            // 알린 몸, 같은 조
            EnemyController caller = Of("home").Last();
            _field.ReportAlarm(caller, all);
            Rest(Beat);
            Assert.That(_herds.DebugVisitors.Count(), Is.EqualTo(expected));
            // 파티에게 가는 조
            int[] coming = Of("home").Where(body => HerdCalculator.FlatDistance(body.Home, Vector3.zero) < 15f).Select(body => body.Pack).Distinct().ToArray();
            Assert.That(coming.Length, Is.EqualTo(expected));
            Assert.That(coming, Has.No.Member(caller.Pack));
            foreach (EnemyController body in Of("home")) body.Wake(_field.Player);
            Rest(Beat);
            Assert.That(_data.Visits, Is.Zero);
        });
        #endregion

        #region TrackersFollowTheTrail - 발자국을 살핀 사냥꾼의 조는 파티를 찾아감 (오늘 찾아온 수에 셈). 들어온 지 1분이 안 됐거나 오늘 수를 채웠으면 안 감
        [Test]
        public void TrackersFollowTheTrail() => OnPlain(() =>
        {
            Station(DayPart.Day, 1, ("home", HerdKind.Orc, 8, Vector3.forward * 150f));
            EnemyController hunter = Of("home").First(body => body.Monster.name == "OrcHunter");
            Rest(50f);
            _field.ReportTrail(hunter);
            Assert.That(_herds.DebugVisitors, Is.Empty);
            Rest(11f);
            _field.ReportTrail(hunter);
            Assert.That(_herds.DebugVisitors.Count(), Is.EqualTo(1));
            Assert.That(HerdCalculator.FlatDistance(hunter.Home, Vector3.zero), Is.LessThan(15f));
            hunter.Wake(_field.Player);
            Rest(Beat);
            Assert.That(_data.Visits, Is.EqualTo(1));
            hunter.GiveUp();
            Rest(100f);
            _field.ReportTrail(hunter);
            Assert.That(_herds.DebugVisitors, Is.Empty);
        });
        #endregion

        #region LastOwlbearComesAtNight - 파티가 아울베어 하나만 잡으면 남은 짝이 밤에 찾아옴 (하루 수와 상관없이). 만났거나 둘 다 잡았으면 안 옴. 다른 종에게 잡힌 것은 파티 탓이 아님
        [Test]
        public void LastOwlbearComesAtNight() => OnPlain(() =>
        {
            Station(DayPart.Day, 0, ("den", HerdKind.Owlbear, 3, Vector3.forward * 400f));
            Of("den")[0].Unit.TakeDamage(float.MaxValue, Of("den")[1].Unit);
            Assert.That(_data.Grudges, Is.Empty);
            Kill("den", 1);
            Assert.That(_data.Grudges, Is.EqualTo(new[] { "den" }));
            Quiet(120f);
            _part = DayPart.Night;
            Assert.That(NextVisitor(5f), Is.EqualTo("den"));
            Assert.That(HerdCalculator.FlatDistance(Of("den").Single().Home, Vector3.zero), Is.LessThan(10f));
            Of("den").Single().Wake(_field.Player);
            Rest(Beat);
            Assert.That(_data.Grudges, Is.Empty);
            Assert.That(_data.Visits, Is.Zero);
            Of("den").Single().GiveUp();
            Quiet(120f);
            Kill("den", 1);
            Assert.That(_data.Grudges, Is.Empty);
        });
        #endregion

        #region MovedPartyIsForgotten - 파티가 정문이나 침대로 옮겨지면 찾아가던 조는 그만둠
        [Test]
        public void MovedPartyIsForgotten() => OnPlain(() =>
        {
            Surround(50);
            NextVisitor(90f);
            _herds.Open(Vector3.right * 300f);
            Assert.That(_herds.DebugVisitors, Is.Empty);
        });
        #endregion

        #region Station - 가운데에 파티가 서고 그 자리마다 그 종이 삶
        /// <param name="part">때</param>
        /// <param name="region">지역 번호</param>
        /// <param name="homes">자리 id, 종, 수, 곳</param>
        void Station(DayPart part, int region, params (string id, HerdKind kind, int count, Vector3 at)[] homes)
        {
            _part = part;
            foreach ((string id, HerdKind kind, int count, Vector3 _) in homes) _homes[id] = new HabitatSpec(kind, count, kind == HerdKind.Goblin && count >= 9 ? 1 : 0);
            _herds = Create(homes.Select(home => Point(home.id, home.at)).ToArray());
            _herds.Region = () => region;
            _herds.Open(Vector3.zero);
        }
        #endregion

        #region Surround - 파티 둘레 500m에 고르게 늑대 여섯 무리 (밤)
        /// <param name="region">지역 번호</param>
        void Surround(int region) => Station(DayPart.Night, region, Enumerable.Range(0, 6).Select(i => ("pack" + i, HerdKind.Wolf, 4, GimmickCalculator.OnRing(Vector3.zero, i * 60f, 500f))).ToArray());
        #endregion

        #region Rest - 파티는 가운데에 가만히 있고 무리 셈만 그만큼 돌림
        /// <param name="seconds">시간 (초)</param>
        void Rest(float seconds)
        {
            for (int i = Mathf.RoundToInt(seconds / Beat); i > 0; i--) _herds.Step(Vector3.zero, Beat);
        }
        #endregion

        #region Quiet - 그동안 아무도 안 찾아옴
        /// <param name="seconds">시간 (초)</param>
        void Quiet(float seconds)
        {
            for (float time = 0f; time < seconds; time += Beat)
            {
                Rest(Beat);
                Assert.That(_herds.DebugVisitors, Is.Empty, $"{time}초");
            }
        }
        #endregion

        #region NextVisitor - 누가 찾아오기 시작할 때까지 돌림. 그 자리 id
        /// <param name="limit">최대 시간 (초)</param>
        string NextVisitor(float limit)
        {
            for (float time = 0f; time < limit; time += Beat)
            {
                Rest(Beat);
                if (_herds.DebugVisitors.Any()) return _herds.DebugVisitors.First();
            }
            Assert.Fail($"{limit}초 안에 아무도 안 옴");
            return null;
        }
        #endregion

        #region Meetings - 그동안 찾아와서 만난 무리의 수. 나타나면 파티를 알아채고, 조금 싸우다 그만둠
        /// <param name="seconds">시간 (초)</param>
        int Meetings(float seconds)
        {
            int met = 0;
            // 싸우는 무리와 남은 시간
            string fighting = null;
            float left = 0f;
            for (float time = 0f; time < seconds; time += Beat)
            {
                Rest(Beat);
                if (fighting == null)
                {
                    fighting = _herds.DebugVisitors.FirstOrDefault(id => Of(id).Count > 0);
                    if (fighting == null) continue;
                    foreach (EnemyController body in Of(fighting)) body.Wake(_field.Player);
                    left = FightSeconds;
                    met++;
                }
                left -= Beat;
                if (left > 0f) continue;
                foreach (EnemyController body in Of(fighting)) body.GiveUp();
                fighting = null;
                Rest(Beat);
            }
            return met;
        }
        #endregion
    }
}
