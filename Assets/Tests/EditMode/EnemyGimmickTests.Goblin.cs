using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Mage.Tests
{
    // 고블린 다섯: 경직(전투병), 달아나기(무리가 절반), 후려치기(전투병·홉고블린), 쏘기(사수), 룬 그려 주문 쓰기(주술사), 다른 층의 금화 안 줍기.
    // 걷지 않는 시험이라 따라붙는 걸음은 Follow가 흉내 내고, 탄은 Fly가 나아가게 함
    public sealed partial class EnemyGimmickTests
    {
        /// <summary>플레이어가 걷는 속도 (m/s)</summary>
        const float WalkSpeed = 5.6f;

        /// <summary>플레이어가 뛰는 속도 (m/s)</summary>
        const float RunSpeed = 8.2f;

        /// <summary>탄을 나아가게 하는 한 걸음 (초)</summary>
        const float FlyStep = 0.02f;

        /// <summary>탄을 지켜보는 최대 시간 (초)</summary>
        const float FlySeconds = 2.2f;

        /// <summary>탄을 한 걸음 나아가게 하는 것 (Play에서는 Update가 부름)</summary>
        static readonly MethodInfo StepShot = typeof(SpellProjectileController).GetMethod("Step", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>탄이 터졌거나 사라졌는지</summary>
        static readonly FieldInfo ShotDone = typeof(SpellProjectileController).GetField("_done", BindingFlags.Instance | BindingFlags.NonPublic);

        #region ClearShots - 시험이 남긴 화살·주문 탄을 지움
        [TearDown]
        public void ClearShots()
        {
            foreach (SpellProjectileController shot in Shots()) Object.DestroyImmediate(shot.gameObject);
        }
        #endregion

        #region SoldierFallsWhenHitHard - 전투병(체력 50): 한 번에 1/3 넘게 잃어야 나동그라짐. 딱 1/3 밑이면 안 넘어감
        /// <param name="damage">한 번에 준 피해</param>
        /// <param name="falls">나동그라지는지</param>
        [TestCase(16f, false)]
        [TestCase(17f, true)]
        public void SoldierFallsWhenHitHard(float damage, bool falls)
        {
            // 앞에 선 전투병
            EnemyController soldier = SpawnGoblin("GoblinSoldier", Vector3.forward * 8f);
            Run(Notice);
            soldier.Unit.TakeDamage(damage, _person);
            Run(Frame);
            Assert.That(soldier.DebugDoing, falls ? Is.EqualTo("경직 · 나동그라지기") : Is.EqualTo("기본 행동 · 쫓기"));
        }
        #endregion

        #region SpellsThatKnockTheSoldierDown - 마나 탄·화염탄에는 안 넘어지고 화염창·공기탄에는 넘어짐 (진짜 주문 값으로)
        /// <param name="spell">주문 에셋 이름</param>
        /// <param name="falls">나동그라지는지</param>
        [TestCase("ManaBolt", false)]
        [TestCase("FlameBolt", false)]
        [TestCase("FlameLance", true)]
        [TestCase("AirBolt", true)]
        public void SpellsThatKnockTheSoldierDown(string spell, bool falls)
        {
            // 주문과 앞에 선 전투병
            SpellSO data = AssetDatabase.LoadAssetAtPath<SpellSO>($"Assets/Data/Spells/{spell}.asset");
            FieldCastSpec cast = FieldCastSpec.FromSpell(data, string.Empty, data.Runes.Count);
            EnemyController soldier = SpawnGoblin("GoblinSoldier", Vector3.forward * 8f);
            Run(Notice);
            soldier.Unit.TakeSpell(cast.Power, cast.Status, cast.Effect.Element, _person);
            Run(Frame);
            Assert.That(soldier.DebugDoing.StartsWith("경직"), Is.EqualTo(falls));
        }
        #endregion

        #region SmallHitsDoNotKnockDown - 조금씩 여러 번 맞아 체력이 많이 줄어도 안 넘어짐
        [Test]
        public void SmallHitsDoNotKnockDown()
        {
            // 앞에 선 전투병
            EnemyController soldier = SpawnGoblin("GoblinSoldier", Vector3.forward * 8f);
            Run(Notice);
            for (int i = 0; i < 4; i++) soldier.Unit.TakeDamage(10f, _person);
            Run(Notice);
            Assert.That(soldier.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
        }
        #endregion

        #region KnockdownBreaksTheSwing - 칼을 휘두르다가도 크게 맞으면 바로 나동그라지고, 0.25초 넘어지고 1.2초 누웠다가 0.5초 일어나 다시 덤빔. 누워 있을 때 또 크게 맞아도 처음부터 다시 눕지 않음
        [Test]
        public void KnockdownBreaksTheSwing()
        {
            // 사람에 붙은 전투병
            EnemyController soldier = SpawnGoblin("GoblinSoldier", Vector3.forward * 1.3f);
            RunUntil(soldier, "후려치기 · 치켜들기", Notice);
            soldier.Unit.TakeDamage(17f, _person);
            Run(Frame);
            Assert.That(soldier.DebugDoing, Is.EqualTo("경직 · 나동그라지기"));
            RunUntil(soldier, "경직 · 누워 있기", 0.3f);
            Run(0.6f);
            soldier.Unit.TakeDamage(17f, _person);
            Run(0.4f);
            Assert.That(soldier.DebugDoing, Is.EqualTo("경직 · 누워 있기"));
            RunUntil(soldier, "경직 · 일어나기", 0.3f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
            RunUntil(soldier, "후려치기 · 치켜들기", 0.7f);
        }
        #endregion

        #region OnlyTheSoldierFalls - 전투병 말고는 크게 맞아도 안 넘어짐
        /// <param name="role">역할 프리팹 이름</param>
        [TestCase("Goblin")]
        [TestCase("GoblinArcher")]
        [TestCase("Hobgoblin")]
        [TestCase("GoblinShaman")]
        public void OnlyTheSoldierFalls(string role)
        {
            // 앞에 선 고블린
            EnemyController goblin = SpawnGoblin(role, Vector3.forward * 16f);
            Run(Notice);
            goblin.Unit.TakeDamage(goblin.Unit.MaxHp * 0.6f, _person);
            Run(Notice);
            Assert.That(goblin.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
        }
        #endregion

        #region GoblinsFleeWhenHalved - 역할을 섞은 여섯: 둘이 쓰러질 때까지는 싸우고, 셋째가 쓰러지면 역할과 상관없이 다 달아남. 그리던 룬도 사라짐
        [Test]
        public void GoblinsFleeWhenHalved()
        {
            // 섞은 무리
            string[] roles = { "Goblin", "Goblin", "Goblin", "GoblinSoldier", "GoblinArcher", "GoblinShaman" };
            List<EnemyController> pack = roles.Select((role, i) => SpawnGoblin(role, new Vector3(i - 2.5f, 0f, 9f))).ToList();
            RunUntil(pack[5], "룬 그려 주문 쓰기 · 허공에 룬 그리기", Notice);
            Kill(pack[0]);
            Kill(pack[1]);
            Run(Notice);
            Assert.That(Doings(), Has.None.StartsWith("달아나기"));
            Assert.That(DrawnLines(pack[5]), Is.GreaterThan(0));
            Kill(pack[2]);
            Run(Notice);
            Assert.That(Doings(), Is.All.StartsWith("달아나기"));
            Assert.That(DrawnLines(pack[5]), Is.Zero);
            Assert.That(_field.InCombat, Is.False);
        }
        #endregion

        #region LostGoblinsScatter - 족장을 잃고 흩어지라는 말을 들은 고블린: 아직 싸울 수 있는 무리에서 그 고블린만 달아나고, 나머지는 그대로 싸움
        [Test]
        public void LostGoblinsScatter()
        {
            List<EnemyController> pack = Enumerable.Range(0, 4).Select(i => SpawnGoblin("Goblin", new Vector3(i - 1.5f, 0f, 9f))).ToList();
            Run(Notice);
            Assert.That(Doings(), Has.None.StartsWith("달아나기"));
            pack[1].GetComponent<FleeGimmick>().Scatter();
            Run(Notice);
            Assert.That(pack[1].DebugDoing, Does.StartWith("달아나기"));
            Assert.That(pack.Where(goblin => goblin != pack[1]).Select(goblin => goblin.DebugDoing), Has.None.StartsWith("달아나기"));
            Assert.That(_field.InCombat, Is.True);
        }
        #endregion

        #region SoldierSwingsThreeTimes - 전투병: 0.5초 치켜들었다가 0.3초마다 세 번 휘두르고(4씩) 0.5초 숨을 고른 뒤 다시 치켜듦
        [Test]
        public void SoldierSwingsThreeTimes()
        {
            // 사람에 붙은 전투병
            EnemyController soldier = SpawnGoblin("GoblinSoldier", Vector3.forward * 1.3f);
            RunUntil(soldier, "후려치기 · 치켜들기", Notice);
            Run(0.4f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
            RunUntil(soldier, "후려치기 · 휘두르기", 0.15f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - soldier.Monster.Damage));
            RunUntil(soldier, "후려치기 · 후딜", 1.1f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - soldier.Monster.Damage * 3f));
            Run(0.4f);
            Assert.That(soldier.DebugDoing, Is.EqualTo("후려치기 · 후딜"));
            RunUntil(soldier, "후려치기 · 치켜들기", 0.2f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - soldier.Monster.Damage * 3f));
        }
        #endregion

        #region SoldierAgainstMovingPerson - 붙어서 휘두르기 시작한 전투병: 걸어서 물러나는 사람은 따라붙어 맞히고, 뛰어서 물러나는 사람은 못 맞힘
        /// <param name="speed">물러나는 속도 (m/s)</param>
        /// <param name="hits">세 번 가운데 맞는 수</param>
        [TestCase(WalkSpeed, 3)]
        [TestCase(RunSpeed, 0)]
        public void SoldierAgainstMovingPerson(float speed, int hits)
        {
            // 사람에 붙은 전투병
            EnemyController soldier = SpawnGoblin("GoblinSoldier", Vector3.forward * 1.3f);
            RunUntil(soldier, "후려치기 · 치켜들기", Notice);
            WalkPerson(Vector3.back * speed, 1.3f, () => Follow(soldier));
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - soldier.Monster.Damage * hits));
        }
        #endregion

        #region SwingEndsWhenTheVictimFalls - 휘두르다가 그 사람이 쓰러지면 더 안 휘두르고 숨을 고름
        [Test]
        public void SwingEndsWhenTheVictimFalls()
        {
            // 플레이어보다 가까이 붙은 모험가와 전투병
            FieldUnitController near = AddPerson(Vector3.forward * 4f);
            EnemyController soldier = SpawnGoblin("GoblinSoldier", Vector3.forward * 5.3f);
            RunUntil(soldier, "후려치기 · 휘두르기", 1f);
            near.TakeDamage(float.MaxValue, null);
            Run(Frame);
            Assert.That(soldier.DebugDoing, Is.EqualTo("후려치기 · 후딜"));
        }
        #endregion

        #region HobgoblinPushesOnePerson - 홉고블린: 1초 크게 치켜들었다가 한 사람만 때려(14) 뒤로 3m 밀어내고, 2.5초 비틀거림
        [Test]
        public void HobgoblinPushesOnePerson()
        {
            // 옆에 같이 붙은 모험가, 사람마다 밀린 거리·방향
            FieldUnitController beside = AddPerson(Vector3.right * 1.2f);
            Vector3 pushed = Vector3.zero;
            Vector3 pushedBeside = Vector3.zero;
            _person.Pushed += offset => pushed += offset;
            beside.Pushed += offset => pushedBeside += offset;
            EnemyController hobgoblin = SpawnGoblin("Hobgoblin", Vector3.forward * 1.5f);
            RunUntil(hobgoblin, "후려치기 · 치켜들기", Notice);
            Run(0.9f);
            Assert.That(pushed + pushedBeside, Is.EqualTo(Vector3.zero));
            RunUntil(hobgoblin, "후려치기 · 휘두르기", 0.15f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp - hobgoblin.Monster.Damage));
            Assert.That(Vector3.Distance(pushed, Vector3.back * 3f), Is.LessThan(0.001f));
            Assert.That(beside.Hp, Is.EqualTo(PersonHp));
            Assert.That(pushedBeside, Is.EqualTo(Vector3.zero));
            RunUntil(hobgoblin, "후려치기 · 후딜", 0.2f);
            Run(2.4f);
            Assert.That(hobgoblin.DebugDoing, Is.EqualTo("후려치기 · 후딜"));
        }
        #endregion

        #region SteppingBackAvoidsTheClub - 치켜드는 것을 보고 걸어서 물러나면 헛치고, 그래도 똑같이 오래 비틀거림
        [Test]
        public void SteppingBackAvoidsTheClub()
        {
            // 사람에 붙은 홉고블린
            EnemyController hobgoblin = SpawnGoblin("Hobgoblin", Vector3.forward * 1.5f);
            RunUntil(hobgoblin, "후려치기 · 치켜들기", Notice);
            WalkPerson(Vector3.back * WalkSpeed, 1.5f, () => { });
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
            Assert.That(hobgoblin.DebugDoing, Is.EqualTo("후려치기 · 후딜"));
        }
        #endregion

        #region ClubNeverComesFast - 살피는 사이(0.2초)에 사람이 닿는 거리로 들어와도 준비가 짧은 기본 행동으로 때리지 않고 바로 크게 치켜듦
        /// <param name="wait">살핀 다음 사람이 들어올 때까지 (초)</param>
        [Test]
        public void ClubNeverComesFast([Values(0f, 0.05f, 0.1f, 0.15f)] float wait)
        {
            // 닿는 거리 밖의 홉고블린
            EnemyController hobgoblin = SpawnGoblin("Hobgoblin", Vector3.forward * 3f);
            Run(Notice + wait);
            Assert.That(hobgoblin.DebugDoing, Is.EqualTo("기본 행동 · 쫓기"));
            _person.transform.position = Vector3.forward * 1.5f;
            Run(Frame);
            Assert.That(hobgoblin.DebugDoing, Is.EqualTo("후려치기 · 치켜들기"));
        }
        #endregion

        #region FallenPeopleAreNotPushed - 쓰러진 사람은 안 밀림
        [Test]
        public void FallenPeopleAreNotPushed()
        {
            // 밀린 횟수
            int pushes = 0;
            _person.Pushed += _ => pushes++;
            _person.Push(Vector3.back);
            _person.TakeDamage(float.MaxValue, null);
            _person.Push(Vector3.back);
            Assert.That(pushes, Is.EqualTo(1));
        }
        #endregion

        #region ArcherNeedsRoom - 사수: 13m 안에 보이면 겨눔. 더 멀면 다가가고, 3m 안에 누가 있으면 기본 행동대로 단검으로 덤빔
        /// <param name="distance">사람까지 거리 (m)</param>
        /// <param name="doing">하는 일</param>
        [TestCase(12f, "쏘기 · 겨누기")]
        [TestCase(15f, "기본 행동 · 쫓기")]
        [TestCase(2.8f, "기본 행동 · 쫓기")]
        [TestCase(1.3f, "기본 행동 · 때릴 준비")]
        public void ArcherNeedsRoom(float distance, string doing)
        {
            // 앞에 선 사수
            EnemyController archer = SpawnGoblin("GoblinArcher", Vector3.forward * distance);
            RunUntil(archer, doing, Notice);
        }
        #endregion

        #region ArcherStopsAiming - 겨누는 사이에 누가 바짝 붙거나 바위에 가려지면 안 쏘고 그만둠
        /// <param name="rock">바위로 가릴지 (아니면 모험가가 바짝 붙음)</param>
        [TestCase(true)]
        [TestCase(false)]
        public void ArcherStopsAiming(bool rock)
        {
            // 앞에 선 사수
            EnemyController archer = SpawnGoblin("GoblinArcher", Vector3.forward * 9f);
            RunUntil(archer, "쏘기 · 겨누기", Notice);
            if (rock) AddRock(Vector3.forward * 4f);
            else AddPerson(new Vector3(1.5f, 0f, 9f));
            Run(0.6f);
            Assert.That(archer.DebugDoing, Does.StartWith("기본 행동"));
            Assert.That(Shots(), Is.Empty);
        }
        #endregion

        #region ArrowsOftenMiss - 한 발씩 쏘는 화살(7): 가만히 서 있어도 멀면 절반 넘게 빗나가고 가까우면 거의 맞음. 옆으로 걸으면 거의 안 맞음
        /// <param name="distance">사람까지 거리 (m)</param>
        /// <param name="speed">옆으로 걷는 속도 (m/s)</param>
        /// <param name="least">40발 가운데 맞는 수 (적어도)</param>
        /// <param name="most">40발 가운데 맞는 수 (많아도)</param>
        [TestCase(4f, 0f, 34, 40)]
        [TestCase(11f, 0f, 5, 19)]
        [TestCase(8f, WalkSpeed, 0, 2)]
        public void ArrowsOftenMiss(float distance, float speed, int least, int most)
        {
            AddBody(_person);
            // 앞에 선 사수
            EnemyController archer = SpawnGoblin("GoblinArcher", Vector3.forward * distance);
            for (int i = 0; i < 40; i++)
            {
                RunUntil(archer, "쏘기 · 한 발 쏘기", 2.2f);
                Assert.That(Shots().Length, Is.EqualTo(1));
                Fly(Vector3.right * speed);
                ClearShots();
                _person.transform.position = Vector3.zero;
                RunUntil(archer, "쏘기 · 새 화살 메기기", 0.3f);
            }
            // 맞은 수
            int hits = Mathf.RoundToInt((PersonHp - _person.Hp) / 7f);
            Assert.That(hits, Is.InRange(least, most));
        }
        #endregion

        #region ShamanDrawsEveryRune - 주술사: 룬 하나에 1초씩 그리고, 그린 만큼만 선이 보이다가, 주문이 나가면 사라짐
        /// <param name="spell">주문 에셋 이름</param>
        [TestCase("ManaBolt")]
        [TestCase("LightningStream")]
        public void ShamanDrawsEveryRune(string spell)
        {
            AddBody(_person);
            // 이 주문만 아는 주술사
            EnemyController shaman = SpawnShaman(spell, 9f);
            SpellSO data = AssetDatabase.LoadAssetAtPath<SpellSO>($"Assets/Data/Spells/{spell}.asset");
            RunUntil(shaman, "룬 그려 주문 쓰기 · 허공에 룬 그리기", Notice);
            Assert.That(DrawnLines(shaman), Is.LessThanOrEqualTo(1));
            for (int i = 0; i < data.Runes.Count; i++)
            {
                // 이 룬의 반을 그렸을 때: 앞 룬들은 다 보이고 뒤 룬들은 안 보임
                Run(0.5f);
                Assert.That(DrawnLines(shaman), Is.GreaterThan(data.Runes.Take(i).Sum(rune => rune.Strokes.Count)));
                Assert.That(DrawnLines(shaman), Is.LessThanOrEqualTo(data.Runes.Take(i + 1).Sum(rune => rune.Strokes.Count)));
                Assert.That(_person.Hp, Is.EqualTo(PersonHp));
                if (i < data.Runes.Count - 1) Run(0.5f);
            }
            RunUntil(shaman, "룬 그려 주문 쓰기 · 주문 쓰기", 0.6f);
            Assert.That(DrawnLines(shaman), Is.Zero);
            Fly(Vector3.zero);
            Assert.That(_person.Hp, Is.LessThan(PersonHp));
            RunUntil(shaman, "룬 그려 주문 쓰기 · 손 내리기", 0.2f);
            Run(0.9f);
            Assert.That(shaman.DebugDoing, Is.EqualTo("룬 그려 주문 쓰기 · 손 내리기"));
        }
        #endregion

        #region ShamanHitsPeople - 주술사가 쓸 줄 아는 주문은 다, 서 있는 사람과 옆으로 걷는 사람을 맞힘 (걷는 사람은 앞질러 겨눔)
        /// <param name="kind">프리팹에 적힌 차례 (룬 주문부터)</param>
        /// <param name="speed">옆으로 걷는 속도 (m/s)</param>
        [Test]
        public void ShamanHitsPeople([NUnit.Framework.Range(0, 10)] int kind, [Values(0f, WalkSpeed)] float speed)
        {
            AddBody(_person);
            // 그 주문만 아는 주술사
            EnemyController shaman = SpawnGoblin("GoblinShaman", Vector3.forward * 6f);
            KeepOnly(shaman, kind, 11);
            RunUntil(shaman, "룬 그려 주문 쓰기 · 허공에 룬 그리기", Notice);
            for (float time = 0f; time < 3.5f && shaman.DebugDoing != "룬 그려 주문 쓰기 · 주문 쓰기"; time += Frame)
            {
                // 다 그리기 0.5초 앞부터 걷기 시작함 (먼저 걸으면 주문이 닿는 거리를 벗어남)
                bool walks = RunesLeft(shaman) < 0.5f;
                if (walks) _person.transform.position += Vector3.right * (speed * Frame);
                Physics.SyncTransforms();
                Run(Frame);
            }
            Fly(Vector3.right * speed);
            Assert.That(_person.Hp, Is.LessThan(PersonHp));
        }
        #endregion

        #region WaterPushesPeople - 주술사의 물 탄에 맞은 사람은 주술사 반대쪽으로 3m 밀림
        [Test]
        public void WaterPushesPeople()
        {
            AddBody(_person);
            // 밀린 거리·방향
            Vector3 pushed = Vector3.zero;
            _person.Pushed += offset => pushed += offset;
            EnemyController shaman = SpawnShaman("WaterBolt", 9f);
            RunUntil(shaman, "룬 그려 주문 쓰기 · 주문 쓰기", 2.5f);
            Fly(Vector3.zero);
            Assert.That(Vector3.Distance(pushed, Vector3.back * 3f), Is.LessThan(0.05f));
        }
        #endregion

        #region SpellNeedsTheTarget - 다 그렸을 때 그 사람이 바위에 가려졌거나 너무 멀어졌으면 룬만 사라지고 주문은 안 나감
        /// <param name="rock">바위로 가릴지 (아니면 멀어짐)</param>
        [TestCase(true)]
        [TestCase(false)]
        public void SpellNeedsTheTarget(bool rock)
        {
            AddBody(_person);
            // 바로 맞히는 주문을 아는 주술사
            EnemyController shaman = SpawnShaman("Discharge", 9f);
            RunUntil(shaman, "룬 그려 주문 쓰기 · 허공에 룬 그리기", Notice);
            if (rock) AddRock(Vector3.forward * 4f);
            else _person.transform.position = Vector3.back * 12f;
            RunUntil(shaman, "룬 그려 주문 쓰기 · 주문 쓰기", 2.3f);
            Assert.That(DrawnLines(shaman), Is.Zero);
            Assert.That(Shots(), Is.Empty);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
        }
        #endregion

        #region KillingTheShamanStopsTheRunes - 그리는 중에 쓰러뜨리면 룬이 사라지고 주문이 안 나감
        [Test]
        public void KillingTheShamanStopsTheRunes()
        {
            // 룬을 반쯤 그린 주술사
            EnemyController shaman = SpawnShaman("LightningStream", 9f);
            RunUntil(shaman, "룬 그려 주문 쓰기 · 허공에 룬 그리기", Notice);
            Run(1.5f);
            Assert.That(DrawnLines(shaman), Is.GreaterThan(0));
            Kill(shaman);
            Assert.That(DrawnLines(shaman), Is.Zero);
            Run(3f);
            Assert.That(_person.Hp, Is.EqualTo(PersonHp));
        }
        #endregion

        #region SpellsPassThroughGoblins - 주술사의 주문과 사수의 화살은 앞에 선 고블린을 지나쳐 사람에게 맞음
        [Test]
        public void SpellsPassThroughGoblins()
        {
            AddBody(_person);
            // 사이에 선 고블린
            EnemyController front = SpawnGoblin("Goblin", Vector3.forward * 5f);
            EnemyController shaman = SpawnShaman("ManaBolt", 9f);
            RunUntil(shaman, "룬 그려 주문 쓰기 · 주문 쓰기", 2.5f);
            // 주문이 나가기 전 사람 체력
            float before = _person.Hp;
            Fly(Vector3.zero);
            Assert.That(_person.Hp, Is.LessThan(before));
            Assert.That(front.Unit.Hp, Is.EqualTo(front.Unit.MaxHp));
        }
        #endregion

        #region GoldOnAnotherLevelIsLeft - 떨어진 금화가 같은 층에 있으면 주우러 가고, 한참 아래층에 있으면 (평지 밑의 숲) 안 감
        /// <param name="height">금화 높이 (m, 고블린 기준)</param>
        /// <param name="goes">주우러 가는지</param>
        [TestCase(0f, true)]
        [TestCase(-GroundHeight, false)]
        public void GoldOnAnotherLevelIsLeft(float height, bool goes)
        {
            // 떨어진 금화
            var pile = new GameObject("Gold");
            _extras.Add(pile);
            pile.transform.position = new Vector3(0f, height, 60f);
            _field.SetLoot(pile.transform, 10);
            // 사람을 못 알아챈 고블린
            EnemyController goblin = SpawnGoblin("Goblin", Vector3.forward * 50f);
            Run(Notice);
            Assert.That(goblin.DebugDoing, Is.EqualTo(goes ? "기본 행동 · 물건 가져가기" : "기본 행동 · 돌아다니기"));
        }
        #endregion

        #region GoblinsAllocateNothingPerFrame - 휘두르고 나동그라지고, 겨누고, 룬을 그리는 동안 새로 할당하는 메모리가 없음 (화살·주문이 나가는 프레임은 뺌)
        [Test]
        public void GoblinsAllocateNothingPerFrame()
        {
            // 붙어서 때리는 셋, 사람과 떨어진 사수와 주술사
            EnemyController soldier = SpawnGoblin("GoblinSoldier", Vector3.forward * 1.3f);
            SpawnGoblin("Hobgoblin", Vector3.back * 1.5f);
            SpawnGoblin("Goblin", Vector3.right * 1.3f);
            Run(9f);
            Assert.That(() => Run(9f), Is.Not.AllocatingGCMemory());
            soldier.Unit.TakeDamage(17f, _person);
            Run(Frame);
            Assert.That(() => Run(1.8f), Is.Not.AllocatingGCMemory());
            EnemyController archer = SpawnGoblin("GoblinArcher", Vector3.forward * 9f);
            EnemyController shaman = SpawnShaman("LightningStream", 8f);
            RunUntil(archer, "쏘기 · 새 화살 메기기", 2.5f);
            RunUntil(archer, "쏘기 · 겨누기", 1.5f);
            Assert.That(() => Run(0.5f), Is.Not.AllocatingGCMemory());
            RunUntil(shaman, "룬 그려 주문 쓰기 · 손 내리기", 5f);
            RunUntil(shaman, "룬 그려 주문 쓰기 · 허공에 룬 그리기", 1.5f);
            archer.gameObject.SetActive(false);
            _enemies.Remove(archer);
            _extras.Add(archer.gameObject);
            Assert.That(() => Run(2.8f), Is.Not.AllocatingGCMemory());
        }
        #endregion

        #region SpawnGoblin - 고블린 하나(무리 번호 1)를 놓음
        /// <param name="role">역할 프리팹 이름</param>
        /// <param name="at">자리</param>
        EnemyController SpawnGoblin(string role, Vector3 at) => Spawn(Prefabs + role, Data + role, at, 1);
        #endregion

        #region SpawnShaman - 그 다중 룬 마법 하나만 아는 주술사를 앞에 놓음
        /// <param name="spell">주문 에셋 이름</param>
        /// <param name="distance">사람까지 거리 (m)</param>
        EnemyController SpawnShaman(string spell, float distance)
        {
            // 놓은 주술사
            EnemyController shaman = SpawnGoblin("GoblinShaman", Vector3.forward * distance);
            SetKnown(shaman, null, AssetDatabase.LoadAssetAtPath<SpellSO>($"Assets/Data/Spells/{spell}.asset"));
            return shaman;
        }
        #endregion

        #region KeepOnly - 주술사가 쓸 줄 아는 주문을 프리팹에 적힌 것 가운데 하나로 줄임
        /// <param name="shaman">주술사</param>
        /// <param name="kind">프리팹에 적힌 차례 (룬 주문부터)</param>
        /// <param name="count">프리팹에 적혀 있어야 하는 주문 수</param>
        void KeepOnly(EnemyController shaman, int kind, int count)
        {
            // 프리팹에 적힌 룬 주문과 다중 룬 마법
            var gimmick = new SerializedObject(shaman.GetComponent<RuneCastGimmick>());
            SerializedProperty runes = gimmick.FindProperty("_runes");
            SerializedProperty spells = gimmick.FindProperty("_spells");
            Assert.That(runes.arraySize + spells.arraySize, Is.EqualTo(count));
            if (kind < runes.arraySize) SetKnown(shaman, (RuneSO)runes.GetArrayElementAtIndex(kind).objectReferenceValue, null);
            else SetKnown(shaman, null, (SpellSO)spells.GetArrayElementAtIndex(kind - runes.arraySize).objectReferenceValue);
        }
        #endregion

        #region SetKnown - 주술사가 쓸 줄 아는 주문을 하나로 바꾸고 다시 준비시킴
        /// <param name="shaman">주술사</param>
        /// <param name="rune">룬 주문 (없으면 null)</param>
        /// <param name="spell">다중 룬 마법 (없으면 null)</param>
        void SetKnown(EnemyController shaman, RuneSO rune, SpellSO spell)
        {
            // 주술사의 기믹
            RuneCastGimmick gimmick = shaman.GetComponent<RuneCastGimmick>();
            var fields = new SerializedObject(gimmick);
            foreach (var (name, value) in new (string, Object)[] { ("_runes", rune), ("_spells", spell) })
            {
                SerializedProperty list = fields.FindProperty(name);
                list.arraySize = value != null ? 1 : 0;
                if (value != null) list.GetArrayElementAtIndex(0).objectReferenceValue = value;
            }
            fields.ApplyModifiedPropertiesWithoutUndo();
            gimmick.Bind(shaman, _field);
        }
        #endregion

        #region DrawnLines - 지금 보이는 룬 선 수
        /// <param name="shaman">주술사</param>
        static int DrawnLines(EnemyController shaman) => shaman.GetComponentsInChildren<LineRenderer>(true).Count(line => line.enabled);
        #endregion

        #region RunesLeft - 다 그릴 때까지 남은 시간 (초, 그리는 중이 아니면 0)
        /// <param name="shaman">주술사</param>
        static float RunesLeft(EnemyController shaman) => shaman.DebugDoing == "룬 그려 주문 쓰기 · 허공에 룬 그리기"
            ? (float)typeof(RuneCastGimmick).GetField("_left", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(shaman.GetComponent<RuneCastGimmick>()) : 0f;
        #endregion

        #region AddBody - 사람에게 탄이 맞을 몸(콜라이더)을 붙임
        /// <param name="person">사람</param>
        static void AddBody(FieldUnitController person)
        {
            // 붙인 몸 (모험가와 같은 크기)
            CapsuleCollider body = person.gameObject.AddComponent<CapsuleCollider>();
            body.radius = 0.35f;
            body.height = 1.8f;
            body.center = Vector3.up * 0.9f;
            Physics.SyncTransforms();
        }
        #endregion

        #region Shots - 지금 날아가거나 터진 화살·주문 탄
        static SpellProjectileController[] Shots() => Object.FindObjectsByType<SpellProjectileController>(FindObjectsSortMode.None);
        #endregion

        #region Fly - 나간 탄을 맞거나 사라질 때까지 나아가게 함. 그동안 사람은 그 속도로 계속 걸음
        /// <param name="velocity">사람이 걷는 속도 (m/s, 방향 포함)</param>
        void Fly(Vector3 velocity)
        {
            foreach (SpellProjectileController shot in Shots())
            {
                for (float time = 0f; time < FlySeconds && !(bool)ShotDone.GetValue(shot); time += FlyStep)
                {
                    _person.transform.position += velocity * FlyStep;
                    Physics.SyncTransforms();
                    StepShot.Invoke(shot, new object[] { FlyStep });
                }
            }
        }
        #endregion

        #region Follow - 따라붙는 몬스터의 걸음을 흉내 냄: 사람이 닿는 거리 밖이면 자기 속도로 한 걸음 다가감
        /// <param name="enemy">따라붙는 몬스터</param>
        void Follow(EnemyController enemy)
        {
            // 사람까지
            Vector3 to = _person.transform.position - enemy.transform.position;
            if (to.magnitude > enemy.Reach(_person)) enemy.transform.position += to.normalized * (enemy.Monster.Speed * Frame);
        }
        #endregion
    }
}
