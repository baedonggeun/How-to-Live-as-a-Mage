using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Mage.Tests
{
    /// <summary>메모라이즈 확인: 새 판은 첫날 기회, 빈 칸 맨 앞에 넣음, 처음 바꾸면 기회를 쓰고 코덱스를 덮을 때까지 계속 바꿈, 같은 주문은 한 칸, 칸이 다 차면 안 넣음, 날이 바뀌면 안 쓴 기회가 사라짐, 자고 일어나면 기회, 비우기·자리 바꾸기</summary>
    public sealed class MemorizeServiceTests
    {
        /// <summary>테스트가 만든 SO (끝나면 지움)</summary>
        readonly List<ScriptableObject> _made = new();

        /// <summary>메모라이즈 판 데이터</summary>
        MemorizeEntry _data;

        /// <summary>메모라이즈 캡슐</summary>
        MemorizeService _memorize;

        /// <summary>오늘 날짜 (테스트가 바꿈)</summary>
        int _today;

        #region SetUp - 새 판 데이터, 1일째
        [SetUp]
        public void SetUp()
        {
            _today = 1;
            _data = new MemorizeEntry();
            _memorize = new MemorizeService(_data, () => _today);
        }
        #endregion

        #region TearDown - 만든 SO를 지움
        [TearDown]
        public void TearDown()
        {
            foreach (ScriptableObject so in _made) Object.DestroyImmediate(so);
            _made.Clear();
        }
        #endregion

        #region NewRunHasFirstDayChance - 새 판: 칸 11개가 비었고 첫날 기회가 있음
        [Test]
        public void NewRunHasFirstDayChance()
        {
            Assert.That(_memorize.SlotCount, Is.EqualTo(11));
            Assert.That(_memorize.HasChance, Is.True);
            Assert.That(_memorize.CanEdit, Is.True);
            Assert.That(_memorize.IsEditing, Is.False);
            for (int i = 0; i < _memorize.SlotCount; i++) Assert.That(_memorize.TryGet(i, out _, out _), Is.False);
        }
        #endregion

        #region MemorizeFillsFirstEmptyAndKeepsEditing - 처음 넣으면 기회를 쓰고 (오늘 기회 없음), 덮기 전까지 다음 빈 칸에 계속 넣음
        [Test]
        public void MemorizeFillsFirstEmptyAndKeepsEditing()
        {
            // 넣을 마법 둘
            SpellSO bolt = MakeSpell();
            SpellSO shield = MakeSpell();
            Assert.That(_memorize.Memorize(bolt, null), Is.EqualTo(MemorizeResult.Done));
            Assert.That(_memorize.HasChance, Is.False);
            Assert.That(_memorize.IsEditing, Is.True);
            Assert.That(_memorize.Memorize(shield, null), Is.EqualTo(MemorizeResult.Done));
            Assert.That(_memorize.TryGet(0, out SpellSO first, out _) && first == bolt, Is.True);
            Assert.That(_memorize.TryGet(1, out SpellSO second, out _) && second == shield, Is.True);
        }
        #endregion

        #region RuneSpellIsStoredAsRune - 룬 주문은 룬으로, 마법과 룬을 같이 주면 마법만 남김
        [Test]
        public void RuneSpellIsStoredAsRune()
        {
            // 룬 주문의 룬, 마법
            RuneSO fire = MakeRune();
            SpellSO bolt = MakeSpell();
            _memorize.Memorize(null, fire);
            _memorize.Memorize(bolt, fire);
            Assert.That(_memorize.TryGet(0, out SpellSO spell0, out RuneSO rune0), Is.True);
            Assert.That(spell0, Is.Null);
            Assert.That(rune0, Is.SameAs(fire));
            Assert.That(_memorize.TryGet(1, out SpellSO spell1, out RuneSO rune1), Is.True);
            Assert.That(spell1, Is.SameAs(bolt));
            Assert.That(rune1, Is.Null);
        }
        #endregion

        #region SameSpellOnlyOnce - 이미 넣은 주문은 다시 안 넣음 (룬 주문도)
        [Test]
        public void SameSpellOnlyOnce()
        {
            // 넣을 마법, 룬
            SpellSO bolt = MakeSpell();
            RuneSO fire = MakeRune();
            _memorize.Memorize(bolt, null);
            _memorize.Memorize(null, fire);
            Assert.That(_memorize.Memorize(bolt, null), Is.EqualTo(MemorizeResult.Duplicate));
            Assert.That(_memorize.Memorize(null, fire), Is.EqualTo(MemorizeResult.Duplicate));
        }
        #endregion

        #region FullSlotsRefuse - 칸 11개가 다 차면 안 넣음 (한 칸을 비우면 그 칸에 넣음)
        [Test]
        public void FullSlotsRefuse()
        {
            for (int i = 0; i < _memorize.SlotCount; i++) _memorize.Memorize(MakeSpell(), null);
            // 남는 마법
            SpellSO extra = MakeSpell();
            Assert.That(_memorize.Memorize(extra, null), Is.EqualTo(MemorizeResult.Full));
            Assert.That(_memorize.Clear(4), Is.True);
            Assert.That(_memorize.Memorize(extra, null), Is.EqualTo(MemorizeResult.Done));
            Assert.That(_memorize.TryGet(4, out SpellSO spell, out _) && spell == extra, Is.True);
        }
        #endregion

        #region ClosingEndsTheDay - 덮으면 바꾸기 끝: 그날은 더 못 바꿈 (넣기·비우기·자리 바꾸기)
        [Test]
        public void ClosingEndsTheDay()
        {
            _memorize.Memorize(MakeSpell(), null);
            _memorize.EndEditing();
            Assert.That(_memorize.CanEdit, Is.False);
            Assert.That(_memorize.Memorize(MakeSpell(), null), Is.EqualTo(MemorizeResult.NoChance));
            Assert.That(_memorize.Clear(0), Is.False);
            Assert.That(_memorize.Swap(0, 1), Is.False);
            Assert.That(_memorize.TryGet(0, out _, out _), Is.True);
        }
        #endregion

        #region OpeningWithoutChangeKeepsChance - 바꾸지 않고 덮으면 기회는 남음
        [Test]
        public void OpeningWithoutChangeKeepsChance()
        {
            _memorize.EndEditing();
            Assert.That(_memorize.HasChance, Is.True);
        }
        #endregion

        #region MovingOrEmptyingUsesTheChance - 넣지 않고 옮기거나 비우기만 해도 그날 기회를 쓰고, 덮을 때까지 계속 바꿈
        /// <param name="moves">옮기기로 시작하는지 (아니면 비우기)</param>
        [TestCase(true)]
        [TestCase(false)]
        public void MovingOrEmptyingUsesTheChance(bool moves)
        {
            _memorize.Memorize(MakeSpell(), null);
            _memorize.Memorize(MakeSpell(), null);
            _memorize.EndEditing();
            _today = 2;
            _memorize.GrantChance(2);
            Assert.That(moves ? _memorize.Swap(0, 5) : _memorize.Clear(0), Is.True);
            Assert.That(_memorize.HasChance, Is.False);
            Assert.That(_memorize.IsEditing, Is.True);
            Assert.That(_memorize.Clear(1), Is.True);
            _memorize.EndEditing();
            Assert.That(_memorize.CanEdit, Is.False);
        }
        #endregion

        #region UnusedChanceVanishesNextDay - 안 쓴 기회는 날이 바뀌면 사라지고, 자고 일어난 날 다시 생김
        [Test]
        public void UnusedChanceVanishesNextDay()
        {
            _today = 2;
            Assert.That(_memorize.HasChance, Is.False);
            Assert.That(_memorize.Memorize(MakeSpell(), null), Is.EqualTo(MemorizeResult.NoChance));
            _today = 3;
            _memorize.GrantChance(3);
            Assert.That(_memorize.HasChance, Is.True);
        }
        #endregion

        #region SwapMovesAndExchanges - 빈 칸으로 옮기기, 두 칸 바꾸기, 빈 칸에서는 못 옮김
        [Test]
        public void SwapMovesAndExchanges()
        {
            // 넣을 마법 둘
            SpellSO bolt = MakeSpell();
            SpellSO shield = MakeSpell();
            _memorize.Memorize(bolt, null);
            _memorize.Memorize(shield, null);
            Assert.That(_memorize.Swap(0, 10), Is.True);
            Assert.That(_memorize.TryGet(0, out _, out _), Is.False);
            Assert.That(_memorize.TryGet(10, out SpellSO moved, out _) && moved == bolt, Is.True);
            Assert.That(_memorize.Swap(1, 10), Is.True);
            Assert.That(_memorize.TryGet(1, out SpellSO a, out _) && a == bolt, Is.True);
            Assert.That(_memorize.TryGet(10, out SpellSO b, out _) && b == shield, Is.True);
            Assert.That(_memorize.Swap(0, 1), Is.False);
            Assert.That(_memorize.Swap(1, 11), Is.False);
        }
        #endregion

        #region ChangedIsRaised - 넣기·비우기·자리 바꾸기마다 알림, 실패하면 알림 없음
        [Test]
        public void ChangedIsRaised()
        {
            // 알림 수
            int changed = 0;
            _memorize.Changed += () => changed++;
            // 넣을 마법
            SpellSO bolt = MakeSpell();
            _memorize.Memorize(bolt, null);
            _memorize.Memorize(bolt, null);
            _memorize.Swap(0, 3);
            _memorize.Clear(3);
            _memorize.Clear(3);
            Assert.That(changed, Is.EqualTo(3));
        }
        #endregion

        #region MakeSpell - 시험용 다중 룬 마법 (참조만 비교)
        SpellSO MakeSpell()
        {
            // 만든 마법
            var spell = ScriptableObject.CreateInstance<SpellSO>();
            _made.Add(spell);
            return spell;
        }
        #endregion

        #region MakeRune - 시험용 룬 (참조만 비교)
        RuneSO MakeRune()
        {
            // 만든 룬
            var rune = ScriptableObject.CreateInstance<RuneSO>();
            _made.Add(rune);
            return rune;
        }
        #endregion
    }
}
