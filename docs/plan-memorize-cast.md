# Plan: 메모라이즈·시전 — 단축키 11칸(`` ` `` 1~9 0)·첫날과 자고 일어난 날 메모라이즈 기회(코덱스 메모라이즈 모드)·6시 칸 줄, 단축키 → HUD 양피지 → 칸마다 판정 → 대상 룬 조준(시간 제한 없음), 끝나는 법 넷, 마나(저절로 안 참·자거나 부활하면 가득·마나 회복 주문), F는 상호작용만

범위: 기획 메모라이즈·시전 결정 (단축키 11칸·자고 일어나 하루 한 번·코덱스 메모라이즈 모드(연습·메모라이즈·마법 발동 중 하나)·6시 칸·마나가 모자란 칸은 어둡고 양피지가 안 뜸·단축키 → 양피지 HUD·펼친 코덱스에서 단축키 = 덮고 시전·조준 = 대상 룬·시간 제한 없음·특정 물체는 목표가 있어야 나감·끝나는 법 넷(마나·갈무리)·양피지가 뜬 뒤 다른 단축키 막음·F는 누르는 순간 상호작용만, 결정 186~208) + plan-magic-circle이 넘긴 것 (조준 취소 때 마나·마나 저절로 안 참·`InteractDetector` F 짧게/꾹 나눔·`tutorial.combat.*`) + 사용자 답 (마나는 침대에서 자거나 죽었다가 깨어나거나(여관 침대·정문) 마나 회복 주문으로만 참(결정 209): 씬을 넘어도·숲에서 밤을 넘겨도 안 참, 첫날도 기회 1번, 마나 회복 주문을 이번에, Esc는 양피지 그리기·조준·마법 발동 그리기를 취소하지 않고 일시정지 메뉴, 그리기·조준·갈무리 동안 달리기(Shift)·앉기(Ctrl)도 막고 마나 회복을 풂, 같은 주문은 한 칸만, 전초기지에도 칸 줄이 보임(시전은 안 됨)). 범위 밖: 남의 코덱스 공부·계열 코덱스 (plan-codex-study), 레벨별 칸 수 (정할 때까지 11칸 다)·밖에서 자기 (여관 침대만), 물약·장비 마나, 유도·포물선 같은 비행 방식, 범위 크기·주문 목록 (주문 기획).

## 현행 분석 (`5d3508c` + plan-magic-circle 적용 뒤)

- 숲 시전 (`FieldCastController`): 손에 든 코덱스 '마법 발동'으로만 (`CodexController.MagicCast` → `FieldState.OnMagicCast` → `Accept`). 완성하면 3초 조준 (`AimSeconds`, 다 지나면 저절로 발사), 대상 룬과 상관없이 방향 조준 (조준 보정 = 시선 60m·가로 3.5m 안 적, `SpellEffectService.AimDirection`), 방호막만 바로. 조준 취소는 룬 수 × 1초 갈무리, 마나는 안 씀. 상호작용(F)은 갈무리 때만 막음
- 마나: `FieldCastController` 안 값 (`ManaMaxValue` 100, `ManaRegen` 초당 9 저절로 참). 숲에 들어올 때마다 가득, 전초기지엔 마나가 없음. 마나 회복 주문 없음
- HUD 그리기 칸 (숲 `Canvas/Hud/Draw`, `_showHint` 끔·`_resultSeconds` 1.4): 갈무리 글만 씀. 그리기 패드(`SpellDrawController`)는 마법진 안을 좌클릭해야 그리기 시작 (포인터 자리, 끝나면 포인터를 되돌림), 게임 시간이 멈추면(Esc·창) 그리던 것을 갈무리 없이 취소 (`Update`의 `Time.timeScale` 확인)
- 코덱스 모드 (`CodexController.PracticeMode`): 연습·마법 발동 둘, 메모라이즈 없음. 펼친 코덱스에서 그리는 중 Esc·C는 갈무리 없이 취소 (`HandsController.HandleCancel`, 책상은 `DeskService.HandleCancel`)
- 단축키: 없음. 입력 `Player/Previous`(1)·`Player/Next`(2)는 쓰는 곳 없음
- F (`InteractDetector`): 숲만 짧게(0.35초 미만) 눌렀다 뗄 때 상호작용 (`_tapOnRelease`, 숲 씬 Player override), 꾹 누르면 아무 일 없음
- 시작 주문: 없음 (캐릭터 생성은 룬만 익힘, `CharacterCreationState.StartRun`). 디버그 판(`RunEntry.CreateDebug`)은 도감 주문을 다 등록
- 튜토리얼: `tutorial.combat.*`는 F 꾹 시전·3초 조준·실패 벌칙 설명, `tutorial.draw.body`는 연습·마법 발동·'Esc도 취소'

---

## C# 변경

### `Assets/Scripts/Spell/Mana/ManaEntry.cs` (새 파일)

마나 판 데이터 (`RunEntry`가 들고 다녀 씬을 넘어도 그대로). 새 판은 가득.

```csharp
namespace Mage
{
    /// <summary>마나 판 데이터 (RunEntry가 씬을 넘어 들고 다님, ManaService만 만짐). 저절로 안 차고, 침대에서 자거나 죽었다 깨어나거나 마나 회복 주문으로만 참 (물약·장비는 나중)</summary>
    public sealed class ManaEntry
    {
        /// <summary>최대 마나 (v1: 100 + 마나 × 8, 마나 0. 임시)</summary>
        public const float Max = 100f;

        /// <summary>지금 마나 (새 판은 가득)</summary>
        public float Value { get; set; } = Max;
    }
}
```

### `Assets/Scripts/Spell/Mana/ManaService.cs` (새 파일)

마나 캡슐: 쓰기·채우기·가득. 저절로 안 참 (자고 일어나거나 죽었다 깨어나면 가득은 상태가, 마나 회복은 현장 시전이 부름). 마나가 안 드는 주문(마나 회복)은 0에서도 됨.

```csharp
using System;
using UnityEngine;

namespace Mage
{
    /// <summary>마나 캡슐 (MonoBehaviour 아님. 상태가 만들어 현장 시전·메모라이즈 칸에 넘김): 마나 판 데이터를 받아 쓰고 채움. 저절로 안 참 (자고 일어나거나 죽었다 깨어나면 가득은 상태가, 마나 회복 주문은 현장 시전이 부름). 씬을 나갔다 들어와도, 숲에서 밤을 넘겨도 그대로</summary>
    public sealed partial class ManaService
    {
        /// <summary>마나 판 데이터</summary>
        readonly ManaEntry _data;

        /// <summary>지금 마나</summary>
        public float Value => _data.Value;

        /// <summary>최대 마나</summary>
        public float Max => ManaEntry.Max;

        /// <summary>가득 찼는지</summary>
        public bool IsFull => _data.Value >= ManaEntry.Max;

        #region ManaService - 마나 판 데이터를 받음
        /// <param name="data">마나 판 데이터</param>
        public ManaService(ManaEntry data) => _data = data ?? throw new ArgumentNullException(nameof(data));
        #endregion

        #region CanAfford - 이만큼 쓸 수 있는지 (0 이하면 늘 됨: 마나 회복은 마나가 0이어도 뜸)
        /// <param name="cost">쓸 마나</param>
        public bool CanAfford(float cost) => cost <= 0f || _data.Value >= cost;
        #endregion

        #region Spend - 마나를 씀 (0 밑으로는 안 내려감)
        /// <param name="cost">쓸 마나</param>
        public void Spend(float cost) => _data.Value = Mathf.Max(0f, _data.Value - Mathf.Max(0f, cost));
        #endregion

        #region Gain - 마나를 채움 (최대까지)
        /// <param name="amount">채울 마나</param>
        public void Gain(float amount) => _data.Value = Mathf.Min(ManaEntry.Max, _data.Value + Mathf.Max(0f, amount));
        #endregion

        #region Refill - 마나를 가득 채움 (침대에서 자고 일어남·죽었다가 깨어남)
        public void Refill() => _data.Value = ManaEntry.Max;
        #endregion
    }
}
```

### `Assets/Scripts/Spell/Mana/ManaService.Debug.cs` (새 파일)

디버그 패널 '마나 > 마나' (0 ~ 최대).

```csharp
#if UNITY_EDITOR
using UnityEngine;

namespace Mage
{
    /// <summary>마나 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 지금 마나 (자기 데이터만 씀)</summary>
    public sealed partial class ManaService
    {
        #region DebugMana - 지금 마나 (넣으면 0 ~ 최대로 자름)
        [DebugControl("마나", "마나")]
        float DebugMana
        {
            get => _data.Value;
            set => _data.Value = Mathf.Clamp(value, 0f, ManaEntry.Max);
        }
        #endregion
    }
}
#endif
```

### `Assets/Scripts/Spell/Memorize/MemorizeEntry.cs` (새 파일)

단축키 칸 11개 (칸마다 다중 룬 마법이나 룬 주문의 룬) + 기회가 있는 날 (새 판 1 = 첫날 기회).

```csharp
namespace Mage
{
    /// <summary>메모라이즈 판 데이터 (RunEntry가 씬을 넘어 들고 다님, MemorizeService만 만짐): 단축키 칸 11개 (칸마다 다중 룬 마법이나 룬 주문의 룬 중 하나, 빈 칸은 둘 다 null)와 메모라이즈 기회가 있는 날</summary>
    public sealed class MemorizeEntry
    {
        /// <summary>단축키 칸 수 (` 1~9 0. 레벨별 칸 수를 정할 때까지 11칸 다)</summary>
        public const int SlotCount = 11;

        /// <summary>칸마다 다중 룬 마법 (룬 주문·빈 칸이면 null)</summary>
        public SpellSO[] Spells { get; } = new SpellSO[SlotCount];

        /// <summary>칸마다 룬 주문의 룬 (다중 룬 마법·빈 칸이면 null)</summary>
        public RuneSO[] Runes { get; } = new RuneSO[SlotCount];

        /// <summary>메모라이즈 기회가 있는 날 (자고 일어난 날. 0이면 없음. 새 판은 첫날 기회)</summary>
        public int ChanceDay { get; set; } = 1;
    }
}
```

### `Assets/Scripts/Spell/Memorize/MemorizeService.cs` (새 파일)

메모라이즈 캡슐과 결과. 그린 주문은 빈 칸 맨 앞에, 같은 주문은 한 칸만, 칸이 다 차면 안 넣음. 처음 바꾸면(넣기·비우기·자리 바꾸기) 그날 기회를 쓰고 코덱스를 덮을 때까지(`EndEditing`) 계속 바꿈. 기회는 그날만 (날이 바뀌면 사라짐), 자고 일어나면 상태가 `GrantChance`. 결과 토스트 키는 `ResultKey`.

```csharp
using System;

namespace Mage
{
    /// <summary>메모라이즈 결과</summary>
    public enum MemorizeResult
    {
        /// <summary>빈 칸 맨 앞에 넣음</summary>
        Done,

        /// <summary>칸이 다 참 (한 칸을 비워야 함)</summary>
        Full,

        /// <summary>이미 메모라이즈한 주문</summary>
        Duplicate,

        /// <summary>오늘 메모라이즈 기회가 없음</summary>
        NoChance,
    }

    /// <summary>메모라이즈 캡슐 (MonoBehaviour 아님. 상태가 만들어 메모라이즈 칸 줄에 넘김): 단축키 칸 11개에 주문을 넣고 빼고 자리를 바꿈. 자고 일어나면 그날 기회 1번 (상태가 GrantChance, 새 판은 첫날 기회), 칸을 처음 바꾸면 기회를 쓰고 코덱스를 덮을 때까지 계속 바꿀 수 있음 (상태가 EndEditing). 그날이 지나면 안 쓴 기회는 사라짐. 같은 주문은 한 칸에만</summary>
    public sealed partial class MemorizeService
    {
        /// <summary>메모라이즈 판 데이터</summary>
        readonly MemorizeEntry _data;

        /// <summary>오늘 날짜를 묻는 함수 (기회가 오늘 것인지)</summary>
        readonly Func<int> _today;

        /// <summary>기회를 써서 칸을 바꾸는 중인지 (코덱스를 덮으면 끝)</summary>
        bool _editing;

        /// <summary>칸 수</summary>
        public int SlotCount => MemorizeEntry.SlotCount;

        /// <summary>오늘 안 쓴 기회가 있는지</summary>
        public bool HasChance => _data.ChanceDay > 0 && _data.ChanceDay == _today();

        /// <summary>기회를 써서 칸을 바꾸는 중인지</summary>
        public bool IsEditing => _editing;

        /// <summary>지금 칸을 바꿀 수 있는지 (바꾸는 중이거나 오늘 기회가 있음)</summary>
        public bool CanEdit => _editing || HasChance;

        /// <summary>칸이 바뀜 (넣기·비우기·자리 바꾸기). 메모라이즈 칸 줄이 다시 그림</summary>
        public event Action Changed;

        #region MemorizeService - 메모라이즈 판 데이터와 오늘 날짜를 묻는 함수를 받음
        /// <param name="data">메모라이즈 판 데이터</param>
        /// <param name="today">오늘 날짜를 묻는 함수 (1일부터)</param>
        public MemorizeService(MemorizeEntry data, Func<int> today)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _today = today ?? throw new ArgumentNullException(nameof(today));
        }
        #endregion

        #region TryGet - 칸의 주문 (다중 룬 마법이나 룬 주문의 룬 중 하나). 빈 칸이나 칸 밖이면 false
        /// <param name="index">칸 번호 (0 = `, 1~9 = 1~9, 10 = 0)</param>
        /// <param name="spell">칸의 다중 룬 마법 (룬 주문·빈 칸이면 null)</param>
        /// <param name="rune">칸의 룬 주문의 룬 (다중 룬 마법·빈 칸이면 null)</param>
        public bool TryGet(int index, out SpellSO spell, out RuneSO rune)
        {
            spell = null;
            rune = null;
            if (index < 0 || index >= MemorizeEntry.SlotCount) return false;
            spell = _data.Spells[index];
            rune = _data.Runes[index];
            return spell != null || rune != null;
        }
        #endregion

        #region Memorize - 그린 주문을 빈 칸 맨 앞에 넣음 (처음 바꾸면 기회를 씀). 기회가 없거나 이미 넣었거나 칸이 다 찼으면 안 넣고 그 까닭
        /// <param name="spell">그린 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">그린 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        public MemorizeResult Memorize(SpellSO spell, RuneSO rune)
        {
            if (spell == null && rune == null) throw new ArgumentException("메모라이즈할 주문이 없음");
            if (!CanEdit) return MemorizeResult.NoChance;
            if (IndexOf(spell, rune) >= 0) return MemorizeResult.Duplicate;
            // 빈 칸 맨 앞
            int empty = IndexOf(null, null);
            if (empty < 0) return MemorizeResult.Full;
            UseChance();
            _data.Spells[empty] = spell;
            _data.Runes[empty] = spell != null ? null : rune;
            Changed?.Invoke();
            return MemorizeResult.Done;
        }
        #endregion

        #region Clear - 칸을 비움 (메모라이즈 취소, 처음 바꾸면 기회를 씀). 바꿀 수 없거나 빈 칸이면 false
        /// <param name="index">비울 칸 번호</param>
        public bool Clear(int index)
        {
            if (!CanEdit || !TryGet(index, out _, out _)) return false;
            UseChance();
            _data.Spells[index] = null;
            _data.Runes[index] = null;
            Changed?.Invoke();
            return true;
        }
        #endregion

        #region Swap - 두 칸 자리를 바꿈 (빈 칸으로 옮기기도, 처음 바꾸면 기회를 씀). 바꿀 수 없거나 같은 칸·칸 밖·옮길 칸이 비었으면 false
        /// <param name="from">옮길 칸 번호</param>
        /// <param name="to">놓을 칸 번호</param>
        public bool Swap(int from, int to)
        {
            if (!CanEdit || from == to || to < 0 || to >= MemorizeEntry.SlotCount || !TryGet(from, out _, out _)) return false;
            UseChance();
            (_data.Spells[from], _data.Spells[to]) = (_data.Spells[to], _data.Spells[from]);
            (_data.Runes[from], _data.Runes[to]) = (_data.Runes[to], _data.Runes[from]);
            Changed?.Invoke();
            return true;
        }
        #endregion

        #region ResultKey - 메모라이즈 결과 토스트 키 (Codex 테이블, {0} 주문 이름. 상태가 토스트를 띄움)
        /// <param name="result">메모라이즈 결과</param>
        public static string ResultKey(MemorizeResult result) => result switch
        {
            MemorizeResult.Done => "codex.memorize.done",
            MemorizeResult.Full => "codex.memorize.full",
            MemorizeResult.Duplicate => "codex.memorize.duplicate",
            _ => "codex.memorize.no_chance",
        };
        #endregion

        #region GrantChance - 자고 일어난 날 기회 1번 (안 쓴 어제 기회는 사라짐)
        /// <param name="day">자고 일어난 날</param>
        public void GrantChance(int day) => _data.ChanceDay = day;
        #endregion

        #region EndEditing - 코덱스를 덮음: 바꾸기를 끝냄 (기회를 썼으면 오늘은 더 못 바꿈)
        public void EndEditing() => _editing = false;
        #endregion

        #region UseChance - 처음 바꿀 때 오늘 기회를 쓰고 바꾸는 중으로 (이미 바꾸는 중이면 그대로)
        void UseChance()
        {
            if (_editing) return;
            _editing = true;
            _data.ChanceDay = 0;
        }
        #endregion

        #region IndexOf - 그 주문이 든 칸 번호 (둘 다 null이면 빈 칸 맨 앞). 없으면 -1
        /// <param name="spell">다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">룬 주문의 룬 (다중 룬 마법이면 무시)</param>
        int IndexOf(SpellSO spell, RuneSO rune)
        {
            // 칸에 든 룬 (다중 룬 마법이면 비움)
            RuneSO stored = spell != null ? null : rune;
            for (int i = 0; i < MemorizeEntry.SlotCount; i++)
                if (_data.Spells[i] == spell && _data.Runes[i] == stored) return i;
            return -1;
        }
        #endregion
    }
}
```

### `Assets/Scripts/Spell/Memorize/MemorizeService.Debug.cs` (새 파일)

디버그 패널 '메모라이즈 > 오늘 기회·칸·칸 다 비우기'.

```csharp
#if UNITY_EDITOR
using System;
using System.Text;

namespace Mage
{
    /// <summary>메모라이즈 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 오늘 기회, 칸 목록, 칸 다 비우기 (자기 데이터와 받은 날짜 함수만 씀)</summary>
    public sealed partial class MemorizeService
    {
        #region DebugChance - 오늘 안 쓴 기회가 있는지 (켜면 오늘 기회, 끄면 없앰. 바꾸는 중은 그대로)
        [DebugControl("메모라이즈", "오늘 기회")]
        bool DebugChance
        {
            get => HasChance;
            set => _data.ChanceDay = value ? _today() : 0;
        }
        #endregion

        #region DebugSlots - 칸 목록 ("1 마나 탄 · 2 - …", 키 차례)
        [DebugControl("메모라이즈", "칸")]
        string DebugSlots
        {
            get
            {
                // 칸 목록 글
                var text = new StringBuilder();
                for (int i = 0; i < MemorizeEntry.SlotCount; i++)
                {
                    if (i > 0) text.Append(" · ");
                    text.Append(i == 0 ? "`" : (i % 10).ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(' ');
                    if (_data.Spells[i] != null) text.Append(_data.Spells[i].Id);
                    else if (_data.Runes[i] != null) text.Append(_data.Runes[i].Id);
                    else text.Append('-');
                }
                return text.ToString();
            }
        }
        #endregion

        #region DebugClearAll - 칸을 다 비움 (기회와 상관없이)
        [DebugControl("메모라이즈", "칸 다 비우기")]
        string DebugClearAll()
        {
            Array.Clear(_data.Spells, 0, MemorizeEntry.SlotCount);
            Array.Clear(_data.Runes, 0, MemorizeEntry.SlotCount);
            Changed?.Invoke();
            return "칸 11개를 비움";
        }
        #endregion
    }
}
#endif
```

### `Assets/Scripts/Spell/Memorize/MemorizeSlotHandler.cs` (새 파일)

칸 하나의 입력 (EventSystem): 좌클릭으로 끌어 다른 칸에 놓기, 우클릭. 알림만 냄.

```csharp
using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Mage
{
    /// <summary>메모라이즈 칸 하나의 입력 (EventSystem): 좌클릭으로 끌어 다른 칸에 놓기, 우클릭. 알림만 내고 칸 줄(MemorizeBarController)이 받아 바꿀 수 있을 때만 메모라이즈 캡슐에 넣음</summary>
    public sealed class MemorizeSlotHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerClickHandler
    {
        /// <summary>칸 번호 (칸 줄이 만들 때 넣음)</summary>
        public int Index { get; set; }

        /// <summary>좌클릭으로 끌기 시작 (칸 번호)</summary>
        public event Action<int> DragStarted;

        /// <summary>끌기 끝 (놓은 곳과 상관없이)</summary>
        public event Action DragEnded;

        /// <summary>다른 칸을 끌어다 이 칸에 놓음 (끈 칸 번호, 이 칸 번호)</summary>
        public event Action<int, int> Dropped;

        /// <summary>우클릭 (칸 번호)</summary>
        public event Action<int> RightClicked;

        #region OnBeginDrag - 좌클릭 끌기 시작 알림
        /// <param name="eventData">포인터 정보 (누른 버튼)</param>
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) DragStarted?.Invoke(Index);
        }
        #endregion

        #region OnDrag - 끄는 중 (끌기와 놓기를 받으려면 있어야 함. 모습은 칸 줄이 흐림으로)
        /// <param name="eventData">포인터 정보 (안 씀)</param>
        public void OnDrag(PointerEventData eventData)
        {
        }
        #endregion

        #region OnEndDrag - 끌기 끝 알림
        /// <param name="eventData">포인터 정보 (안 씀)</param>
        public void OnEndDrag(PointerEventData eventData) => DragEnded?.Invoke();
        #endregion

        #region OnDrop - 다른 칸을 좌클릭으로 끌어다 이 칸에 놓음 (끈 칸이 메모라이즈 칸일 때만)
        /// <param name="eventData">포인터 정보 (끈 물체·누른 버튼)</param>
        public void OnDrop(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || eventData.pointerDrag == null) return;
            if (!eventData.pointerDrag.TryGetComponent(out MemorizeSlotHandler from) || from == this) return;
            Dropped?.Invoke(from.Index, Index);
        }
        #endregion

        #region OnPointerClick - 우클릭 알림
        /// <param name="eventData">포인터 정보 (누른 버튼)</param>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Right) RightClicked?.Invoke(Index);
        }
        #endregion
    }
}
```

### `Assets/Scripts/Spell/Memorize/MemorizeSlotView.cs` (새 파일)

`MemorizeSlot.prefab` 루트 참조.

```csharp
using UnityEngine;
using UnityEngine.Localization.Components;

namespace Mage
{
    /// <summary>메모라이즈 칸 하나 참조 (MemorizeSlot.prefab 루트): 단축키 글, 주문 이름, 마나 모자람 어둠, 양피지·조준 중 테두리, 바꿀 수 있을 때 테두리, 끄는 동안 흐림, 칸 입력</summary>
    public sealed class MemorizeSlotView : MonoBehaviour
    {
        /// <summary>단축키 글 (Codex/codex.memorize.key, 왼쪽 위. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _key;

        /// <summary>주문 이름 (빈 칸이면 숨김. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _name;

        /// <summary>마나가 모자랄 때 덮는 어둠 (인스펙터에서만 연결)</summary>
        [SerializeField] GameObject _dim;

        /// <summary>양피지·조준 중인 칸 테두리 (인스펙터에서만 연결)</summary>
        [SerializeField] GameObject _active;

        /// <summary>칸을 바꿀 수 있을 때 테두리 (인스펙터에서만 연결)</summary>
        [SerializeField] GameObject _editable;

        /// <summary>칸 투명도 (끄는 동안 흐림. 인스펙터에서만 연결)</summary>
        [SerializeField] CanvasGroup _group;

        /// <summary>칸 입력 (같은 물체. 인스펙터에서만 연결)</summary>
        [SerializeField] MemorizeSlotHandler _handler;

        /// <summary>단축키 글</summary>
        public LocalizeStringEvent Key => _key;

        /// <summary>주문 이름</summary>
        public LocalizeStringEvent Name => _name;

        /// <summary>마나 모자람 어둠</summary>
        public GameObject Dim => _dim;

        /// <summary>양피지·조준 중 테두리</summary>
        public GameObject Active => _active;

        /// <summary>바꿀 수 있을 때 테두리</summary>
        public GameObject Editable => _editable;

        /// <summary>칸 투명도</summary>
        public CanvasGroup Group => _group;

        /// <summary>칸 입력</summary>
        public MemorizeSlotHandler Handler => _handler;
    }
}
```

### `Assets/Scripts/Spell/Memorize/MemorizeBarView.cs` (새 파일)

`MemorizeBar.prefab` 루트 참조.

```csharp
using UnityEngine;
using UnityEngine.Localization.Components;

namespace Mage
{
    /// <summary>메모라이즈 칸 줄 참조 (MemorizeBar.prefab 루트. 숲은 Canvas/Hud, 전초기지는 Canvas 바로 아래): 칸을 넣을 자리, 칸 프리팹, 칸 위 기회 글</summary>
    public sealed class MemorizeBarView : MonoBehaviour
    {
        /// <summary>칸을 넣을 자리 (HorizontalLayoutGroup. 인스펙터에서만 연결)</summary>
        [SerializeField] RectTransform _slots;

        /// <summary>칸 프리팹 (MemorizeSlot.prefab. 인스펙터에서만 연결)</summary>
        [SerializeField] MemorizeSlotView _slotPrefab;

        /// <summary>칸 위 기회 글 (Codex/codex.memorize.chance·chance_edit·editing. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _chanceText;

        /// <summary>칸을 넣을 자리</summary>
        public RectTransform Slots => _slots;

        /// <summary>칸 프리팹</summary>
        public MemorizeSlotView SlotPrefab => _slotPrefab;

        /// <summary>기회 글</summary>
        public LocalizeStringEvent ChanceText => _chanceText;
    }
}
```

### `Assets/Scripts/Spell/Memorize/MemorizeBarController.cs` (새 파일)

칸 줄: 칸 11개를 한 번 만들고 키(`Player/Memorize` 바인딩 이름)·주문 이름, 마나가 모자란 칸 어둠, 시전 중 칸 테두리, 메모라이즈 모드로 펼친 동안 바꾸기 테두리·끌어 옮기기·우클릭 비우기, 칸 위 기회 글. 메모라이즈·마나 캡슐은 상태가 `Bind`로 넘김.

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>메모라이즈 칸 줄 (화면 가운데 아래 6시. 숲 HUD·전초기지 캔버스, 코덱스를 펼쳐도 보임): 칸 11개에 단축키와 주문 이름을 보이고, 마나가 모자란 칸은 어둡게 (마나 회복처럼 마나가 안 드는 주문은 안 어두움), 양피지·조준 중인 칸은 테두리 (상태가 SetActive). 코덱스를 메모라이즈 모드로 펼친 동안(상태가 SetEditMode) 바꿀 수 있으면 칸마다 바꾸기 테두리, 칸을 끌어 다른 칸에 놓으면 자리를 바꾸고 우클릭하면 비움 (메모라이즈 캡슐로, 처음 바꾸면 기회를 씀). 칸 위 기회 글: 오늘 기회·바꾸면 씀·바꾸는 중. 칸은 메모라이즈 캡슐 알림으로, 어둠·기회 글·바꾸기 테두리는 매 프레임 보고 바뀔 때만 다시 씀</summary>
    public sealed class MemorizeBarController : MonoBehaviour
    {
        /// <summary>단축키 입력 액션 경로 (전역 액션, ` 1~9 0. 칸 순서 = 바인딩 순서. 여기선 키 이름만 읽음)</summary>
        const string MemorizeActionPath = "Player/Memorize";

        /// <summary>끌고 있는 칸 투명도</summary>
        const float DraggingAlpha = 0.4f;

        /// <summary>칸 단축키 글 키 ({0} 키 이름)</summary>
        const string KeyKey = "codex.memorize.key";

        /// <summary>룬 주문 이름 키 ({0} 룬 이름)</summary>
        const string RuneSpellKey = "codex.rune_spell";

        /// <summary>기회 글: 오늘 기회가 있음</summary>
        const string ChanceKey = "codex.memorize.chance";

        /// <summary>기회 글: 메모라이즈 모드, 칸을 바꾸면 기회를 씀</summary>
        const string ChanceEditKey = "codex.memorize.chance_edit";

        /// <summary>기회 글: 기회를 써서 바꾸는 중</summary>
        const string EditingKey = "codex.memorize.editing";

        /// <summary>코덱스 문구 테이블</summary>
        static readonly TableReference Table = "Codex";

        /// <summary>같은 줄의 참조 (인스펙터에서만 연결)</summary>
        [SerializeField] MemorizeBarView _view;

        /// <summary>만든 칸 (칸 번호 순서)</summary>
        readonly List<MemorizeSlotView> _slots = new();

        /// <summary>칸마다 지금 어둡게 보이는지 (바뀔 때만 다시 씀)</summary>
        readonly List<bool> _dimShown = new();

        /// <summary>메모라이즈 캡슐 (Bind ~ Unbind. 없으면 null)</summary>
        MemorizeService _memorize;

        /// <summary>마나 캡슐 (Bind ~ Unbind. 없으면 null)</summary>
        ManaService _mana;

        /// <summary>코덱스를 메모라이즈 모드로 펼친 중인지 (상태가 넣음)</summary>
        bool _editMode;

        /// <summary>지금 바꾸기 테두리를 보이는지 (바뀔 때만 다시 씀)</summary>
        bool _editableShown;

        /// <summary>양피지·조준 중인 칸 (없으면 -1. 상태가 넣음)</summary>
        int _active = -1;

        /// <summary>끌고 있는 칸 (없으면 -1)</summary>
        int _dragging = -1;

        /// <summary>지금 보이는 기회 글 키 (숨겼으면 null)</summary>
        string _chanceShown;

        /// <summary>지금 칸을 바꿀 수 있는지 (메모라이즈 모드이고 오늘 기회가 있거나 바꾸는 중)</summary>
        bool CanEditNow => _editMode && _memorize != null && _memorize.CanEdit;

        #region Bind - 메모라이즈·마나 캡슐을 받아 (처음이면 칸을 만들고) 칸 알림을 구독하고 다 그림. 바꾸기·시전 표시는 끈 채 (씬이 준비될 때 상태가 부름)
        /// <param name="memorize">메모라이즈 캡슐</param>
        /// <param name="mana">마나 캡슐 (칸 어둠)</param>
        public void Bind(MemorizeService memorize, ManaService mana)
        {
            if (_view == null || _view.Slots == null || _view.SlotPrefab == null || _view.ChanceText == null)
            {
                Debug.LogError("[Memorize] MemorizeBarView·칸 자리·칸 프리팹·기회 글 연결 안 됨", this);
                return;
            }
            Unbind();
            _memorize = memorize ?? throw new ArgumentNullException(nameof(memorize));
            _mana = mana ?? throw new ArgumentNullException(nameof(mana));
            if (_slots.Count == 0) BuildSlots();
            _editMode = false;
            _active = -1;
            _dragging = -1;
            _chanceShown = null;
            _view.ChanceText.gameObject.SetActive(false);
            _memorize.Changed += Refresh;
            Refresh();
        }
        #endregion

        #region Unbind - 칸 알림 구독 해제, 캡슐을 놓음 (상태를 나갈 때)
        public void Unbind()
        {
            if (_memorize != null) _memorize.Changed -= Refresh;
            _memorize = null;
            _mana = null;
        }
        #endregion

        #region SetEditMode - 코덱스를 메모라이즈 모드로 펼쳤는지 (상태가 코덱스 알림을 받아 넣음): 바꾸기 테두리·기회 글을 맞춤, 끄던 칸은 놓음
        /// <param name="on">메모라이즈 모드로 펼쳤는지</param>
        public void SetEditMode(bool on)
        {
            _editMode = on;
            _dragging = -1;
            if (_memorize == null) return;
            RefreshMarks();
            RefreshChance();
        }
        #endregion

        #region SetActive - 양피지·조준 중인 칸 테두리 (상태가 단축키로 시전을 시작하면 그 칸, 끝나면 -1)
        /// <param name="index">칸 번호 (없으면 -1)</param>
        public void SetActive(int index)
        {
            _active = index;
            if (_memorize != null) RefreshMarks();
        }
        #endregion

        #region Update - 받은 캡슐이 있으면 칸 어둠(마나)·기회 글(날이 바뀌면 사라짐)·바꾸기 테두리를 바뀔 때만 다시 씀
        void Update()
        {
            if (_memorize == null) return;
            RefreshDim(false);
            RefreshChance();
            if (CanEditNow != _editableShown) RefreshMarks();
        }
        #endregion

        #region OnDestroy - 씬이 내려가면 구독 해제
        void OnDestroy() => Unbind();
        #endregion

        #region BuildSlots - 칸을 칸 수만큼 만들고 입력 알림을 받음, 단축키 글은 바인딩 이름 (칸과 같이 지워져 구독 해제 안 함)
        void BuildSlots()
        {
            // 단축키 액션 (키 이름. 없으면 빈 글)
            InputAction action = InputSystem.actions.FindAction(MemorizeActionPath);
            if (action == null) Debug.LogError($"[Memorize] {MemorizeActionPath} 액션 없음");
            for (int i = 0; i < _memorize.SlotCount; i++)
            {
                // 만든 칸
                MemorizeSlotView slot = Instantiate(_view.SlotPrefab, _view.Slots);
                slot.Handler.Index = i;
                slot.Handler.DragStarted += OnDragStarted;
                slot.Handler.DragEnded += OnDragEnded;
                slot.Handler.Dropped += OnDropped;
                slot.Handler.RightClicked += OnRightClicked;
                // 이 칸 키 이름 (바인딩이 모자라면 빈 글)
                string key = action != null && i < action.bindings.Count ? action.GetBindingDisplayString(i) : string.Empty;
                SetText(slot.Key, Table, KeyKey, key);
                _slots.Add(slot);
                _dimShown.Add(false);
            }
        }
        #endregion

        #region Refresh - 칸마다 주문 이름(빈 칸은 숨김)·어둠·테두리·기회 글을 다 다시 씀 (메모라이즈 캡슐 알림)
        void Refresh()
        {
            if (_memorize == null) return;
            for (int i = 0; i < _slots.Count; i++)
            {
                // 이 칸
                MemorizeSlotView slot = _slots[i];
                // 칸에 주문이 있는지
                bool has = _memorize.TryGet(i, out SpellSO spell, out RuneSO rune);
                slot.Name.gameObject.SetActive(has);
                if (spell != null) SetText(slot.Name, spell.Name);
                else if (rune != null) SetText(slot.Name, Table, RuneSpellKey, rune.Name.GetLocalizedString());
            }
            RefreshDim(true);
            RefreshMarks();
            RefreshChance();
        }
        #endregion

        #region RefreshDim - 마나가 모자란 칸을 어둡게 (빈 칸·마나가 안 드는 주문은 안 어두움). force가 아니면 바뀐 칸만
        /// <param name="force">다 다시 쓸지</param>
        void RefreshDim(bool force)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                // 어둡게 할지
                bool dim = _memorize.TryGet(i, out SpellSO spell, out RuneSO rune) && !_mana.CanAfford(spell != null ? spell.ManaCost : rune.SoloManaCost);
                if (!force && dim == _dimShown[i]) continue;
                _dimShown[i] = dim;
                _slots[i].Dim.SetActive(dim);
            }
        }
        #endregion

        #region RefreshMarks - 시전 중 칸 테두리, 바꿀 수 있으면 바꾸기 테두리, 끄는 칸은 흐리게
        void RefreshMarks()
        {
            _editableShown = CanEditNow;
            for (int i = 0; i < _slots.Count; i++)
            {
                // 이 칸
                MemorizeSlotView slot = _slots[i];
                slot.Active.SetActive(i == _active);
                slot.Editable.SetActive(_editableShown);
                slot.Group.alpha = i == _dragging ? DraggingAlpha : 1f;
            }
        }
        #endregion

        #region RefreshChance - 칸 위 기회 글: 바꾸는 중 > (오늘 기회가 있으면) 메모라이즈 모드면 '바꾸면 씀', 아니면 '오늘 기회' > 숨김. 바뀔 때만 다시 씀
        void RefreshChance()
        {
            // 보일 기회 글 키 (없으면 숨김)
            string key = _memorize.IsEditing ? EditingKey : !_memorize.HasChance ? null : _editMode ? ChanceEditKey : ChanceKey;
            if (key == _chanceShown) return;
            _chanceShown = key;
            _view.ChanceText.gameObject.SetActive(key != null);
            if (key != null) SetText(_view.ChanceText, Table, key);
        }
        #endregion

        #region OnDragStarted - 칸을 끌기 시작: 바꿀 수 있고 주문이 든 칸이면 흐리게
        /// <param name="index">끈 칸 번호</param>
        void OnDragStarted(int index)
        {
            if (!CanEditNow || !_memorize.TryGet(index, out _, out _)) return;
            _dragging = index;
            RefreshMarks();
        }
        #endregion

        #region OnDragEnded - 끌기 끝: 흐린 칸을 되돌림
        void OnDragEnded()
        {
            if (_dragging < 0) return;
            _dragging = -1;
            if (_memorize != null) RefreshMarks();
        }
        #endregion

        #region OnDropped - 끈 칸을 이 칸에 놓음: 바꿀 수 있으면 두 칸 자리를 바꿈 (메모라이즈 캡슐 알림으로 다시 그림)
        /// <param name="from">끈 칸 번호</param>
        /// <param name="to">놓은 칸 번호</param>
        void OnDropped(int from, int to)
        {
            if (CanEditNow) _memorize.Swap(from, to);
        }
        #endregion

        #region OnRightClicked - 칸을 우클릭: 바꿀 수 있으면 비움 (메모라이즈 취소)
        /// <param name="index">우클릭한 칸 번호</param>
        void OnRightClicked(int index)
        {
            if (CanEditNow) _memorize.Clear(index);
        }
        #endregion

        #region SetText - 글자에 테이블 키·자리 값을 넣고 다시 읽음
        /// <param name="text">넣을 글자</param>
        /// <param name="table">문구 테이블</param>
        /// <param name="key">문구 키</param>
        /// <param name="args">자리 값 (없으면 비움)</param>
        static void SetText(LocalizeStringEvent text, TableReference table, string key, params object[] args)
        {
            // 글자의 String Reference
            var reference = text.StringReference;
            reference.Arguments = args != null && args.Length > 0 ? args : null;
            reference.SetReference(table, key);
            text.RefreshString();
        }
        #endregion

        #region SetText - 글자에 SO의 LocalizedString 테이블·키를 넣음 (SO 쪽은 읽기만, 자리 값 비움)
        /// <param name="text">넣을 글자</param>
        /// <param name="source">SO의 이름</param>
        static void SetText(LocalizeStringEvent text, LocalizedString source)
        {
            // 글자의 String Reference
            var reference = text.StringReference;
            reference.Arguments = null;
            reference.SetReference(source.TableReference, source.TableEntryReference);
            text.RefreshString();
        }
        #endregion
    }
}
```

### `Assets/Scripts/Field/Cast/SpellAimCalculator.cs` (새 파일)

대상 룬 → 조준 단계: 없음 = 방향, 특정 물체 = 목표, 좌표 = 자리, 범위 = 범위 자리, 둘이면 물체 먼저, 자신뿐이면 조준 없음. 주문 룬 목록만 봄 (결합 룬 재료 안은 안 셈: 방호막 = 필드·속도·감소·자신은 바로).

```csharp
using System;
using System.Collections.Generic;

namespace Mage
{
    /// <summary>조준 단계 (주문의 대상 룬이 정함)</summary>
    public enum SpellAimStep
    {
        /// <summary>날릴 방향 (대상 룬 없음): 시선 방향, 조준 보정 대상이 있으면 그 겨눌 점</summary>
        Direction,

        /// <summary>목표 하나 (특정 물체): 목표가 있어야 나감</summary>
        Target,

        /// <summary>땅의 한 자리 (좌표)</summary>
        Point,

        /// <summary>범위를 놓을 자리 (범위)</summary>
        Area,
    }

    /// <summary>주문 룬으로 조준 단계를 정함 (static): 특정 물체 → 목표, 좌표 → 자리, 범위 → 범위 자리 차례 (둘이면 물체를 먼저 고르고 자리), 대상 룬이 없으면 방향, 대상 룬이 자신뿐이면 조준 없음 (바로 나감). 주문 룬 목록만 봄 (결합 룬 재료 안의 대상 룬은 안 셈: 필드 = 좌표 + 확산이어도 자리 조준 아님)</summary>
    public static class SpellAimCalculator
    {
        /// <summary>자신 룬 id</summary>
        const string SelfId = "self";

        /// <summary>특정 물체 룬 id</summary>
        const string TargetId = "target";

        /// <summary>좌표 룬 id</summary>
        const string CoordinateId = "coordinate";

        /// <summary>범위 룬 id</summary>
        const string AreaId = "area";

        #region Steps - 조준 단계 차례 (목표 → 자리 → 범위 자리). 대상 룬이 없으면 [방향], 자신뿐이면 빈 목록 (바로 나감)
        /// <param name="runes">주문 룬 (룬 주문이면 그 룬 하나)</param>
        public static List<SpellAimStep> Steps(IReadOnlyList<RuneSO> runes)
        {
            if (runes == null) throw new ArgumentNullException(nameof(runes));
            // 조준 단계
            var steps = new List<SpellAimStep>();
            if (Has(runes, TargetId)) steps.Add(SpellAimStep.Target);
            if (Has(runes, CoordinateId)) steps.Add(SpellAimStep.Point);
            if (Has(runes, AreaId)) steps.Add(SpellAimStep.Area);
            if (steps.Count == 0 && !Has(runes, SelfId)) steps.Add(SpellAimStep.Direction);
            return steps;
        }
        #endregion

        #region Has - 주문 룬에 그 id 룬이 있는지 (Ordinal)
        /// <param name="runes">주문 룬</param>
        /// <param name="id">룬 id</param>
        static bool Has(IReadOnlyList<RuneSO> runes, string id)
        {
            foreach (RuneSO rune in runes)
                if (rune != null && string.Equals(rune.Id, id, StringComparison.Ordinal)) return true;
            return false;
        }
        #endregion
    }
}
```

### `Assets/Scripts/Field/Cast/FieldAimSpec.cs` (새 파일)

조준해서 고른 목표·자리 (발사할 때 효과에 넘김).

```csharp
using UnityEngine;

namespace Mage
{
    /// <summary>조준해서 고른 것 (발사할 때 현장 시전이 만들어 효과에 넘김): 목표(특정 물체)·자리(좌표·범위). 방향 조준·조준 없음이면 둘 다 없음</summary>
    public readonly struct FieldAimSpec
    {
        /// <summary>고른 목표 (없으면 null)</summary>
        public FieldUnitController Target { get; }

        /// <summary>고른 땅 자리 (없으면 null)</summary>
        public Vector3? Point { get; }

        #region FieldAimSpec - 목표·자리를 받음
        /// <param name="target">고른 목표 (없으면 null)</param>
        /// <param name="point">고른 땅 자리 (없으면 null)</param>
        public FieldAimSpec(FieldUnitController target, Vector3? point)
        {
            Target = target;
            Point = point;
        }
        #endregion
    }
}
```

### `Assets/Scripts/Spell/SpellSO.cs`

**추가/변경 내용:**

1. `SpellFieldEffect` 끝 `Shield,` 아래에 추가:

```csharp
        /// <summary>마나 회복 (조준 없이 바로, 붙잡는 동안 참. 움직이거나 다른 입력을 하면 풀림). 위력 = 초당 마나</summary>
        ManaRecovery,
```

### `Assets/Scripts/Field/Cast/SpellEffectService.cs` (전체 교체)

탄 방향은 고른 목표(살아 있을 때)·고른 자리·조준 보정 차례, 불벽은 고른 자리·목표 발밑·시선이 닿은 곳 차례. 조준 표시에 쓰게 조준 보정 대상(`AssistTarget`)과 시선이 닿은 땅(`GroundPoint`)을 알려 줌.

```csharp
using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage
{
    /// <summary>현장 시전 효과 (MonoBehaviour 아님. FieldCastController가 만들어 씀): 탄·폭발 탄·물탄·부채꼴 세 발·화염 벽을 냄 (방호막·마나 회복은 시전자 몫이라 안 함). 탄 방향은 조준해서 고른 목표·자리, 없으면 조준 보정(시선 60m 안·가로 3.5m 안 적). 벽은 고른 자리·목표, 없으면 시선이 닿은 곳. 조준 보정 대상·시선이 닿은 땅 자리도 알려 줌 (조준 표시). 효과 프리팹이 있으면 입힘</summary>
    public sealed class SpellEffectService
    {
        /// <summary>조준 보정: 앞쪽 최대 거리 (m, v1)</summary>
        const float AimMaxDistance = 60f;

        /// <summary>조준 보정: 시선에서 최대 가로 거리 (m, v1)</summary>
        const float AimMaxOffset = 3.5f;

        /// <summary>주문 탄 속도 (m/s, v1)</summary>
        const float ProjectileSpeed = 34f;

        /// <summary>주문 탄 최대 비행 시간 (초, v1)</summary>
        const float ProjectileLife = 1.9f;

        /// <summary>탄이 눈 앞 이만큼에서 나감 (m, v1)</summary>
        const float MuzzleOffset = 0.7f;

        /// <summary>화염 벽 조준점 최대 거리 (m, v1)</summary>
        const float WallMaxDistance = 40f;

        /// <summary>불 탄 색</summary>
        static readonly Color FireColor = new(1f, 0.55f, 0.15f);

        /// <summary>물 탄 색</summary>
        static readonly Color WaterColor = new(0.35f, 0.65f, 1f);

        /// <summary>주문 탄 프리팹</summary>
        readonly SpellProjectileController _projectilePrefab;

        /// <summary>화염 벽 프리팹</summary>
        readonly FlameWallController _wallPrefab;

        /// <summary>겨누는 눈 (플레이어 Head)</summary>
        readonly Transform _eye;

        /// <summary>시전자 몸 (피해 출처·벽 기본 높이)</summary>
        readonly FieldUnitController _caster;

        /// <summary>현장 규칙 (조준 보정·탄·벽이 씀)</summary>
        readonly FieldService _field;

        #region SpellEffectService - 탄·벽 프리팹·눈·시전자 몸·현장 규칙을 받음
        /// <param name="projectilePrefab">주문 탄 프리팹</param>
        /// <param name="wallPrefab">화염 벽 프리팹</param>
        /// <param name="eye">겨누는 눈</param>
        /// <param name="caster">시전자 몸</param>
        /// <param name="field">현장 규칙</param>
        public SpellEffectService(SpellProjectileController projectilePrefab, FlameWallController wallPrefab, Transform eye, FieldUnitController caster, FieldService field)
        {
            _projectilePrefab = projectilePrefab != null ? projectilePrefab : throw new ArgumentNullException(nameof(projectilePrefab));
            _wallPrefab = wallPrefab != null ? wallPrefab : throw new ArgumentNullException(nameof(wallPrefab));
            _eye = eye != null ? eye : throw new ArgumentNullException(nameof(eye));
            _caster = caster != null ? caster : throw new ArgumentNullException(nameof(caster));
            _field = field ?? throw new ArgumentNullException(nameof(field));
        }
        #endregion

        #region Apply - 효과를 냄: 탄·폭발 탄·물탄·부채꼴 세 발·화염 벽 (방호막·마나 회복·효과 없음은 무시)
        /// <param name="cast">쓸 주문</param>
        /// <param name="power">위력</param>
        /// <param name="aim">조준해서 고른 목표·자리 (방향 조준이면 둘 다 없음)</param>
        public void Apply(FieldCastSpec cast, float power, FieldAimSpec aim)
        {
            switch (cast.Effect)
            {
                case SpellFieldEffect.Bolt:
                    Shoot(AimDirection(aim), power, 0f, 0f, FireColor, cast.EffectPrefab);
                    break;
                case SpellFieldEffect.Ball:
                    Shoot(AimDirection(aim), power, cast.Area, 0f, FireColor, cast.EffectPrefab);
                    break;
                case SpellFieldEffect.Water:
                    Shoot(AimDirection(aim), power, 0f, cast.Area, WaterColor, cast.EffectPrefab);
                    break;
                case SpellFieldEffect.Fan:
                    // 가운데 방향
                    Vector3 direction = AimDirection(aim);
                    Shoot(Quaternion.AngleAxis(-cast.Area, Vector3.up) * direction, power, 0f, 0f, FireColor, cast.EffectPrefab);
                    Shoot(direction, power, 0f, 0f, FireColor, cast.EffectPrefab);
                    Shoot(Quaternion.AngleAxis(cast.Area, Vector3.up) * direction, power, 0f, 0f, FireColor, cast.EffectPrefab);
                    break;
                case SpellFieldEffect.Wall:
                    PlaceWall(cast, power, aim);
                    break;
            }
        }
        #endregion

        #region AssistTarget - 조준 보정 대상: 시선 60m 안·가로 3.5m 안 산 적 중 시선에 가장 가까운 것 (v1). 없으면 null
        public FieldUnitController AssistTarget() => _field.AimTarget(new Ray(_eye.position, _eye.forward), AimMaxDistance, AimMaxOffset);
        #endregion

        #region GroundPoint - 시선이 40m 안에서 닿은 곳 (몸이면 그 발밑, 없으면 앞 40m 마법사 발 높이). 좌표·범위 조준 자리, 벽 기본 자리
        public Vector3 GroundPoint()
        {
            // 시선
            var ray = new Ray(_eye.position, _eye.forward);
            // 시선의 평면 앞 방향
            Vector3 flatForward = Vector3.ProjectOnPlane(_eye.forward, Vector3.up).normalized;
            if (!Physics.Raycast(ray, out RaycastHit hit, WallMaxDistance, ~0, QueryTriggerInteraction.Ignore))
                return _caster.transform.position + flatForward * WallMaxDistance;
            // 닿은 몸 (몸이 아니면 null)
            FieldUnitController unit = hit.collider.GetComponentInParent<FieldUnitController>();
            return unit != null ? unit.transform.position : hit.point;
        }
        #endregion

        #region AimDirection - 고른 목표(살아 있을 때)의 겨눌 점, 고른 자리, 조준 보정 대상의 겨눌 점 차례로 그쪽 방향. 다 없으면 시선 방향 (v1)
        /// <param name="aim">조준해서 고른 목표·자리</param>
        Vector3 AimDirection(FieldAimSpec aim)
        {
            if (aim.Target != null && aim.Target.IsAlive) return (aim.Target.AimPoint - _eye.position).normalized;
            if (aim.Point.HasValue) return (aim.Point.Value - _eye.position).normalized;
            // 보정 대상 (없으면 null)
            FieldUnitController target = AssistTarget();
            return target != null ? (target.AimPoint - _eye.position).normalized : _eye.forward;
        }
        #endregion

        #region Shoot - 눈 앞에서 탄 한 발을 쏨 (적 편을 노림). 효과 프리팹이 있으면 날아가는 모습으로 입힘
        /// <param name="direction">방향</param>
        /// <param name="damage">피해</param>
        /// <param name="splash">폭발 반지름 (m)</param>
        /// <param name="push">밀쳐내기 (m)</param>
        /// <param name="color">색</param>
        /// <param name="visualPrefab">효과 프리팹 (없으면 null)</param>
        void Shoot(Vector3 direction, float damage, float splash, float push, Color color, GameObject visualPrefab)
        {
            // 탄이 나갈 곳
            Vector3 from = _eye.position + direction * MuzzleOffset;
            // 쏜 탄
            SpellProjectileController shot = Object.Instantiate(_projectilePrefab, from, Quaternion.LookRotation(direction));
            shot.Launch(direction, ProjectileSpeed, ProjectileLife, damage, splash, push, FieldTeam.Enemy, _caster, _field, color, visualPrefab);
        }
        #endregion

        #region PlaceWall - 고른 자리, 고른 목표의 발밑, 시선이 닿은 곳(GroundPoint) 차례로 그곳에 시선과 수직인 불벽
        /// <param name="cast">화염 벽 주문</param>
        /// <param name="damagePerSecond">초당 피해</param>
        /// <param name="aim">조준해서 고른 목표·자리</param>
        void PlaceWall(FieldCastSpec cast, float damagePerSecond, FieldAimSpec aim)
        {
            // 벽 가운데
            Vector3 center = aim.Point ?? (aim.Target != null ? aim.Target.transform.position : GroundPoint());
            // 세운 벽
            FlameWallController wall = Object.Instantiate(_wallPrefab, center, Quaternion.identity);
            wall.Launch(center, _eye.right, cast.Area, cast.Duration, damagePerSecond, _caster, _field, cast.EffectPrefab);
        }
        #endregion
    }
}
```

### `Assets/Scripts/Field/Cast/FieldCastController.cs` (전체 교체)

단축키 시전(`CanBegin`·`Begin`: HUD 양피지에 바로 그리기) + 코덱스 마법 발동(`Accept`) → 대상 룬 조준 (시간 제한 없음, 단계마다 좌클릭) → 효과. 자신뿐이면 바로 (마나 회복은 붙잡기: 초당 위력만큼, 움직임·점프·앉기·달리기·F·C·클릭·새 시전이면 풀림). 끝나는 법 넷 (안 그리고 우클릭·그리다 우클릭은 양피지가, 조준 중 우클릭은 마나를 쓰고 갈무리, 발사). 잠금: 그리는 중 이동·시점·상호작용, 조준 중 이동·상호작용, 갈무리 중 다 (이동 잠금이 점프·앉기·달리기도 막음). 마나는 마나 캡슐, `ManaRegen`·`AimSeconds` 없앰. 꺼질 땐 이동·시점 잠금만 풂 (상호작용 감지기는 상태가 같이 끔). 양피지·조준이 끝나면 `CastEnded`.

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>현장 시전 (숲): 메모라이즈한 주문은 단축키(상태가 Begin으로 넘김)로 HUD 양피지에 그 주문을 띄워 바로 그리고, 코덱스 '마법 발동'으로 완성한 주문은 Accept로 받음. 두루마리·효과 없는 주문·혼자 효과 없는 룬·마나 모자람은 알림만 (양피지가 안 뜸). 완성하면 성공 사운드 → 대상 룬대로 조준 (시간 제한 없음, 방향·목표·땅 자리·범위 자리 차례, 좌클릭으로 고르고 마지막에 발사, 목표 없이 좌클릭하면 안 나감) → 효과 (투사체·불벽은 SpellEffectService, 방호막은 여기서, 효과 프리팹이 있으면 입힘). 대상 룬이 자신뿐이면 조준 없이 바로 (마나 회복은 붙잡는 동안 마나가 차고 움직이거나 다른 입력을 하면 풀림). 끝나는 법 넷: 안 그리고 우클릭(마나·갈무리 없음), 그리다 우클릭(갈무리, 양피지가 함), 조준 중 우클릭(마나를 쓰고 룬 수 × 1초 갈무리), 발사(마나를 씀). 양피지·조준이 끝날 때까지 다른 시전을 안 받음 (상태가 CanBegin으로 물음). 그리는 중엔 이동·시점·상호작용, 조준 중엔 이동·상호작용, 갈무리 중엔 다 막고, 잠금은 알림만 냄 (플레이어·감지기는 상태가). 마나는 마나 캡슐 (저절로 안 참). 처음엔 꺼져 있고 켜고 끄는 건 상태가 함. 코덱스를 펼친 동안엔 조준점을 숨김</summary>
    public sealed partial class FieldCastController : MonoBehaviour
    {
        /// <summary>발사 입력 액션 경로 (전역 액션, 왼쪽 버튼. 조준 중에만)</summary>
        const string FireActionPath = "Player/Attack";

        /// <summary>조준 취소 입력 액션 경로 (전역 액션, 오른쪽 버튼. 조준 중에만. 그리는 중 우클릭은 양피지가 받음)</summary>
        const string CancelActionPath = "Player/CancelCast";

        /// <summary>이동 입력 액션 경로 (마나 회복이 풀림)</summary>
        const string MoveActionPath = "Player/Move";

        /// <summary>이동 입력이 이만큼 넘으면 움직인 것 (마나 회복이 풀림)</summary>
        const float MoveDeadZone = 0.1f;

        /// <summary>알림 글이 남는 시간 (초)</summary>
        const float NoteSeconds = 1.6f;

        /// <summary>좌표 조준 표시 지름 (m, 임시)</summary>
        const float PointMarkerSize = 1f;

        /// <summary>범위 조준 표시 지름 (m, 임시. 범위 크기는 주문 기획 때)</summary>
        const float AreaMarkerSize = 3f;

        /// <summary>조준 글 키: 방향 ({0} 이름)</summary>
        const string AimDirectionKey = "field.aim.direction";

        /// <summary>조준 글 키: 목표를 겨눔, 좌클릭 발사 ({0} 이름, {1} 목표 이름)</summary>
        const string AimTargetKey = "field.aim.target";

        /// <summary>조준 글 키: 목표를 겨눔, 좌클릭으로 고르고 다음 자리 ({0} 이름, {1} 목표 이름)</summary>
        const string AimTargetPickKey = "field.aim.target_pick";

        /// <summary>조준 글 키: 겨눈 목표 없음 ({0} 이름)</summary>
        const string AimTargetNoneKey = "field.aim.target_none";

        /// <summary>조준 글 키: 땅 자리 ({0} 이름)</summary>
        const string AimPointKey = "field.aim.point";

        /// <summary>조준 글 키: 범위 자리 ({0} 이름)</summary>
        const string AimAreaKey = "field.aim.area";

        /// <summary>마나 회복 유지 글 키 ({0} 이름)</summary>
        const string ChannelKey = "field.channel";

        /// <summary>알림: 마나 모자람</summary>
        const string NoManaKey = "field.note.no_mana";

        /// <summary>알림: 두루마리는 현장에서 안 만듦</summary>
        const string ScrollKey = "field.note.scroll";

        /// <summary>알림: 혼자서는 효과 없는 룬 ({0} 룬 주문 이름)</summary>
        const string RuneAloneKey = "field.note.rune_alone";

        /// <summary>알림: 현장 효과가 아직 없는 주문 ({0} 주문 이름)</summary>
        const string NoEffectKey = "field.note.no_effect";

        /// <summary>알림: 목표 없이 좌클릭</summary>
        const string NoTargetKey = "field.note.no_target";

        /// <summary>알림: 마나 회복으로 가득 참</summary>
        const string ManaFullKey = "field.note.mana_full";

        /// <summary>알림: 마나 회복이 풀림 ({0} 주문 이름)</summary>
        const string ChannelBrokenKey = "field.note.channel_broken";

        /// <summary>마나 회복을 푸는 입력 경로 (누르는 순간): 점프·앉기·달리기·상호작용·코덱스·좌클릭·우클릭</summary>
        static readonly string[] BreakActionPaths = { "Player/Jump", "Player/Crouch", "Player/Sprint", "Player/Interact", "Player/Codex", FireActionPath, CancelActionPath };

        /// <summary>숲 문구 테이블</summary>
        static readonly TableReference Table = "Field";

        /// <summary>시전 상태</summary>
        enum CastState
        {
            /// <summary>Init 전</summary>
            Off,

            /// <summary>시전 안 함 (갈무리 중일 수 있음)</summary>
            Idle,

            /// <summary>HUD 양피지에 그리는 중</summary>
            Drawing,

            /// <summary>완성 뒤 조준 (시간 제한 없음)</summary>
            Aiming,

            /// <summary>마나 회복을 붙잡는 중</summary>
            Channeling,
        }

        /// <summary>HUD 양피지 (단축키 시전 그리기·갈무리 시간·글. 인스펙터에서만 연결)</summary>
        [SerializeField] SpellDrawController _draw;

        /// <summary>숲 HUD (조준점·조준 원·조준 글·알림 글·방호막 화면. 인스펙터에서만 연결)</summary>
        [SerializeField] FieldHudView _hud;

        /// <summary>겨누는 눈 (플레이어 Head, 카메라가 붙음. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _eye;

        /// <summary>주문 탄 프리팹 (SpellProjectile.prefab. 인스펙터에서만 연결)</summary>
        [SerializeField] SpellProjectileController _projectilePrefab;

        /// <summary>화염 벽 프리팹 (FlameWall.prefab. 인스펙터에서만 연결)</summary>
        [SerializeField] FlameWallController _wallPrefab;

        /// <summary>땅 조준 표시 프리팹 (AimMarker.prefab, 지름 1. 인스펙터에서만 연결)</summary>
        [SerializeField] GameObject _aimMarkerPrefab;

        /// <summary>마나 회복을 푸는 입력 (찾은 것만)</summary>
        readonly List<InputAction> _breakActions = new();

        /// <summary>조준 단계 차례 (지금 단계 = _steps[_step])</summary>
        readonly List<SpellAimStep> _steps = new();

        /// <summary>탄·벽 효과</summary>
        SpellEffectService _effects;

        /// <summary>마나 캡슐</summary>
        ManaService _mana;

        /// <summary>발사 입력</summary>
        InputAction _fireAction;

        /// <summary>조준 취소 입력</summary>
        InputAction _cancelAction;

        /// <summary>이동 입력 (마나 회복이 풀림)</summary>
        InputAction _moveAction;

        /// <summary>눈의 카메라 (목표 조준 원을 화면에 옮김. 없으면 원은 가운데)</summary>
        Camera _camera;

        /// <summary>지금 시전 상태</summary>
        CastState _state;

        /// <summary>그리는·조준하는·붙잡는 주문</summary>
        FieldCastSpec _cast;

        /// <summary>지금 조준 단계 번호</summary>
        int _step;

        /// <summary>고른 목표 (목표 단계를 지났을 때. 없으면 null)</summary>
        FieldUnitController _aimTarget;

        /// <summary>고른 땅 자리 (자리 단계를 지났을 때. 없으면 null)</summary>
        Vector3? _aimPoint;

        /// <summary>땅 조준 표시 (처음 쓸 때 만듦. 숲 씬과 같이 지워짐)</summary>
        GameObject _aimMarker;

        /// <summary>조준 글에 마지막으로 넣은 키 (바뀔 때만 다시 씀. 숨겼으면 null)</summary>
        string _aimShownKey;

        /// <summary>조준 글에 마지막으로 넣은 목표</summary>
        FieldUnitController _aimShownTarget;

        /// <summary>알림 글을 숨길 때까지 (초)</summary>
        float _noteLeft;

        /// <summary>방호막 남은 시간 (초)</summary>
        float _shieldLeft;

        /// <summary>방호막에 입힌 효과 프리팹 (없으면 null)</summary>
        GameObject _shieldFx;

        /// <summary>손에 든 코덱스를 펼친 중인지 (조준점을 숨김)</summary>
        bool _reading;

        /// <summary>마지막으로 알린 이동 잠금</summary>
        bool _moveLocked;

        /// <summary>마지막으로 알린 시점 잠금</summary>
        bool _lookLocked;

        /// <summary>마지막으로 알린 상호작용 잠금</summary>
        bool _interactLocked;

        /// <summary>지금 마나 (HUD)</summary>
        public float Mana => _mana != null ? _mana.Value : 0f;

        /// <summary>최대 마나 (HUD)</summary>
        public float ManaMax => ManaEntry.Max;

        /// <summary>양피지에 그리거나 조준하는 중인지 (Esc가 일시정지 메뉴를 엶, 그림·조준은 남음)</summary>
        public bool IsBusy => _state == CastState.Drawing || _state == CastState.Aiming;

        /// <summary>완성한 주문을 받아들임 (조준·바로 나가기 전. 상태가 성공 사운드를 냄)</summary>
        public event Action<FieldCastSpec> CastAccepted;

        /// <summary>양피지·조준이 끝남 (발사·취소, 바로 나가는 주문은 완성 때). 상태가 메모라이즈 칸 테두리를 끔</summary>
        public event Action CastEnded;

        /// <summary>조작 잠금이 바뀜 (이동 잠금, 시점 잠금). 상태가 손에 넣음</summary>
        public event Action<bool, bool> ControlLockChanged;

        /// <summary>상호작용 잠금이 바뀜 (그리기·조준·갈무리 동안 잠금). 상태가 상호작용 감지기를 끄고 켬</summary>
        public event Action<bool> InteractLockChanged;

        /// <summary>방호막이 켜지거나 끝남 (마법사 몸이 받는 피해 배율, 끝나면 1). 상태가 몸에 넣음</summary>
        public event Action<float> ShieldChanged;

        #region DebugOverrideSteps - 디버그 조준 시험 (FieldCastController.Debug.cs, 에디터 전용. 빌드에선 부르는 줄이 빠짐)
        /// <param name="steps">정한 조준 단계 (바꿀 수 있음)</param>
        partial void DebugOverrideSteps(List<SpellAimStep> steps);
        #endregion

        #region Awake - 연결 확인, 입력 액션·눈 카메라 찾기, 처음엔 꺼 둠 (Reveal에서 상태가 켬)
        void Awake()
        {
            if (_draw == null || _hud == null || _eye == null || _projectilePrefab == null || _wallPrefab == null || _aimMarkerPrefab == null)
                Debug.LogError("[Cast] 양피지·HUD·눈·탄·벽·땅 조준 표시 연결 안 됨", this);
            _fireAction = FindAction(FireActionPath);
            _cancelAction = FindAction(CancelActionPath);
            _moveAction = FindAction(MoveActionPath);
            foreach (string path in BreakActionPaths)
            {
                // 푸는 입력 (없으면 null)
                InputAction action = FindAction(path);
                if (action != null) _breakActions.Add(action);
            }
            _camera = _eye != null ? _eye.GetComponent<Camera>() : null;
            enabled = false;
        }
        #endregion

        #region FindAction - 전역 입력 액션 찾기. 없으면 에러 로그 후 null
        /// <param name="path">액션 경로 (묶음/이름)</param>
        static InputAction FindAction(string path)
        {
            // 찾은 액션 (없으면 null)
            var action = InputSystem.actions.FindAction(path);
            if (action == null) Debug.LogError($"[Cast] {path} 액션 없음");
            return action;
        }
        #endregion

        #region Init - 현장 규칙·마법사 몸(탄·벽의 피해 출처)·마나 캡슐을 받아 탄·벽 효과를 만들고, HUD 조준·방호막 표시를 끔
        /// <param name="service">현장 규칙 (탄·벽·조준 보정이 씀)</param>
        /// <param name="unit">마법사 몸 (탄·벽의 피해 출처·벽 높이)</param>
        /// <param name="mana">마나 캡슐 (쓰고, 마나 회복으로 채움)</param>
        public void Init(FieldService service, FieldUnitController unit, ManaService mana)
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            _mana = mana ?? throw new ArgumentNullException(nameof(mana));
            _effects = new SpellEffectService(_projectilePrefab, _wallPrefab, _eye, unit, service);
            _state = CastState.Idle;
            if (_hud == null) return;
            HideAim();
            _hud.NoteText.gameObject.SetActive(false);
            if (_hud.Shield != null) _hud.Shield.SetActive(false);
            RefreshCrosshair();
        }
        #endregion

        #region OnEnable - 발사·취소 입력 구독, 양피지 갈무리·취소 알림 구독
        void OnEnable()
        {
            if (_state == CastState.Off || _draw == null) return;
            if (_fireAction != null) _fireAction.performed += OnFirePressed;
            if (_cancelAction != null) _cancelAction.performed += OnCancelPressed;
            _draw.Locked += OnLocked;
            _draw.Unlocked += OnUnlocked;
            _draw.Canceled += OnDrawCanceled;
        }
        #endregion

        #region OnDisable - 구독 해제, 양피지를 끝내고 (그리던 것·갈무리도 그만둠) 조준·마나 회복을 끝내고 이동·시점 잠금을 풂 (상태가 끄거나 마법사가 죽을 때. 상호작용 감지기는 상태가 같이 끄고 켬)
        void OnDisable()
        {
            if (_fireAction != null) _fireAction.performed -= OnFirePressed;
            if (_cancelAction != null) _cancelAction.performed -= OnCancelPressed;
            if (_draw != null)
            {
                _draw.Locked -= OnLocked;
                _draw.Unlocked -= OnUnlocked;
                _draw.Canceled -= OnDrawCanceled;
                _draw.End();
            }
            if (_state == CastState.Off) return;
            // 양피지·조준 중이었는지 (메모라이즈 칸 테두리를 끔)
            bool busy = IsBusy;
            StopChannel();
            HideAim();
            _state = CastState.Idle;
            RefreshCrosshair();
            UnlockAll();
            HideShield();
            if (busy) CastEnded?.Invoke();
        }
        #endregion

        #region UnlockAll - 꺼질 때: 잠금 기억을 비우고 이동·시점 잠금만 풀라고 알림 (상호작용 감지기는 상태가 조작과 같이 끔: 여기서 켜면 꺼 둔 감지기가 다시 켜짐)
        void UnlockAll()
        {
            _moveLocked = false;
            _lookLocked = false;
            _interactLocked = false;
            ControlLockChanged?.Invoke(false, false);
        }
        #endregion

        #region Update - 멈췄으면 안 함. 방호막, 알림 글 지우기, 조준 중엔 조준 표시, 마나 회복 중엔 풀리는지 보고 마나를 채움
        void Update()
        {
            if (_state == CastState.Off) return;
            // 이번 프레임 시간 (초). 일시정지 중엔 0
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            UpdateShield(dt);
            if (_noteLeft > 0f)
            {
                _noteLeft -= dt;
                if (_noteLeft <= 0f) _hud.NoteText.gameObject.SetActive(false);
            }
            if (_state == CastState.Aiming) UpdateAim();
            else if (_state == CastState.Channeling) UpdateChannel(dt);
        }
        #endregion

        #region CanBegin - 단축키 시전을 받을 수 있는지: 켜져 있고 양피지·조준 중이 아니고 갈무리 중이 아닐 때 (마나 회복 중은 됨, 새 시전이 풂). 두루마리·효과 없음·혼자 효과 없는 룬·마나 모자람이면 알림 후 false (양피지가 안 뜸)
        /// <param name="spell">메모라이즈한 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">메모라이즈한 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        public bool CanBegin(SpellSO spell, RuneSO rune)
        {
            if (!isActiveAndEnabled || IsBusy || _state == CastState.Off || _draw.IsLocked) return false;
            return TryMakeCast(spell, rune, out FieldCastSpec cast) && CanAfford(cast);
        }
        #endregion

        #region Begin - 단축키 시전: 받을 수 있으면 (마나 회복 중이면 풀고) HUD 양피지에 그 주문을 띄워 바로 그리기 시작 (펜은 가운데), 이동·시점·상호작용을 막음. 시작했으면 true
        /// <param name="spell">메모라이즈한 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">메모라이즈한 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        public bool Begin(SpellSO spell, RuneSO rune)
        {
            if (!CanBegin(spell, rune)) return false;
            if (_state == CastState.Channeling) BreakChannel();
            TryMakeCast(spell, rune, out _cast);
            SetSteps(spell, rune);
            _state = CastState.Drawing;
            _draw.BeginNow(RunesOf(spell, rune), _cast.Name, OnDrawn);
            RefreshCrosshair();
            RefreshLocks();
            return true;
        }
        #endregion

        #region Accept - 코덱스 '마법 발동'으로 완성한 마법을 받음 (다중 룬 마법이나 룬 주문 중 하나): 켜져 있고 양피지·조준·갈무리 중이 아닐 때만 (마나 회복 중이면 풂). 막을 이유가 없으면 대상 룬대로 조준·바로 나가기 (코덱스를 펼친 채 조준)
        /// <param name="spell">완성한 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">완성한 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        public void Accept(SpellSO spell, RuneSO rune)
        {
            if (!isActiveAndEnabled || IsBusy || _state == CastState.Off || _draw.IsLocked) return;
            if (!TryMakeCast(spell, rune, out FieldCastSpec cast) || !CanAfford(cast)) return;
            if (_state == CastState.Channeling) BreakChannel();
            _cast = cast;
            SetSteps(spell, rune);
            Release();
        }
        #endregion

        #region SetReading - 손에 든 코덱스를 펼쳤는지 (펼친 동안 조준점을 숨김. 조준 원은 그대로)
        /// <param name="reading">펼쳤는지</param>
        public void SetReading(bool reading)
        {
            _reading = reading;
            RefreshCrosshair();
        }
        #endregion

        #region OnDrawn - HUD 양피지가 완성됨: 양피지를 비우고 (완성 글은 잠깐 남음) 대상 룬대로 조준·바로 나가기
        void OnDrawn()
        {
            if (_state != CastState.Drawing) return;
            _state = CastState.Idle;
            _draw.ShowEmpty();
            Release();
        }
        #endregion

        #region OnDrawCanceled - HUD 양피지를 우클릭으로 취소함 (선을 그었으면 양피지가 갈무리): 마나는 안 씀, 양피지를 비우고 끝냄
        void OnDrawCanceled()
        {
            if (_state != CastState.Drawing) return;
            _state = CastState.Idle;
            _draw.ShowEmpty();
            EndFlow();
        }
        #endregion

        #region Release - 완성한 주문을 냄: 성공 사운드 알림 → 조준 단계가 있으면 조준, 없으면(자신) 마나 회복은 붙잡기·나머지는 바로 시전
        void Release()
        {
            PlaySuccess(_cast);
            if (_steps.Count > 0)
            {
                StartAim();
                return;
            }
            if (_cast.Effect == SpellFieldEffect.ManaRecovery) StartChannel();
            else Cast(_cast, default);
            EndFlow();
        }
        #endregion

        #region EndFlow - 양피지·조준이 끝남: 조준점·잠금을 맞추고 끝을 알림
        void EndFlow()
        {
            RefreshCrosshair();
            RefreshLocks();
            CastEnded?.Invoke();
        }
        #endregion

        #region RefreshCrosshair - 조준점은 코덱스를 안 펼쳤고 그리거나 조준하지 않을 때만
        void RefreshCrosshair()
        {
            if (_hud == null) return;
            _hud.Crosshair.SetActive(!_reading && !IsBusy);
        }
        #endregion

        #region RefreshLocks - 지금 상태로 잠금을 정해 바뀐 것만 알림: 갈무리 중엔 다, 그리는 중엔 이동·시점·상호작용, 조준 중엔 이동·상호작용 (시점은 됨), 마나 회복 중·쉴 땐 없음
        void RefreshLocks()
        {
            // 갈무리 중인지
            bool locked = _draw != null && _draw.IsLocked;
            // 이동 잠금
            bool move = locked || IsBusy;
            // 시점 잠금
            bool look = locked || _state == CastState.Drawing;
            if (move != _moveLocked || look != _lookLocked)
            {
                _moveLocked = move;
                _lookLocked = look;
                ControlLockChanged?.Invoke(move, look);
            }
            if (move == _interactLocked) return;
            _interactLocked = move;
            InteractLockChanged?.Invoke(move);
        }
        #endregion

        #region OnLocked - 갈무리 시작 (양피지 알림): 잠금을 맞춤
        /// <param name="seconds">갈무리 초 (안 씀)</param>
        void OnLocked(float seconds) => RefreshLocks();
        #endregion

        #region OnUnlocked - 갈무리 끝 (양피지 알림): 잠금을 맞춤
        void OnUnlocked() => RefreshLocks();
        #endregion

        #region OnFirePressed - 좌클릭: 조준 중이면 지금 단계를 고름 (목표 단계는 겨눈 목표가 있어야 함, 자리 단계는 시선이 닿은 땅). 마지막 단계면 발사
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnFirePressed(InputAction.CallbackContext context)
        {
            if (_state != CastState.Aiming) return;
            // 지금 단계
            SpellAimStep step = _steps[_step];
            if (step == SpellAimStep.Target)
            {
                // 겨눈 목표 (없으면 null)
                FieldUnitController target = _effects.AssistTarget();
                if (target == null)
                {
                    Note(NoTargetKey);
                    return;
                }
                _aimTarget = target;
            }
            else if (step != SpellAimStep.Direction) _aimPoint = _effects.GroundPoint();
            _step++;
            if (_step < _steps.Count) return;
            Fire();
        }
        #endregion

        #region OnCancelPressed - 우클릭: 조준 중이면 조준을 취소 (완성했으니 마나를 쓰고) 그 마법의 룬 수 × 1초 갈무리
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnCancelPressed(InputAction.CallbackContext context)
        {
            if (_state != CastState.Aiming) return;
            // 취소한 주문
            FieldCastSpec cast = _cast;
            HideAim();
            _state = CastState.Idle;
            _mana.Spend(cast.ManaCost);
            _draw.Recover(cast.Tier);
            EndFlow();
        }
        #endregion

        #region PlaySuccess - 받아들인 주문을 알림 (상태가 성공 사운드를 2D로 냄. 소리를 안 넣었으면 조용히 넘어감)
        /// <param name="cast">받아들여진 주문</param>
        void PlaySuccess(FieldCastSpec cast) => CastAccepted?.Invoke(cast);
        #endregion

        #region TryMakeCast - 주문으로 현장 값을 만듦. 두루마리·현장 효과 없는 주문·혼자 효과 없는 룬이면 알림 후 false
        /// <param name="spell">다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">룬 주문의 룬 (다중 룬 마법이면 null)</param>
        /// <param name="cast">만든 현장 값</param>
        bool TryMakeCast(SpellSO spell, RuneSO rune, out FieldCastSpec cast)
        {
            cast = default;
            if (spell != null)
            {
                // 주문 이름 (지금 언어)
                string name = spell.Name.GetLocalizedString();
                if (spell.Kind == SpellKind.Scroll)
                {
                    Note(ScrollKey);
                    return false;
                }
                if (spell.FieldEffect == SpellFieldEffect.None)
                {
                    Note(NoEffectKey, name);
                    return false;
                }
                cast = FieldCastSpec.FromSpell(spell, name, spell.Runes.Count);
                return true;
            }
            if (rune == null) return false;
            // 룬 주문 이름 (지금 언어)
            string runeName = CodexService.RuneSpellName(rune);
            if (rune.SoloEffect == SpellFieldEffect.None)
            {
                Note(RuneAloneKey, runeName);
                return false;
            }
            cast = FieldCastSpec.FromRune(rune, runeName, 1);
            return true;
        }
        #endregion

        #region CanAfford - 마나가 모자라면 알림 후 false (마나가 안 드는 주문은 늘 됨)
        /// <param name="cast">쓸 주문</param>
        bool CanAfford(FieldCastSpec cast)
        {
            if (_mana.CanAfford(cast.ManaCost)) return true;
            Note(NoManaKey);
            return false;
        }
        #endregion

        #region SetSteps - 주문 룬으로 조준 단계를 정함 (디버그 조준 시험이 켜져 있으면 바꿈)
        /// <param name="spell">다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">룬 주문의 룬 (다중 룬 마법이면 null)</param>
        void SetSteps(SpellSO spell, RuneSO rune)
        {
            _steps.Clear();
            _steps.AddRange(SpellAimCalculator.Steps(RunesOf(spell, rune)));
            DebugOverrideSteps(_steps);
        }
        #endregion

        #region RunesOf - 주문 룬 (룬 주문이면 그 룬 하나)
        /// <param name="spell">다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">룬 주문의 룬 (다중 룬 마법이면 null)</param>
        static IReadOnlyList<RuneSO> RunesOf(SpellSO spell, RuneSO rune) => spell != null ? spell.Runes : new[] { rune };
        #endregion

        #region StartAim - 조준 시작 (시간 제한 없음): 첫 단계부터, 이동·상호작용만 잠그고 시점은 풂, 조준 표시를 켬
        void StartAim()
        {
            _step = 0;
            _aimTarget = null;
            _aimPoint = null;
            _state = CastState.Aiming;
            RefreshCrosshair();
            RefreshLocks();
            UpdateAim();
        }
        #endregion

        #region UpdateAim - 지금 단계 조준 표시: 방향은 가운데 조준 원, 목표는 겨눈 목표에 조준 원 (없으면 가운데), 자리·범위는 시선이 닿은 땅에 표시. 조준 글
        void UpdateAim()
        {
            // 지금 단계
            SpellAimStep step = _steps[_step];
            if (step == SpellAimStep.Point || step == SpellAimStep.Area)
            {
                _hud.AimRing.SetActive(false);
                ShowMarker(step == SpellAimStep.Area ? AreaMarkerSize : PointMarkerSize);
                ShowAimText(step == SpellAimStep.Area ? AimAreaKey : AimPointKey, null);
                return;
            }
            HideMarker();
            // 겨눈 목표 (방향 단계는 안 봄)
            FieldUnitController target = step == SpellAimStep.Target ? _effects.AssistTarget() : null;
            PlaceRing(target);
            if (step == SpellAimStep.Direction) ShowAimText(AimDirectionKey, null);
            else if (target == null) ShowAimText(AimTargetNoneKey, null);
            else ShowAimText(_step == _steps.Count - 1 ? AimTargetKey : AimTargetPickKey, target);
        }
        #endregion

        #region PlaceRing - 조준 원을 켜고 목표가 있으면 그 겨눌 점이 비친 화면 자리로, 없으면 (또는 뒤에 있으면) 가운데로
        /// <param name="target">겨눈 목표 (없으면 null)</param>
        void PlaceRing(FieldUnitController target)
        {
            _hud.AimRing.SetActive(true);
            // 조준 원 (HUD 가운데 앵커)
            var ring = (RectTransform)_hud.AimRing.transform;
            // 목표가 비친 화면 자리 (z는 앞 거리)
            Vector3 screen = target != null && _camera != null ? _camera.WorldToScreenPoint(target.AimPoint) : Vector3.zero;
            if (screen.z <= 0f || !RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)ring.parent, screen, null, out Vector2 local))
            {
                ring.anchoredPosition = Vector2.zero;
                return;
            }
            ring.anchoredPosition = local;
        }
        #endregion

        #region ShowMarker - 땅 조준 표시를 시선이 닿은 땅에 그 지름으로 (처음이면 만듦)
        /// <param name="size">지름 (m)</param>
        void ShowMarker(float size)
        {
            if (_aimMarker == null && _aimMarkerPrefab != null) _aimMarker = Instantiate(_aimMarkerPrefab);
            if (_aimMarker == null) return;
            _aimMarker.transform.position = _effects.GroundPoint();
            _aimMarker.transform.localScale = new Vector3(size, 1f, size);
            _aimMarker.SetActive(true);
        }
        #endregion

        #region HideMarker - 땅 조준 표시를 끔
        void HideMarker()
        {
            if (_aimMarker != null) _aimMarker.SetActive(false);
        }
        #endregion

        #region ShowAimText - 조준·유지 글 (키·목표가 바뀔 때만 다시 씀): {0} 주문 이름, 목표가 있으면 {1} 목표 이름
        /// <param name="key">문구 키</param>
        /// <param name="target">겨눈 목표 (없으면 null)</param>
        void ShowAimText(string key, FieldUnitController target)
        {
            if (key == _aimShownKey && target == _aimShownTarget) return;
            _aimShownKey = key;
            _aimShownTarget = target;
            // 조준 글의 String Reference
            var text = _hud.AimText.StringReference;
            text.SetReference(Table, key);
            text.Arguments = target != null ? new object[] { _cast.Name, TargetName(target) } : new object[] { _cast.Name };
            _hud.AimText.gameObject.SetActive(true);
            _hud.AimText.RefreshString();
        }
        #endregion

        #region TargetName - 목표 이름 (지금 언어, 몬스터가 아니면 빈 글)
        /// <param name="target">목표</param>
        static string TargetName(FieldUnitController target) =>
            target.TryGetComponent(out EnemyController enemy) && enemy.Monster != null ? enemy.Monster.Name.GetLocalizedString() : string.Empty;
        #endregion

        #region Fire - 조준을 끝내고, 마나를 다시 보고 되면 고른 목표·자리로 시전
        void Fire()
        {
            // 쏠 주문
            FieldCastSpec cast = _cast;
            // 고른 것 (HideAim이 비우기 전에 꺼냄)
            var aim = new FieldAimSpec(_aimTarget, _aimPoint);
            HideAim();
            _state = CastState.Idle;
            if (CanAfford(cast)) Cast(cast, aim);
            EndFlow();
        }
        #endregion

        #region HideAim - 조준 표시를 끔: 조준 원(가운데로)·땅 표시·조준 글, 고른 것을 비움
        void HideAim()
        {
            _aimTarget = null;
            _aimPoint = null;
            _aimShownKey = null;
            _aimShownTarget = null;
            HideMarker();
            if (_hud == null) return;
            ((RectTransform)_hud.AimRing.transform).anchoredPosition = Vector2.zero;
            _hud.AimRing.SetActive(false);
            _hud.AimText.gameObject.SetActive(false);
        }
        #endregion

        #region Cast - 마나를 쓰고 효과를 냄: 탄·폭발 탄·물탄·부채꼴 세 발·화염 벽은 효과 서비스가 (고른 목표·자리로), 방호막은 여기서. 효과 프리팹이 있으면 입힘
        /// <param name="cast">쓸 주문</param>
        /// <param name="aim">조준해서 고른 목표·자리</param>
        void Cast(FieldCastSpec cast, FieldAimSpec aim)
        {
            _mana.Spend(cast.ManaCost);
            if (cast.Effect != SpellFieldEffect.Shield)
            {
                _effects.Apply(cast, cast.Power, aim);
                return;
            }
            _shieldLeft = cast.Duration;
            ShieldChanged?.Invoke(cast.Power);
            ShowShield(cast.EffectPrefab);
        }
        #endregion

        #region StartChannel - 마나 회복을 붙잡기 시작 (마나를 쓰지 않음): 유지 글
        void StartChannel()
        {
            _state = CastState.Channeling;
            ShowAimText(ChannelKey, null);
        }
        #endregion

        #region UpdateChannel - 마나 회복: 움직이거나 푸는 입력을 눌렀으면 풀고, 아니면 초당 위력만큼 채움. 가득 차면 끝 (알림)
        /// <param name="dt">프레임 시간 (초)</param>
        void UpdateChannel(float dt)
        {
            if (Broken())
            {
                BreakChannel();
                return;
            }
            _mana.Gain(_cast.Power * dt);
            if (!_mana.IsFull) return;
            StopChannel();
            Note(ManaFullKey);
        }
        #endregion

        #region Broken - 마나 회복이 풀릴 입력: 이동 입력이 있거나 푸는 입력을 이번 프레임에 누름 (시점 돌리기는 됨)
        bool Broken()
        {
            if (_moveAction != null && _moveAction.ReadValue<Vector2>().sqrMagnitude > MoveDeadZone * MoveDeadZone) return true;
            foreach (InputAction action in _breakActions)
                if (action.WasPressedThisFrame()) return true;
            return false;
        }
        #endregion

        #region BreakChannel - 마나 회복이 풀림 (움직임·입력·새 시전): 끝내고 알림
        void BreakChannel()
        {
            StopChannel();
            Note(ChannelBrokenKey, _cast.Name);
        }
        #endregion

        #region StopChannel - 마나 회복을 끝냄: 유지 글을 끔 (붙잡는 중이 아니면 무시)
        void StopChannel()
        {
            if (_state != CastState.Channeling) return;
            _state = CastState.Idle;
            _aimShownKey = null;
            _aimShownTarget = null;
            if (_hud != null) _hud.AimText.gameObject.SetActive(false);
        }
        #endregion

        #region UpdateShield - 방호막 지속이 끝나면 받는 피해 배율을 되돌리라고 알리고 방호막 모습을 끔
        /// <param name="dt">프레임 시간 (초)</param>
        void UpdateShield(float dt)
        {
            if (_shieldLeft <= 0f) return;
            _shieldLeft -= dt;
            if (_shieldLeft > 0f) return;
            ShieldChanged?.Invoke(1f);
            HideShield();
        }
        #endregion

        #region ShowShield - 방호막 모습을 켬: 효과 프리팹이 있으면 눈에 붙여 입히고, 없으면 임시 푸른 화면
        /// <param name="prefab">효과 프리팹 (없으면 null)</param>
        void ShowShield(GameObject prefab)
        {
            HideShield();
            if (prefab != null)
            {
                _shieldFx = Instantiate(prefab, _eye);
                _shieldFx.transform.localPosition = Vector3.zero;
                _shieldFx.transform.localRotation = Quaternion.identity;
                return;
            }
            if (_hud != null && _hud.Shield != null) _hud.Shield.SetActive(true);
        }
        #endregion

        #region HideShield - 방호막 모습을 끔 (입힌 효과는 지우고 임시 화면은 끔)
        void HideShield()
        {
            if (_shieldFx != null)
            {
                Destroy(_shieldFx);
                _shieldFx = null;
            }
            if (_hud != null && _hud.Shield != null) _hud.Shield.SetActive(false);
        }
        #endregion

        #region Note - 조준점 아래 알림 글을 잠깐 띄움 (숲 테이블)
        /// <param name="key">문구 키</param>
        /// <param name="args">자리 값</param>
        void Note(string key, params object[] args)
        {
            // 알림 글의 String Reference
            var text = _hud.NoteText.StringReference;
            text.SetReference(Table, key);
            text.Arguments = args;
            _hud.NoteText.gameObject.SetActive(true);
            _hud.NoteText.RefreshString();
            _noteLeft = NoteSeconds;
        }
        #endregion
    }
}
```

### `Assets/Scripts/Field/Cast/FieldCastController.Debug.cs` (새 파일)

디버그 패널 '시전 > 조준 시험·상태'. 좌표·범위 룬이 든 주문이 아직 없어서 다음 시전의 조준 단계를 바꿔 시험 (자신 주문은 안 바꿈). 빌드에선 `partial void DebugOverrideSteps`를 부르는 줄이 빠짐.

```csharp
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;

namespace Mage
{
    /// <summary>현장 시전 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 좌표·범위 룬이 든 주문이 아직 없어 조준 단계를 바꿔 시험, 지금 시전 상태 (자기 데이터만 씀)</summary>
    public sealed partial class FieldCastController
    {
        /// <summary>조준 시험 (0 끔, 1 좌표, 2 범위, 3 물체 + 좌표)</summary>
        int _debugAimTest;

        #region DebugAimTest - 조준 시험 번호 (다음 시전부터. 0 끔, 1 좌표, 2 범위, 3 물체 + 좌표. 자신 주문은 안 바꿈)
        [DebugControl("시전", "조준 시험 (0 끔·1 좌표·2 범위·3 물체+좌표)")]
        int DebugAimTest
        {
            get => _debugAimTest;
            set => _debugAimTest = value < 0 || value > 3 ? 0 : value;
        }
        #endregion

        #region DebugState - 지금 시전 상태 ("Aiming 2/2 · Fireball")
        [DebugControl("시전", "상태")]
        string DebugState => _state == CastState.Aiming
            ? string.Format(CultureInfo.InvariantCulture, "{0} {1}/{2} · {3}", _state, _step + 1, _steps.Count, _cast.Name)
            : _state.ToString();
        #endregion

        #region DebugOverrideSteps - 조준 시험이 켜져 있고 조준하는 주문이면 단계를 바꿈 (1 좌표, 2 범위, 3 물체 + 좌표)
        /// <param name="steps">정한 조준 단계</param>
        partial void DebugOverrideSteps(List<SpellAimStep> steps)
        {
            if (_debugAimTest == 0 || steps.Count == 0) return;
            steps.Clear();
            if (_debugAimTest == 3) steps.Add(SpellAimStep.Target);
            steps.Add(_debugAimTest == 2 ? SpellAimStep.Area : SpellAimStep.Point);
        }
        #endregion
    }
}
#endif
```

### `Assets/Scripts/Spell/Draw/SpellDrawController.cs`

숲 HUD는 단축키로 받자마자 그리기 시작 (`BeginNow`, 펜은 가운데, 커서는 이미 잠겨 있어 되돌릴 자리 없음). 취소하면 `Canceled` 알림. 게임 시간이 멈추면 취소하던 것을 없앰 (일시정지 중엔 입력이 꺼져 그대로 멈춤). 시간이 남은 결과 글(HUD '완성'·'취소' 1.4초)은 주문을 놓아도 남김 (코덱스는 `_resultSeconds` 0이라 그대로).

**추가/변경 내용:**

1. 클래스 summary 교체:

```csharp
    /// <summary>주문 그리기 패드 (책상·손에 든 코덱스의 주문 연습·메모라이즈·마법 발동·연구 따라 그리기, 숲 HUD의 단축키 시전 양피지): 주문 룬을 받으면 마법진(장식·바탕)에 그 룬을 반투명 안내로 깔고, 마법진 안을 좌클릭하면 그리기 시작 (커서 잠금, 펜은 누른 자리에서 마우스 이동량으로 움직임, 양피지 안에서만). 좌클릭을 누른 동안 선을 긋고, 떼면 그 획에 가장 가까운 칸을 바로 판정 (SpellSlotJudgeCalculator): 켜지면 그 룬 그림이 진하게 남고, 틀(원)을 넘었거나 남는 선이 있으면 그 칸 선을 지움. 모든 칸이 켜지면 완성 (커서를 되돌리고 할 일). 우클릭은 취소: 선을 그었으면 룬 수 × 1초 갈무리 (아무것도 못 함), 아니면 그냥 취소 (둘 다 취소 알림). 코덱스 연습·메모라이즈의 Esc는 갈무리 없이 취소 (CancelCast). 숲 HUD는 단축키로 받자마자 그리기 시작 (BeginNow, 펜은 가운데). 일시정지 중엔 입력이 꺼져 그리던 그대로 멈춤. 결과 글·갈무리 시간은 게임 시간 (일시정지 중엔 멈춤)</summary>
```

2. `Unlocked` 이벤트 아래에 추가:

```csharp
        /// <summary>그리기를 취소함 (우클릭·직접 취소. 선을 그은 우클릭이면 갈무리가 먼저 시작됨)</summary>
        public event Action Canceled;
```

3. `Begin` region 아래 (`ShowEmpty` 위)에 추가:

```csharp
        #region BeginNow - 주문을 받고 바로 그리기 시작 (숲 HUD 단축키 시전): 펜은 양피지 가운데, 커서는 이미 잠겨 있어 되돌릴 포인터 자리 없음. 갈무리 중이면 받기만 함
        /// <param name="runes">주문 룬 (룬 주문이면 하나)</param>
        /// <param name="name">주문 이름 (지금 언어, 완성 글)</param>
        /// <param name="onCompleted">완성 뒤 할 일 (없으면 null)</param>
        public void BeginNow(IReadOnlyList<RuneSO> runes, string name, Action onCompleted)
        {
            Begin(runes, name, onCompleted);
            if (IsLocked) return;
            StartCast(null, ((RectTransform)transform).rect.center);
        }
        #endregion
```

4. `ShowEmpty` region 머리 줄 교체:

```csharp
        #region ShowEmpty - 주문 선택 전 화면: 주문을 놓고 장식만 보임, "주문을 선택하세요" 안내 (갈무리·남는 결과 글은 그대로 이어짐)
```

5. `CancelCast` region 교체:

```csharp
        #region CancelCast - 직접 취소 (코덱스 연습·메모라이즈의 Esc): 갈무리 없이 그리기를 끝내고 선·켜진 룬을 비움, 취소 알림
        public void CancelCast()
        {
            if (!_casting) return;
            EndCasting();
            ResetSlots();
            ShowResult(CanceledKey);
            Canceled?.Invoke();
        }
        #endregion
```

6. `Update` region 교체 (`if (_casting && Time.timeScale <= 0f) CancelCast();` 지움):

```csharp
        #region Update - 포인터 되돌리기 확인. 그리는 중이면 펜 이동. 갈무리·결과 글 시간 (게임 시간)
        void Update()
        {
            UpdateRestore();
            if (_casting) UpdatePen();
            // 이번 프레임 게임 시간 (초). 일시정지 중엔 0
            float dt = Time.deltaTime;
            UpdateLock(dt);
            UpdateResult(dt);
        }
        #endregion
```

7. `StartCast`: `screen` param summary와 시그니처 교체 (본문 `_pointerBefore = screen;`은 그대로):

```csharp
        /// <param name="screen">누른 포인터 화면 위치 (끝나면 되돌림. 커서가 이미 잠겨 있었으면 null)</param>
        /// <param name="local">누른 자리 (칸 좌표)</param>
        void StartCast(Vector2? screen, Vector2 local)
```

8. `CancelRecover` region 교체:

```csharp
        #region CancelRecover - 우클릭 취소: 그리기를 끝내고 선·켜진 룬을 비움. 선을 그었으면 주문 룬 수 × 1초 갈무리, 아니면 "취소". 취소 알림
        void CancelRecover()
        {
            // 선을 그었는지 (끝난 획 또는 그리는 중인 획)
            bool drew = _drew || (_stroke != null && _stroke.Count >= 2);
            // 주문 룬 수
            int runes = _runes != null ? _runes.Count : 0;
            EndCasting();
            ResetSlots();
            if (drew) Recover(runes);
            else ShowResult(CanceledKey);
            Canceled?.Invoke();
        }
        #endregion
```

9. `ClearRunes` region 교체:

```csharp
        #region ClearRunes - 주문을 놓음: 입력 구독 해제, 배치·선·켜진 룬을 비우고 장식만 보임, "주문을 선택하세요" 안내 (갈무리 중이면 갈무리 글, 시간이 남은 결과 글이면 결과 글은 그대로)
        void ClearRunes()
        {
            Subscribe(false);
            _runes = null;
            _name = string.Empty;
            _onCompleted = null;
            _canStart = null;
            _spec = default;
            ResetSlots();
            RefreshFrame();
            if (_view == null) return;
            if (_view.Guide != null) _view.Guide.Clear();
            if (_view.Board != null) _view.Board.SetActive(false);
            if (_view.Pen != null) _view.Pen.gameObject.SetActive(false);
            if (IsLocked || _resultLeft > 0f) return;
            if (_view.Result != null) _view.Result.gameObject.SetActive(false);
            ShowHint(SelectKey);
        }
        #endregion
```

### `Assets/Scripts/Spell/Codex/CodexView.cs`

**추가/변경 내용:**

1. `_practiceMode` 필드 아래에 추가:

```csharp
        /// <summary>'메모라이즈' 모드 토글 (모드 줄 토글 그룹, 연습과 마법 발동 사이. 오늘 기회가 있거나 바꾸는 중일 때만 누름. 인스펙터에서만 연결)</summary>
        [SerializeField] Toggle _memorizeMode;
```

2. `PracticeMode` 프로퍼티 아래에 추가:

```csharp
        /// <summary>'메모라이즈' 모드 토글</summary>
        public Toggle MemorizeMode => _memorizeMode;
```

### `Assets/Scripts/Spell/Codex/CodexController.cs`

모드 셋 (연습·메모라이즈·마법 발동, 하나만). 메모라이즈는 오늘 기회가 있거나 바꾸는 중일 때만 누름 (`Open`이 묻는 함수를 받음), 완성하면 `MemorizeDrawn`. 펼친 동안 메모라이즈 모드인지는 `MemorizeModeChanged`. '마법 발동'으로 그리는 중인지 `IsCastDrawing` (Esc를 안 먹게).

**추가/변경 내용:**

1. 클래스 summary 교체:

```csharp
    /// <summary>코덱스 (마법사가 늘 들고 다니는 책이자 주문 도감. 방에선 책상 위에 덮어 두고 앉으면 쓰고, 밖에선 왼손에 들고 펼쳐 봄): 책상에선 덮인 표지를 누르면 왼쪽으로 펼치고, 손에선 바로 펼침. 탭은 룬 주문·다중 룬 마법(장마다 하나, 완성된 마법진, 장 바깥 끝 띠로 넘김, 다중 룬 마법은 묶음 드롭다운)·주문 연습(목록 + 마법진 그리기 패드, 연습·메모라이즈·마법 발동 모드 중 하나)·연구(가진 연구를 읽고 따라 그려 한 부분씩 익힘, CodexController.Research.cs). 익힌 룬·등록한 마법만 나옴. 연구 인정은 연구 캡슐이 하고, 연습·따라 그리기 완성은 PracticeCompleted, 메모라이즈 완성은 MemorizeDrawn, 마법 발동 완성은 MagicCast로 알림 (소리·튜토리얼·토스트·메모라이즈·시전은 상태가 함). 메모라이즈 모드로 펼쳤는지는 MemorizeModeChanged로 알림 (상태가 메모라이즈 칸 줄에). 패드 갈무리 중엔 입력을 막고 못 덮음. 표지 마법진은 CodexEmblemCalculator, 장·패드 마법진은 MagicCircleLayoutCalculator</summary>
```

2. `PracticeMode` enum 교체:

```csharp
        enum PracticeMode
        {
            /// <summary>연습 (완성해도 시전 안 함)</summary>
            Practice,

            /// <summary>메모라이즈 (완성하면 단축키 칸에 넣음. 오늘 기회가 있거나 바꾸는 중일 때만)</summary>
            Memorize,

            /// <summary>마법 발동 (완성하면 시전. 숲에서만)</summary>
            Cast,
        }
```

3. `_canCast` 필드 아래에 추가:

```csharp
        /// <summary>'메모라이즈'를 쓸 수 있는지 묻는 함수 (Open이 받음. 오늘 기회가 있거나 바꾸는 중. 없으면 null)</summary>
        Func<bool> _canMemorize;

        /// <summary>마지막으로 알린 '메모라이즈 모드로 펼침'</summary>
        bool _memorizeShown;
```

4. `IsCasting` 프로퍼티 아래에 추가:

```csharp
        /// <summary>'마법 발동' 모드로 그리는 중인지 (Esc는 취소 대신 일시정지 메뉴, 그림은 남음)</summary>
        public bool IsCastDrawing => IsCasting && !_tracing && _mode == PracticeMode.Cast && _canCast;

        /// <summary>'메모라이즈'를 쓸 수 있는지</summary>
        bool CanMemorize => _canMemorize != null && _canMemorize();
```

5. `MagicCast` 이벤트 아래에 추가:

```csharp
        /// <summary>'메모라이즈' 마법진 완성 (다중 룬 마법, 룬 주문의 룬. 둘 중 하나). 상태가 메모라이즈 캡슐에 넣음</summary>
        public event Action<SpellSO, RuneSO> MemorizeDrawn;

        /// <summary>메모라이즈 모드로 펼쳤는지가 바뀜 (펼친 동안 메모라이즈 모드면 true). 상태가 메모라이즈 칸 줄에 넣음</summary>
        public event Action<bool> MemorizeModeChanged;
```

6. `Awake`의 모드 토글 두 줄 교체:

```csharp
            _view.PracticeMode.onValueChanged.AddListener(on => { if (on) SetMode(PracticeMode.Practice); });
            _view.MemorizeMode.onValueChanged.AddListener(on => { if (on) SetMode(PracticeMode.Memorize); });
            _view.CastMode.onValueChanged.AddListener(on => { if (on) SetMode(PracticeMode.Cast); });
```

7. `Open` region 교체:

```csharp
        #region Open - 앉아서 쓰기 시작: 코덱스·연구 캡슐과 '마법 발동'·'메모라이즈'를 쓸 수 있는지 받아 장을 만들고 입력을 켬 (지금 모드를 못 쓰면 연습 모드로), 메모라이즈 모드인지 알림. 책은 덮인 채 (표지를 누르면 펼침)
        /// <param name="codex">익힌 룬·등록한 마법을 맡는 코덱스 캡슐</param>
        /// <param name="research">가진 연구·공부를 맡는 연구 캡슐</param>
        /// <param name="onLeave">일어나기를 누르면 할 일</param>
        /// <param name="canCast">'마법 발동'을 쓸 수 있는지 (숲의 손 코덱스만 true)</param>
        /// <param name="canMemorize">'메모라이즈'를 쓸 수 있는지 묻는 함수 (오늘 기회가 있거나 바꾸는 중)</param>
        public void Open(CodexService codex, ResearchService research, Action onLeave, bool canCast, Func<bool> canMemorize)
        {
            if (_view == null) return;
            _codex = codex ?? throw new ArgumentNullException(nameof(codex));
            _research = research ?? throw new ArgumentNullException(nameof(research));
            _onLeave = onLeave;
            _canCast = canCast;
            _canMemorize = canMemorize;
            if ((_mode == PracticeMode.Cast && !canCast) || (_mode == PracticeMode.Memorize && !CanMemorize)) _mode = PracticeMode.Practice;
            RefreshModes();
            BuildPages();
            SetSeated(true);
            NotifyMemorizeMode();
        }
        #endregion
```

8. `Release` region 교체:

```csharp
        #region Release - 따라 그리기를 끝내고 그리기·목록·드롭다운을 지우고 현장 시전 막기를 풀고 입력을 막고 판 데이터를 놓음
        void Release()
        {
            HideCategories();
            EndTrace();
            _view.Draw.End();
            ClearItems(_listItems);
            _castBlocked = false;
            SetSeated(false);
            _codex = null;
            _research = null;
            _researchItem = null;
            _onLeave = null;
            _canMemorize = null;
            NotifyMemorizeMode();
        }
        #endregion
```

9. `RefreshModes` region 교체, 그 아래에 `SetMode`·`NotifyMemorizeMode` 추가:

```csharp
        #region RefreshModes - 모드 토글을 지금 모드에 맞춤 (알림 없이. 토글 그룹이 다 끄지 않게 켤 쪽 먼저), '메모라이즈'·'마법 발동'은 쓸 수 있을 때만 누름
        void RefreshModes()
        {
            // 켤 토글
            UnityEngine.UI.Toggle on = _mode == PracticeMode.Cast ? _view.CastMode : _mode == PracticeMode.Memorize ? _view.MemorizeMode : _view.PracticeMode;
            on.SetIsOnWithoutNotify(true);
            foreach (UnityEngine.UI.Toggle toggle in new[] { _view.PracticeMode, _view.MemorizeMode, _view.CastMode })
                if (toggle != on) toggle.SetIsOnWithoutNotify(false);
            _view.MemorizeMode.interactable = CanMemorize;
            _view.CastMode.interactable = _canCast;
        }
        #endregion

        #region SetMode - 모드 토글을 누름: 모드를 바꾸고 메모라이즈 모드인지 알림
        /// <param name="mode">누른 모드</param>
        void SetMode(PracticeMode mode)
        {
            _mode = mode;
            NotifyMemorizeMode();
        }
        #endregion

        #region NotifyMemorizeMode - 펼친 동안 메모라이즈 모드인지가 바뀌었으면 알림
        void NotifyMemorizeMode()
        {
            // 지금 메모라이즈 모드로 펼쳤는지
            bool on = IsOpen && _mode == PracticeMode.Memorize;
            if (on == _memorizeShown) return;
            _memorizeShown = on;
            MemorizeModeChanged?.Invoke(on);
        }
        #endregion
```

10. `OnPracticeDone` region 교체:

```csharp
        #region OnPracticeDone - 주문 연습 완성 뒤: '마법 발동' 모드이고 쓸 수 있으면 시전을 알리고(상태가 현장 시전에 넘김), '메모라이즈' 모드면 메모라이즈 완성을 알리고(상태가 칸에 넣음), 아니면 연습 완성을 알림 (상태가 소리·튜토리얼. 그려서는 등록 안 됨)
        /// <param name="entry">완성한 항목</param>
        void OnPracticeDone(PageEntry entry)
        {
            if (_mode == PracticeMode.Cast && _canCast) MagicCast?.Invoke(entry.Spell, entry.Rune);
            else if (_mode == PracticeMode.Memorize) MemorizeDrawn?.Invoke(entry.Spell, entry.Rune);
            else PracticeCompleted?.Invoke(entry.Spell, entry.Rune);
        }
        #endregion
```

### `Assets/Scripts/Hub/Desk/DeskService.cs`

**추가/변경 내용:**

1. `Sit` region 교체:

```csharp
        #region Sit - 책상에 앉음: 커서를 풀고 머리를 책상 시점으로 옮긴 뒤 코덱스를 엶 (코덱스·연구 캡슐과 메모라이즈를 쓸 수 있는지 묻는 함수를 넘김, 일어나기 버튼은 TryLeave). 이미 앉았으면 무시
        /// <param name="codex">코덱스 캡슐 (판정·이름·등록. 상태가 만듦)</param>
        /// <param name="research">연구 캡슐 (가진 연구·공부. 상태가 만듦)</param>
        /// <param name="canMemorize">'메모라이즈'를 쓸 수 있는지 묻는 함수 (오늘 기회가 있거나 바꾸는 중. 상태가 넘김)</param>
        public void Sit(CodexService codex, ResearchService research, Func<bool> canMemorize)
        {
            if (codex == null) throw new ArgumentNullException(nameof(codex));
            if (research == null) throw new ArgumentNullException(nameof(research));
            if (IsActive) return;
            IsActive = true;
            Cursor.lockState = CursorLockMode.None;
            _sequence.Enter(_head, _seat, () => _codex.Open(codex, research, TryLeave, false, canMemorize));
        }
        #endregion
```

### `Assets/Scripts/Player/HandsController.cs`

메모라이즈를 쓸 수 있는지 묻는 함수를 받아 코덱스에 넘기고, 메모라이즈 알림을 넘겨줌. 단축키 시전 전에 상태가 `TryClose`로 덮음. '마법 발동'으로 그리는 중엔 Esc·C를 안 먹음 (갈무리 없는 취소를 막음).

**추가/변경 내용:**

1. 클래스 summary 교체:

```csharp
    /// <summary>1인칭 두 손 (Player 프리팹 Head/Hands): 왼손에 코덱스, 오른손에 지팡이. 코덱스 키(C)를 누르면 왼손이 올라오며 코덱스가 눈앞에 펼쳐짐 (화면을 다 가리지 않는 월드 물건, 시간은 계속 흐름). 다시 누르거나 Esc·닫기 버튼이면 덮고 내림 (코덱스 갈무리 중엔 못 덮음, 그리는 중엔 그리기 취소. '마법 발동'으로 그리는 중엔 C·Esc를 안 먹음: 우클릭으로 취소). 단축키 시전 전엔 상태가 TryClose로 덮음. 펼친 동안 시점·상호작용을 막고 걷기는 됨 (그리는 중·갈무리 중엔 걷기도 막음). 현장 시전 잠금(조준·갈무리)은 상태가 SetCastLock으로 넣고, 펼친 채 조준하면 커서를 잠그고 시점을 풂 (그동안 코덱스 입력은 막음). 처음엔 꺼져 있고 켜고 끄는 건 상태가 함. 여관 방에서 손을 비우는 것, 화면 글자는 상태가 함</summary>
```

2. `_canCast` 필드 아래에 추가:

```csharp
        /// <summary>펼친 코덱스에서 '메모라이즈'를 쓸 수 있는지 묻는 함수 (Init이 받음)</summary>
        Func<bool> _canMemorize;
```

3. `MagicCast` 이벤트 아래에 추가:

```csharp
        /// <summary>손에 든 코덱스의 '메모라이즈' 마법진 완성 (다중 룬 마법, 룬 주문의 룬. 둘 중 하나). 상태가 메모라이즈 캡슐에 넣음</summary>
        public event Action<SpellSO, RuneSO> MemorizeDrawn
        {
            add => _book.MemorizeDrawn += value;
            remove => _book.MemorizeDrawn -= value;
        }

        /// <summary>손에 든 코덱스를 메모라이즈 모드로 펼쳤는지가 바뀜. 상태가 메모라이즈 칸 줄에 넣음</summary>
        public event Action<bool> MemorizeModeChanged
        {
            add => _book.MemorizeModeChanged += value;
            remove => _book.MemorizeModeChanged -= value;
        }
```

4. `Init` region 교체:

```csharp
        #region Init - 코덱스·연구 캡슐과 '마법 발동'·'메모라이즈'를 쓸 수 있는지 받고 손에 든 코덱스 표지를 채움
        /// <param name="codex">익힌 룬·등록한 마법을 맡는 코덱스 캡슐</param>
        /// <param name="research">가진 연구·공부를 맡는 연구 캡슐</param>
        /// <param name="playerName">표지에 쓸 플레이어 이름</param>
        /// <param name="runes">룬 전부 (표지·마법진 장식)</param>
        /// <param name="canCast">'마법 발동'을 쓸 수 있는지 (숲 true, 전초기지 false)</param>
        /// <param name="canMemorize">'메모라이즈'를 쓸 수 있는지 묻는 함수 (오늘 기회가 있거나 바꾸는 중)</param>
        public void Init(CodexService codex, ResearchService research, string playerName, IReadOnlyList<RuneSO> runes, bool canCast, Func<bool> canMemorize)
        {
            _codex = codex ?? throw new ArgumentNullException(nameof(codex));
            _research = research ?? throw new ArgumentNullException(nameof(research));
            _canCast = canCast;
            _canMemorize = canMemorize ?? throw new ArgumentNullException(nameof(canMemorize));
            _book.ShowCover(playerName, runes);
        }
        #endregion
```

5. `OnCodexPressed` region 머리 줄 교체 (본문 그대로):

```csharp
        #region OnCodexPressed - 코덱스 키: 펼쳐 보는 중이면 Esc와 같고 (그리는 중엔 그리기 취소, 아니면 덮음. '마법 발동'으로 그리는 중엔 안 먹음), 아니면 펼침
```

6. `HandleCancel` region 교체, 그 아래에 `TryClose` 추가:

```csharp
        #region HandleCancel - Esc: 펼쳐 보는 중이면 그리던 것(연습·메모라이즈·따라 그리기)을 갈무리 없이 취소하거나 코덱스를 덮음. 그랬으면 true (상태가 일시정지 메뉴를 안 엶). '마법 발동'으로 그리는 중엔 false (일시정지 메뉴, 그림은 남음)
        public bool HandleCancel()
        {
            if (!IsReading || _book.IsCastDrawing) return false;
            if (_book.IsCasting) _book.CancelCast();
            else Close();
            return true;
        }
        #endregion

        #region TryClose - 단축키 시전 전: 펼쳐 보는 중이면 덮음. 안 펼쳤거나 덮었으면 true, 그리는 중·장을 넘기는 중·갈무리 중이라 못 덮으면 false
        public bool TryClose()
        {
            if (!IsReading) return true;
            if (_book.IsCasting) return false;
            Close();
            return !IsReading;
        }
        #endregion
```

7. `Read` 안 `_book.Open(_codex, _research, Close, _canCast);` → `_book.Open(_codex, _research, Close, _canCast, _canMemorize);`

### `Assets/Scripts/Player/InteractDetector.cs` (전체 교체)

F는 누르는 순간 상호작용만 (`HoldSeconds`·`_tapOnRelease`·뗄 때 처리 없앰).

```csharp
using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Mage
{
    /// <summary>눈 앞 일정 거리 안에서 바라보는 상호작용 지점을 찾고, 상호작용 키(Player/Interact, 기본 F)를 누르는 순간 알림 (F는 상호작용만). 처음엔 꺼져 있고 켜고 끄는 건 상태가 함</summary>
    public sealed class InteractDetector : MonoBehaviour
    {
        /// <summary>상호작용 입력 액션 경로 (전역 액션, 기본 F)</summary>
        const string InteractActionPath = "Player/Interact";

        /// <summary>키 이름을 읽을 바인딩 그룹 (키보드·마우스)</summary>
        const string KeyboardMouseGroup = "Keyboard&Mouse";

        /// <summary>레이를 쏠 눈 (플레이어 머리. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _eye;

        /// <summary>닿는 거리 (m)</summary>
        [SerializeField, Min(0.1f)] float _range = 2.5f;

        /// <summary>레이가 맞을 레이어</summary>
        [SerializeField] LayerMask _mask = ~0;

        /// <summary>상호작용 입력. 없으면 null (Awake에서 에러 로그)</summary>
        InputAction _interact;

        /// <summary>레이에 맞은 것 (순서 없음. 매 프레임 다시 씀)</summary>
        readonly RaycastHit[] _hits = new RaycastHit[8];

        /// <summary>지금 바라보는 지점. 없으면 null</summary>
        public InteractPointView Target { get; private set; }

        /// <summary>바라보는 지점이 바뀜 (없어지면 null)</summary>
        public event Action<InteractPointView> TargetChanged;

        /// <summary>지점을 바라보며 상호작용 키를 누름</summary>
        public event Action<InteractPointView> Interacted;

        /// <summary>상호작용 키 이름 (안내 글용, 키보드 기준. 액션이 없으면 빈 문자열)</summary>
        public string KeyName => _interact != null
            ? _interact.GetBindingDisplayString(InputBinding.MaskByGroup(KeyboardMouseGroup))
            : string.Empty;

        #region Awake - 연결 확인, 상호작용 액션 찾기, 처음엔 꺼 둠 (Reveal에서 상태가 켬)
        void Awake()
        {
            if (_eye == null) Debug.LogError("[Interact] 눈 연결 안 됨");
            _interact = InputSystem.actions.FindAction(InteractActionPath);
            if (_interact == null) Debug.LogError($"[Interact] {InteractActionPath} 액션 없음");
            enabled = false;
        }
        #endregion

        #region OnEnable - 상호작용 키 누름 구독
        void OnEnable()
        {
            if (_interact != null) _interact.performed += OnInteract;
        }
        #endregion

        #region OnDisable - 구독 해제, 바라보던 지점 비움 (알림)
        void OnDisable()
        {
            if (_interact != null) _interact.performed -= OnInteract;
            SetTarget(null);
        }
        #endregion

        #region Update - 눈 앞으로 레이를 쏴서 맞은 것 중 자기 몸(플레이어 아래 콜라이더)을 뺀 가장 가까운 콜라이더(트리거 포함)의 지점 표지를 대상으로. 아래를 볼 때 자기 CharacterController에 먼저 맞아서
        void Update()
        {
            if (_eye == null) return;
            // 레이에 맞은 수
            int count = Physics.RaycastNonAlloc(_eye.position, _eye.forward, _hits, _range, _mask, QueryTriggerInteraction.Collide);
            // 자기 몸을 뺀 가장 가까운 콜라이더와 거리
            Collider nearest = null;
            float best = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                // 이번에 맞은 콜라이더
                Collider hit = _hits[i].collider;
                if (hit == null || hit.transform.IsChildOf(transform) || _hits[i].distance >= best) continue;
                best = _hits[i].distance;
                nearest = hit;
            }
            SetTarget(nearest != null ? nearest.GetComponentInParent<InteractPointView>() : null);
        }
        #endregion

        #region SetTarget - 대상이 바뀌었을 때만 바꾸고 알림
        /// <param name="target">새 대상 (없으면 null)</param>
        void SetTarget(InteractPointView target)
        {
            if (target == Target) return;
            Target = target;
            TargetChanged?.Invoke(target);
        }
        #endregion

        #region OnInteract - 상호작용 키를 누름: 바라보는 지점에 바로 알림
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnInteract(InputAction.CallbackContext context)
        {
            if (Target != null) Interacted?.Invoke(Target);
        }
        #endregion
    }
}
```

### `Assets/Scripts/Core/RunEntry.cs`

**추가/변경 내용:**

1. `Research` 프로퍼티 아래에 추가:

```csharp
        /// <summary>지금 마나 (ManaService만 만짐. 씬을 넘어도 그대로)</summary>
        public ManaEntry Mana { get; } = new();

        /// <summary>단축키 칸·메모라이즈 기회가 있는 날 (MemorizeService만 만짐)</summary>
        public MemorizeEntry Memorize { get; } = new();
```

### `Assets/Scripts/Managers/DataManager.cs`

**추가/변경 내용:**

1. `Spells` 프로퍼티 아래에 추가:

```csharp
        /// <summary>새 판에 등록해 주는 다중 룬 마법 (Boot에서 연결: 마나 탄·마나 회복. 도감 주문 목록에도 있어야 코덱스에 나옴)</summary>
        [SerializeField] SpellSO[] _starterSpells;

        /// <summary>새 판에 등록해 주는 다중 룬 마법 (연결 순서, 읽기 전용)</summary>
        public IReadOnlyList<SpellSO> StarterSpells => _starterSpells;
```

2. `InitSingleton` region 머리 줄 교체, `ValidateSpells();` 아래에 `ValidateStarterSpells();`:

```csharp
        #region InitSingleton - 팁·튜토리얼·직업·의뢰·주문·시작 주문 목록 검사, 룬 목록 검사: 비었는지, 빈 칸, 빈 id, id 겹침, 룬 그림·결합 재료·띠 자리
```

3. `ValidateSpellRunes` region 위에 추가:

```csharp
        #region ValidateStarterSpells - 시작 주문 검사: 빈 칸, 도감 주문 목록에 없음 (없으면 코덱스에 안 나옴). 비면 빈 목록
        void ValidateStarterSpells()
        {
            _starterSpells ??= Array.Empty<SpellSO>();
            for (int i = 0; i < _starterSpells.Length; i++)
            {
                // 검사할 시작 주문
                SpellSO spell = _starterSpells[i];
                if (spell == null)
                    Debug.LogError($"[Data] 시작 주문 {i}번 칸 비어 있음");
                else if (Array.IndexOf(_spells, spell) < 0)
                    Debug.LogError($"[Data] 시작 주문 {spell.name}이 주문 목록에 없음");
            }
        }
        #endregion
```

### `Assets/Scripts/Flow/CharacterCreationState.cs`

**추가/변경 내용:**

1. `StartRun` region 교체:

```csharp
        #region StartRun - 이름을 판 데이터에 넣고 고른 룬(카드 순서)을 코덱스 캡슐로 익히고 시작 주문(마나 탄·마나 회복)을 등록한 뒤 전초기지로 (첫 도착이라 역마차 연출부터. 단축키 칸은 비운 채, 첫날 메모라이즈 기회)
        /// <param name="playerName">앞뒤 공백을 지운 이름</param>
        void StartRun(string playerName)
        {
            Game.Run.PlayerName = playerName;
            // 이번 판 코덱스 캡슐
            var codex = new CodexService(Game.Run.Codex, DataManager.Instance.Spells, DataManager.Instance.Runes);
            codex.SetLearned(_creation.ChosenRunes());
            foreach (SpellSO spell in DataManager.Instance.StarterSpells) codex.RegisterSpell(spell);
            Game.ChangeState(new HubState());
        }
        #endregion
```

### `Assets/Scripts/UI/Views/FieldView.cs`

**추가/변경 내용:**

1. `_hands` 필드 아래에 추가:

```csharp
        /// <summary>메모라이즈 칸 줄 (MemorizeBar 프리팹, 화면 가운데 아래. 인스펙터에서만 연결)</summary>
        [SerializeField] MemorizeBarController _memorizeBar;
```

2. `Hands` 프로퍼티 아래에 추가:

```csharp
        /// <summary>메모라이즈 칸 줄</summary>
        public MemorizeBarController MemorizeBar => _memorizeBar;
```

### `Assets/Scripts/UI/Views/HubView.cs`

**추가/변경 내용:**

1. `_hands` 필드 아래에 추가:

```csharp
        /// <summary>메모라이즈 칸 줄 (MemorizeBar 프리팹, 화면 가운데 아래. 인스펙터에서만 연결)</summary>
        [SerializeField] MemorizeBarController _memorizeBar;
```

2. `Hands` 프로퍼티 아래에 추가:

```csharp
        /// <summary>메모라이즈 칸 줄</summary>
        public MemorizeBarController MemorizeBar => _memorizeBar;
```

### `Assets/Scripts/Flow/FieldState.cs`

마나·메모라이즈 캡슐을 만들어 현장 시전·손·칸 줄에 넘기고, 단축키(`Player/Memorize`)를 받아 칸 주문을 현장 시전에 넘김 (펼친 코덱스는 덮고). 메모라이즈 완성 → 칸·토스트, 메모라이즈 모드 → 칸 줄, 시전 끝 → 칸 테두리 끔, 코덱스를 덮으면 바꾸기 끝. Esc는 양피지·조준 중엔 안 먹음 (일시정지 메뉴).

**추가/변경 내용:**

1. 클래스 summary 교체:

```csharp
    /// <summary>숲. 전초기지를 둘러싼 원형 3지역 회색 숲에 마법사·용병·적(쓰러뜨린 적은 쓰러진 자리에 시체), 지역마다 차원문(24m 안에 가면 발견), 1지역 고블린 던전(지하, 보스)을 두고 현장 시전·안개 지도·시계·12시 안내(전투 중엔 숨김)를 켬. 숲이 70% 넘게 빈 채 나갔으면 들어올 때 가장 가까운 차원문의 리셋 연출 뒤 시체가 일어남. 숲 가운데 전초기지 정문에서 F로 귀환, 소탕 대상을 다 쓰러뜨리면 의뢰 목표 달성 (기간은 접수원 보고 때 따짐). 하루가 지날 때마다 원정 식량을 인원만큼 먹고 모자라면 굶음. 왼손에 든 코덱스를 C로 펼쳐 연구를 공부하고 메모라이즈 모드로 그린 주문을 단축키 칸에 넣음 (시간은 계속 흐름). 단축키(` 1~9 0)를 누르면 그 칸 주문을 HUD 양피지에 띄워 시전 (펼친 코덱스는 덮음). 죽으면 금화를 떨구고 덮개 밑에서 용병 도망을 빠르게 돌린 뒤 여관 방 침대(방값 기간이 아니면 정문)에서 부활. 숲 적·의뢰·원정·용병·던전·숲 리셋·차원문·떨어진 금화·임무 일지·코덱스·연구·마나·메모라이즈는 캡슐이 맡고, 여기선 캡슐을 만들어 이음 (토스트·금화·목표·튜토리얼·화면 전환·시전 소리·벌칙·조작 잠금)</summary>
```

2. `MapActionPath` 아래에 추가:

```csharp
        /// <summary>단축키 입력 액션 경로 (전역 액션, ` 1~9 0. 칸 번호 = 바인딩 순서)</summary>
        const string MemorizeActionPath = "Player/Memorize";
```

3. `_expedition` 필드 아래 `_map` 필드를 이것으로 교체 (위에 마나·메모라이즈 캡슐, 아래에 단축키 입력):

```csharp
        /// <summary>마나 캡슐 (현장 시전·메모라이즈 칸 줄에 넘김)</summary>
        ManaService _mana;

        /// <summary>메모라이즈 캡슐 (단축키 칸. 메모라이즈 칸 줄에 넘김)</summary>
        MemorizeService _memorize;

        /// <summary>지도 탭 입력 (Exit에서 구독 해제)</summary>
        InputAction _map;

        /// <summary>단축키 입력 (Exit에서 구독 해제)</summary>
        InputAction _memorizeKey;
```

4. `OnSceneReady` region 머리 줄 교체:

```csharp
        #region OnSceneReady - 현장 규칙(보관 장소 = 던전 입구 밖)·숲 지역·안개 지도(둥근 숲 안만 진행도)와 캡슐(의뢰·임무 일지·원정·숲 리셋·차원문·숲 적·용병·던전·떨어진 금화·코덱스·연구)을 만들어 잇고(숲 적 → 의뢰 소탕 대상·리셋 시체, 차원문 발견 → 토스트, 몬스터가 보관한 금화 → 던전, 시전 성공·실패 → 소리·벌칙, 시전 조작 잠금·방호막 → 플레이어·몸·감지기, 손에 든 코덱스 판정 → 소리·튜토리얼, 메모라이즈 완성 → 칸·토스트, 메모라이즈 모드 → 칸 줄, 시전 끝 → 칸 테두리, 연구 다 배움 → 코덱스·토스트, 메뉴 임무 일지·주문 도감·지도에 출처), 차원문을 놓고, 마법사를 입구에, 용병·숲 적·던전·떨어진 금화를 놓고, 시전·안개·시계·HUD·지도(발견한 차원문 포함)를 연결, 목표를 정함 (덮개 밑)
```

5. `OnSceneReady`의 `_view.Cast.Init(_service, _view.PlayerUnit);`·`_view.Cast.CastAccepted += OnCastAccepted;` 두 줄 교체:

```csharp
            _mana = new ManaService(run.Mana);
            _view.Cast.Init(_service, _view.PlayerUnit, _mana);
            _view.Cast.CastAccepted += OnCastAccepted;
            _view.Cast.CastEnded += OnCastEnded;
```

6. `OnSceneReady`의 `_view.Hands.Init(...)` ~ `_view.Hands.ReadingChanged += OnReadingChanged;` 교체 (`_research.Learned += OnResearchLearned;` 바로 아래):

```csharp
            _memorize = new MemorizeService(run.Memorize, () => _view.Clock.Day);
            _view.Hands.Init(_codex, _research, run.PlayerName, DataManager.Instance.Runes, true, () => _memorize.CanEdit);
            _view.Hands.PracticeCompleted += OnPracticeCompleted;
            _view.Hands.MagicCast += OnMagicCast;
            _view.Hands.MemorizeDrawn += OnMemorizeDrawn;
            _view.Hands.MemorizeModeChanged += OnMemorizeModeChanged;
            _view.Hands.ReadingChanged += OnReadingChanged;
            _view.MemorizeBar.Bind(_memorize, _mana);
```

7. `Reveal` region 머리 줄 교체, M 구독 `else Debug.LogError(...)` 줄 아래에 추가:

```csharp
        #region Reveal - 커서 잠금, 지점·죽음·전투 상황 구독, 시계 하루 → 식량, M·단축키 구독, 차원문 발견 확인 시작. 리셋이면 조작·HUD를 끄고 마법사에서 가장 가까운 차원문으로 연출 → 끝나면 OnResetFinished, 아니면 바로 조작 시작 (로딩창을 넘길 때 누른 키는 구독 전이라 안 들어감)
```

```csharp
            _memorizeKey = InputSystem.actions.FindAction(MemorizeActionPath);
            if (_memorizeKey != null) _memorizeKey.performed += OnMemorizeKey;
            else Debug.LogError($"[Field] {MemorizeActionPath} 액션 없음. 단축키 시전을 못 함");
```

8. `Exit` region 머리 줄 교체. `_view.Hud.Minimap.Unbind();` 아래에 `_view.MemorizeBar.Unbind();`, `if (_map != null) _map.performed -= OnMapPressed;` 아래에 `if (_memorizeKey != null) _memorizeKey.performed -= OnMemorizeKey;`:

```csharp
        #region Exit - 도망 시뮬·차원문 확인을 멈추고 게임 속도를 되돌림, 구독·캡슐 연결 해제, 조작 끔, HUD·메모라이즈 칸 줄·지도·임무 일지·주문 도감 출처를 놓음, 안내 숨김 풀고 정리, 자막 숨김, 커서 풂
```

9. `Unwire`: `_view.Cast.CastAccepted -= OnCastAccepted;` 아래에 `_view.Cast.CastEnded -= OnCastEnded;`, `_view.Hands.MagicCast -= OnMagicCast;` 아래에 `_view.Hands.MemorizeDrawn -= OnMemorizeDrawn;`·`_view.Hands.MemorizeModeChanged -= OnMemorizeModeChanged;`
10. `HandleCancel` region 교체:

```csharp
        #region HandleCancel - 죽어서 마을로 가는 중엔 Esc를 먹고, 양피지에 그리거나 조준하는 중이면 안 먹음 (일시정지 메뉴, 그림·조준은 남음), 코덱스를 펼쳤으면 손이 처리 (연습·메모라이즈 그리는 중엔 그리기 취소, 아니면 덮음. 일시정지 메뉴 안 엶)
        public override bool HandleCancel() => _dying || (_view != null && !_view.Cast.IsBusy && _view.Hands.HandleCancel());
        #endregion
```

11. `OnCastControlLock` region 위에 추가:

```csharp
        #region OnCastEnded - 양피지·조준이 끝남 (현장 시전 알림): 메모라이즈 칸 테두리를 끔 (씬이 내려갔으면 무시)
        void OnCastEnded()
        {
            if (_view == null) return;
            _view.MemorizeBar.SetActive(-1);
        }
        #endregion

        #region OnMemorizeKey - 단축키(` 1~9 0): 그 칸에 주문이 있고 현장 시전이 받을 수 있으면 (펼친 코덱스는 덮고) HUD 양피지에 띄워 그리기 시작, 칸 테두리. 빈 칸·양피지·조준·갈무리 중·조작이 꺼졌거나 못 덮으면 무시 (마나 모자람·효과 없음은 현장 시전이 알림)
        /// <param name="context">입력 정보 (누른 키)</param>
        void OnMemorizeKey(InputAction.CallbackContext context)
        {
            if (_view == null || _dying) return;
            // 누른 칸 (바인딩 순서)
            int slot = context.action.GetBindingIndexForControl(context.control);
            if (!_memorize.TryGet(slot, out SpellSO spell, out RuneSO rune)) return;
            if (!_view.Cast.CanBegin(spell, rune) || !_view.Hands.TryClose()) return;
            if (_view.Cast.Begin(spell, rune)) _view.MemorizeBar.SetActive(slot);
        }
        #endregion
```

12. `OnCastInteractLock` region 머리 줄 교체:

```csharp
        #region OnCastInteractLock - 현장 시전 그리기·조준·갈무리 동안 상호작용을 막음: 상호작용 감지기를 끄고 켬 (코덱스를 펼쳐 보는 중이면 꺼 둔 채. 씬이 내려갔으면 무시)
```

13. `OnReadingChanged` region 교체:

```csharp
        #region OnReadingChanged - 손에 든 코덱스를 펼치거나 덮음 (손 알림): 펼친 동안 조준점을 숨김, 펼치면 코덱스 튜토리얼 배움, 덮으면 메모라이즈 바꾸기 끝 (Play를 끌 때처럼 HUD가 먼저 지워졌으면 무시)
        /// <param name="reading">펼쳤는지</param>
        void OnReadingChanged(bool reading)
        {
            if (_view == null || _view.Hud == null) return;
            _view.Cast.SetReading(reading);
            if (reading) TutorialManager.Instance.MarkLearned(CodexTutorialId);
            else _memorize.EndEditing();
        }
        #endregion
```

14. `OnMagicCast` region 위에 추가:

```csharp
        #region OnMemorizeDrawn - 손에 든 코덱스의 '메모라이즈' 마법진 완성 (코덱스 알림): 연습 완성과 같게 소리·주문 그리기 배움, 메모라이즈 캡슐에 넣고 결과 토스트 (넣음·칸이 다 참·이미 넣음·기회 없음)
        /// <param name="spell">완성한 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">완성한 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        void OnMemorizeDrawn(SpellSO spell, RuneSO rune)
        {
            OnPracticeCompleted(spell, rune);
            // 넣은 결과
            MemorizeResult result = _memorize.Memorize(spell, rune);
            UIManager.Instance.ShowToast(CodexTable, MemorizeService.ResultKey(result), spell != null ? spell.Name.GetLocalizedString() : CodexService.RuneSpellName(rune));
        }
        #endregion

        #region OnMemorizeModeChanged - 손에 든 코덱스를 메모라이즈 모드로 펼쳤는지가 바뀜 (코덱스 알림): 메모라이즈 칸 줄에 넣음 (씬이 내려갔으면 무시)
        /// <param name="on">메모라이즈 모드로 펼쳤는지</param>
        void OnMemorizeModeChanged(bool on)
        {
            if (_view == null) return;
            _view.MemorizeBar.SetEditMode(on);
        }
        #endregion
```

### `Assets/Scripts/Flow/FieldState.Debug.cs`

**추가/변경 내용:**

1. 클래스 summary 교체:

```csharp
    /// <summary>숲 상태 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 디버그 패널(DebugWindow)에 붙일 곳(이 상태·현장 규칙·시계·캡슐)을 넘기고, 캡슐 여럿에 걸치는 조작(금화·무적·식량·소탕 끝냄·숲 적 쓰러뜨린 수·죽기·나갔다 다시 들어오기·파티 옮기기(차원문 근처 포함)·의뢰 마감날·숲 적 쓰러뜨리기·코덱스 주문으로 단축키 칸 채우기)을 캡슐 진입점과 실제 경로(OnPlayerDied·MarkLeaving·MoveParty·피해)로 만듦</summary>
```

2. `DebugTargets` region 교체, 그 아래에 `DebugFillSlots` 추가 (코덱스·메모라이즈 두 캡슐에 걸쳐 상태 partial에 둠):

```csharp
        #region DebugTargets - 조작을 붙일 곳: 기본(이 상태·튜토리얼 담당), 현장 규칙, 시계, 의뢰·숲 적·숲 리셋·차원문·떨어진 금화·던전·코덱스·연구 캡슐, 현장 시전, 메모라이즈·마나 캡슐 (씬 준비 전엔 기본만)
        public override IEnumerable<object> DebugTargets()
        {
            foreach (object target in base.DebugTargets()) yield return target;
            if (_view == null) yield break;
            yield return _service;
            yield return _view.Clock;
            yield return _quest;
            yield return _forest;
            yield return _reset;
            yield return _portals;
            yield return _loot;
            yield return _dungeon;
            yield return _codex;
            yield return _research;
            yield return _view.Cast;
            yield return _memorize;
            yield return _mana;
        }
        #endregion

        #region DebugFillSlots - 코덱스의 다중 룬 마법(도감 순서)으로 빈 단축키 칸을 채움 (오늘 기회를 주고 메모라이즈 캡슐 진입점으로 넣은 뒤 바꾸기 끝. 하나라도 넣으면 그날 기회는 씀)
        [DebugControl("메모라이즈", "코덱스 주문으로 칸 채우기")]
        string DebugFillSlots()
        {
            _memorize.GrantChance(_view.Clock.Day);
            // 넣은 수
            int count = 0;
            foreach (SpellSO spell in _codex.CollectedSpells())
                if (_memorize.Memorize(spell, null) == MemorizeResult.Done) count++;
            _memorize.EndEditing();
            return string.Format(CultureInfo.InvariantCulture, "{0}칸 채움", count);
        }
        #endregion
```

### `Assets/Scripts/Flow/HubState.cs`

마나·메모라이즈 캡슐을 만들어 칸 줄·책상·손에 넘김. 자고 일어나면 마나 가득·그날 기회, 죽었다 깨어나면 마나 가득, 잠 연출·첫 도착 연출 동안 칸 줄을 숨김. 책상·손 코덱스의 메모라이즈 완성 → 칸·토스트, 메모라이즈 모드 → 칸 줄, 덮거나 일어나면 바꾸기 끝. 칸 줄은 화면 글자(`Hud`)와 따로라 코덱스를 펼쳐도 보임.

**추가/변경 내용:**

1. 클래스 summary 교체:

```csharp
    /// <summary>전초기지. 첫 도착이면 역마차 연출부터. 1인칭으로 돌아다니며 상호작용 키(F)로 여관(방값 7일치·식량)·여관 방 책상(코덱스: 룬 주문·다중 룬 마법·주문 연습·연구. 방 밖에선 왼손에 든 코덱스를 C로 펼침)·여관 방 침대(자면 다음 날 아침, 마나가 가득 차고 그날 메모라이즈 기회)·길드(영입·게시판·의뢰 보고)·정문(경비병)을 씀 → 숲. 숲에서 죽어 깨어나면 마나가 가득. 들어올 때와 잠 깰 때 주가 바뀌었으면 새 영입 후보·게시판 의뢰가 옴 (여러 주가 지나도 한 번). 시계·여관·원정·영입·의뢰·연구·임무 일지·코덱스·책상·마나·메모라이즈는 캡슐이 맡고, 여기선 캡슐을 만들어 이음 (대화 선택지·금화·보상·토스트·목표·화면 글자·메모라이즈 칸 줄·화면 전환·잠 연출·주문 연습 소리). 단축키 칸은 보이기만 하고 시전은 안 됨</summary>
```

2. `_codex` 필드 아래에 추가:

```csharp
        /// <summary>마나 캡슐 (자고 일어나거나 죽었다 깨어나면 가득. 메모라이즈 칸 줄에 넘김)</summary>
        ManaService _mana;

        /// <summary>메모라이즈 캡슐 (단축키 칸·기회. 메모라이즈 칸 줄에 넘김)</summary>
        MemorizeService _memorize;
```

3. `OnSceneReady` region 머리 줄 교체:

```csharp
        #region OnSceneReady - 캡슐(시계·여관·원정·영입·의뢰·임무 일지·코덱스·연구·책상·마나·메모라이즈)을 만들어 잇고 (연구 다 배움 → 코덱스·토스트, 책상·손에 든 코덱스의 연습·따라 그리기 판정 → 소리·튜토리얼, 메모라이즈 완성 → 칸·토스트, 메모라이즈 모드 → 칸 줄, 메뉴 임무 일지·주문 도감에 출처), 게시판을 오늘에 맞추고 주가 바뀌었으면 새 후보·의뢰를 받음. 첫 도착이면 플레이어를 하차 지점에 두고 숨김·화면 글자 숨김(연출 뒤 켬), 숲에서 죽었으면 마나를 가득 채우고 여관 방 침대(방값 기간이 아니면 정문 안쪽), 숲에서 돌아왔으면 정문 밖, 아니면 시작 위치. 파티 수·금화·날짜 표시, 안내 글 숨김, 메모라이즈 칸 줄(첫 도착이면 연출 뒤 켬), 코덱스 표지(이름·마법진), 스태미나 막대
```

4. `OnSceneReady`의 `_research.Learned += OnResearchLearned;` ~ `_view.Hands.ReadingChanged += OnReadingChanged;` 교체:

```csharp
            _research.Learned += OnResearchLearned;
            _mana = new ManaService(run.Mana);
            _memorize = new MemorizeService(run.Memorize, () => _clock.Day);
            _view.Codex.PracticeCompleted += OnPracticeCompleted;
            _view.Codex.MemorizeDrawn += OnMemorizeDrawn;
            _view.Codex.MemorizeModeChanged += OnMemorizeModeChanged;
            _desk = new DeskService(_view.DeskSequence, _view.Codex, _view.Player.Head, _view.DeskSeat);
            _desk.Left += OnDeskLeft;
            _view.Hands.Init(_codex, _research, run.PlayerName, DataManager.Instance.Runes, false, () => _memorize.CanEdit);
            _view.Hands.PracticeCompleted += OnPracticeCompleted;
            _view.Hands.MemorizeDrawn += OnMemorizeDrawn;
            _view.Hands.MemorizeModeChanged += OnMemorizeModeChanged;
            _view.Hands.ReadingChanged += OnReadingChanged;
            _view.MemorizeBar.Bind(_memorize, _mana);
```

5. `OnSceneReady`의 `_view.Hud.SetActive(!_arriving);` 아래에 `_view.MemorizeBar.gameObject.SetActive(!_arriving);`, `_respawning = !_arriving && _arrival == HubArrival.FromDeath;` 아래에 `if (_respawning) _mana.Refill();`
6. `OnOpeningFinished` region 머리 줄 교체, `_view.Hud.SetActive(true);` 아래에 `_view.MemorizeBar.gameObject.SetActive(true);`:

```csharp
        #region OnOpeningFinished - 연출이 끝남: 도착 표시, 플레이어·화면 글자·메모라이즈 칸 줄 켜고 조작 시작 (연출 카메라는 이미 꺼져서 같은 프레임에 플레이어 카메라로 넘어감). 첫 목표를 정하고 동승 용병 대사 자막 → 끝나면 임무 일지 갱신 알림
```

7. `Exit` region 머리 줄 교체. `_view.Codex.PracticeCompleted -= OnPracticeCompleted;` 아래에 `_view.Codex.MemorizeDrawn -= OnMemorizeDrawn;`·`_view.Codex.MemorizeModeChanged -= OnMemorizeModeChanged;`, `_view.Hands.PracticeCompleted -= OnPracticeCompleted;` 아래에 `_view.Hands.MemorizeDrawn -= OnMemorizeDrawn;`·`_view.Hands.MemorizeModeChanged -= OnMemorizeModeChanged;`, `_view.Hands.ReadingChanged -= OnReadingChanged;` 아래에 `_view.MemorizeBar.Unbind();`:

```csharp
        #region Exit - 연출(첫 도착·잠) 중이면 알림 없이 멈춤, 알림 구독 해제, 책상이면 코덱스를 바로 덮고 머리를 바로 되돌림(책상 캡슐), 조작·지점 찾기 끔, 메모라이즈 칸 줄을 놓음, 커서 풀기, 조작 안내·자막 정리, 메뉴 임무 일지·주문 도감 출처를 놓음
```

8. `UseDesk`·`OnDeskLeft` region 교체:

```csharp
        #region UseDesk - 책상에 앉음: 조작·화면 글자를 끄고 책상 캡슐이 커서를 풀고 머리를 옮긴 뒤 코덱스를 엶 (코덱스·연구 캡슐과 메모라이즈를 쓸 수 있는지 묻는 함수를 넘김. 메모라이즈 칸 줄은 보임)
        void UseDesk()
        {
            if (_desk.IsActive) return;
            SetControl(false);
            _view.Hud.SetActive(false);
            _desk.Sit(_codex, _research, () => _memorize.CanEdit);
        }
        #endregion

        #region OnDeskLeft - 책상에서 일어나기 연출이 끝남 (책상 캡슐 알림): 메모라이즈 바꾸기 끝, 화면 글자·조작 켬
        void OnDeskLeft()
        {
            if (_view == null) return;
            _memorize.EndEditing();
            _view.Hud.SetActive(true);
            SetControl(true);
        }
        #endregion
```

9. `OnReadingChanged` region 교체, 그 아래에 `OnMemorizeDrawn`·`OnMemorizeModeChanged` 추가:

```csharp
        #region OnReadingChanged - 손에 든 코덱스를 펼치거나 덮음 (손 알림): 펼친 동안 화면 글자를 숨김 (책상과 같게. 메모라이즈 칸 줄은 보임), 펼치면 코덱스 튜토리얼 배움, 덮으면 메모라이즈 바꾸기 끝 (Play를 끌 때처럼 화면 글자가 먼저 지워졌으면 무시)
        /// <param name="reading">펼쳤는지</param>
        void OnReadingChanged(bool reading)
        {
            if (_view == null || _view.Hud == null) return;
            _view.Hud.SetActive(!reading);
            if (reading) TutorialManager.Instance.MarkLearned(CodexTutorialId);
            else _memorize.EndEditing();
        }
        #endregion

        #region OnMemorizeDrawn - 책상·손에 든 코덱스의 '메모라이즈' 마법진 완성 (코덱스 알림): 연습 완성과 같게 소리·주문 그리기 배움, 메모라이즈 캡슐에 넣고 결과 토스트 (넣음·칸이 다 참·이미 넣음·기회 없음)
        /// <param name="spell">완성한 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">완성한 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        void OnMemorizeDrawn(SpellSO spell, RuneSO rune)
        {
            OnPracticeCompleted(spell, rune);
            // 넣은 결과
            MemorizeResult result = _memorize.Memorize(spell, rune);
            UIManager.Instance.ShowToast(CodexTable, MemorizeService.ResultKey(result), spell != null ? spell.Name.GetLocalizedString() : CodexService.RuneSpellName(rune));
        }
        #endregion

        #region OnMemorizeModeChanged - 책상·손에 든 코덱스를 메모라이즈 모드로 펼쳤는지가 바뀜 (코덱스 알림): 메모라이즈 칸 줄에 넣음 (씬이 내려갔으면 무시)
        /// <param name="on">메모라이즈 모드로 펼쳤는지</param>
        void OnMemorizeModeChanged(bool on)
        {
            if (_view == null) return;
            _view.MemorizeBar.SetEditMode(on);
        }
        #endregion
```

10. `StartSleep` region 교체:

```csharp
        #region StartSleep - 자기: 대화를 닫고 잠 연출을 틀면(덮이면 날짜를 넘김, 걷히면 조작을 돌려줌) 조작·화면 글자·메모라이즈 칸 줄을 끔. 이미 도는 중이면 무시
        void StartSleep()
        {
            UIManager.Instance.HideDialogue();
            if (!_view.Sleep.Play(OnSleepBlack, OnSleepDone)) return;
            SetControl(false);
            _view.Hud.SetActive(false);
            _view.MemorizeBar.gameObject.SetActive(false);
        }
        #endregion
```

11. `OnSleepBlack` region 머리 줄 교체, `int day = _clock.Sleep();` 아래에 추가:

```csharp
        #region OnSleepBlack - 잠 연출이 다 덮음: 시계 캡슐로 다음 날 아침, 마나 가득·그날 메모라이즈 기회, 주가 바뀌었으면 새 후보·게시판, 그날로 방값이 끝났는지, 침대 옆에 세우고 잠 깬 글(날짜·주·새 주·방값 끝)과 날짜 표시·목표를 맞춤
```

```csharp
            _mana.Refill();
            _memorize.GrantChance(day);
```

12. `OnSleepDone` region 교체:

```csharp
        #region OnSleepDone - 잠 연출이 다 걷힘: 화면 글자·메모라이즈 칸 줄·조작을 켜고, 자는 사이 목표가 바뀌었으면 알림
        void OnSleepDone()
        {
            if (_view == null) return;
            _view.Hud.SetActive(true);
            _view.MemorizeBar.gameObject.SetActive(true);
            SetControl(true);
            if (_wakeObjectiveChanged) NotifyObjective();
        }
        #endregion
```

### `Assets/Scripts/Flow/HubState.Debug.cs`

**추가/변경 내용:**

1. `DebugTargets` region 교체:

```csharp
        #region DebugTargets - 조작을 붙일 곳: 기본(이 상태·튜토리얼 담당), 시계·코덱스·연구·메모라이즈·마나 캡슐 (씬 준비 전엔 기본만)
        public override IEnumerable<object> DebugTargets()
        {
            foreach (object target in base.DebugTargets()) yield return target;
            if (_view == null) yield break;
            yield return _clock;
            yield return _codex;
            yield return _research;
            yield return _memorize;
            yield return _mana;
        }
        #endregion
```

### `Assets/Tests/EditMode/SpellAimCalculatorTests.cs` (새 파일)

```csharp
using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage.Tests
{
    /// <summary>조준 단계 확인: 대상 룬 없음 = 방향, 특정 물체 = 목표, 좌표 = 자리, 범위 = 범위 자리, 둘이면 물체 먼저, 자신뿐이면 조준 없음, 결합 룬 재료 안의 대상 룬은 안 셈 (방호막 = 필드·속도·감소·자신은 바로 나감)</summary>
    public sealed class SpellAimCalculatorTests
    {
        /// <summary>테스트가 만든 룬 (끝나면 지움)</summary>
        readonly List<RuneSO> _made = new();

        /// <summary>불 룬</summary>
        RuneSO _fire;

        /// <summary>속도 룬</summary>
        RuneSO _velocity;

        /// <summary>자신 룬</summary>
        RuneSO _self;

        /// <summary>좌표 룬</summary>
        RuneSO _coordinate;

        /// <summary>특정 물체 룬</summary>
        RuneSO _target;

        /// <summary>범위 룬</summary>
        RuneSO _area;

        /// <summary>필드 룬 (좌표 + 확산 결합)</summary>
        RuneSO _field;

        #region SetUp - 시험에 드는 룬을 만듦 (id·카테고리만)
        [SetUp]
        public void SetUp()
        {
            _fire = MakeRune("fire", RuneCategory.Element);
            _velocity = MakeRune("velocity", RuneCategory.Physics);
            _self = MakeRune("self", RuneCategory.Target);
            _coordinate = MakeRune("coordinate", RuneCategory.Target);
            _target = MakeRune("target", RuneCategory.Target);
            _area = MakeRune("area", RuneCategory.Target);
            // 필드 재료 (확산)
            RuneSO spread = MakeRune("spread", RuneCategory.Operation);
            _field = MakeRune("field", RuneCategory.Shape, _coordinate, spread);
        }
        #endregion

        #region TearDown - 만든 룬을 지움
        [TearDown]
        public void TearDown()
        {
            foreach (RuneSO rune in _made) Object.DestroyImmediate(rune);
            _made.Clear();
        }
        #endregion

        #region NoTargetRuneAimsDirection - 화염 투사(불·속도): 방향 조준 하나
        [Test]
        public void NoTargetRuneAimsDirection()
        {
            Assert.That(SpellAimCalculator.Steps(new[] { _fire, _velocity }), Is.EqualTo(new[] { SpellAimStep.Direction }));
        }
        #endregion

        #region SelfOnlyHasNoAim - 대상 룬이 자신뿐: 조준 없음 (바로 나감)
        [Test]
        public void SelfOnlyHasNoAim()
        {
            Assert.That(SpellAimCalculator.Steps(new[] { _fire, _self }), Is.Empty);
        }
        #endregion

        #region CombinedRuneMaterialsAreNotCounted - 방호막(필드·속도·자신): 필드 재료의 좌표는 안 셈, 자신뿐이라 조준 없음
        [Test]
        public void CombinedRuneMaterialsAreNotCounted()
        {
            Assert.That(SpellAimCalculator.Steps(new[] { _field, _velocity, _self }), Is.Empty);
        }
        #endregion

        #region EachTargetRuneHasItsStep - 특정 물체 = 목표, 좌표 = 자리, 범위 = 범위 자리
        [Test]
        public void EachTargetRuneHasItsStep()
        {
            Assert.That(SpellAimCalculator.Steps(new[] { _fire, _target }), Is.EqualTo(new[] { SpellAimStep.Target }));
            Assert.That(SpellAimCalculator.Steps(new[] { _fire, _coordinate }), Is.EqualTo(new[] { SpellAimStep.Point }));
            Assert.That(SpellAimCalculator.Steps(new[] { _fire, _area }), Is.EqualTo(new[] { SpellAimStep.Area }));
        }
        #endregion

        #region ObjectComesFirst - 대상 룬이 둘이면 넣은 순서와 상관없이 물체를 먼저 고르고 자리 (자신은 다른 대상 룬이 있으면 무시)
        [Test]
        public void ObjectComesFirst()
        {
            Assert.That(SpellAimCalculator.Steps(new[] { _coordinate, _fire, _target }), Is.EqualTo(new[] { SpellAimStep.Target, SpellAimStep.Point }));
            Assert.That(SpellAimCalculator.Steps(new[] { _self, _target }), Is.EqualTo(new[] { SpellAimStep.Target }));
        }
        #endregion

        #region NullRunesThrow - 룬 목록이 없으면 예외
        [Test]
        public void NullRunesThrow()
        {
            Assert.Throws<ArgumentNullException>(() => SpellAimCalculator.Steps(null));
        }
        #endregion

        #region MakeRune - 시험용 룬을 만듦 (id·카테고리·결합 재료, 나머지는 기본값)
        /// <param name="id">룬 id</param>
        /// <param name="category">카테고리</param>
        /// <param name="materials">결합 재료 (없으면 낱개 룬)</param>
        RuneSO MakeRune(string id, RuneCategory category, params RuneSO[] materials)
        {
            // 만든 룬
            var rune = ScriptableObject.CreateInstance<RuneSO>();
            _made.Add(rune);
            // 룬 직렬화 값
            var data = new SerializedObject(rune);
            data.FindProperty("_id").stringValue = id;
            data.FindProperty("_category").intValue = (int)category;
            // 결합 재료 목록
            SerializedProperty list = data.FindProperty("_materials");
            list.arraySize = materials.Length;
            for (int i = 0; i < materials.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = materials[i];
            data.ApplyModifiedPropertiesWithoutUndo();
            return rune;
        }
        #endregion
    }
}
```

### `Assets/Tests/EditMode/MemorizeServiceTests.cs` (새 파일)

```csharp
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
```

### `Assets/Tests/EditMode/ManaServiceTests.cs` (새 파일)

```csharp
using NUnit.Framework;

namespace Mage.Tests
{
    /// <summary>마나 확인: 새 판은 가득, 쓰면 0까지만, 채우면 최대까지만, 마나가 안 드는 주문은 0에서도 됨, 자고 일어나면 가득</summary>
    public sealed class ManaServiceTests
    {
        #region NewRunIsFull - 새 판 마나는 가득 (100)
        [Test]
        public void NewRunIsFull()
        {
            // 새 판 마나
            var mana = new ManaService(new ManaEntry());
            Assert.That(mana.Value, Is.EqualTo(100f));
            Assert.That(mana.Max, Is.EqualTo(100f));
            Assert.That(mana.IsFull, Is.True);
        }
        #endregion

        #region SpendAndGainClamp - 쓰면 0 밑으로 안 내려가고, 채우면 최대 위로 안 올라감
        [Test]
        public void SpendAndGainClamp()
        {
            // 마나
            var mana = new ManaService(new ManaEntry());
            mana.Spend(30f);
            Assert.That(mana.Value, Is.EqualTo(70f));
            mana.Spend(500f);
            Assert.That(mana.Value, Is.EqualTo(0f));
            mana.Gain(25f);
            Assert.That(mana.Value, Is.EqualTo(25f));
            mana.Gain(500f);
            Assert.That(mana.Value, Is.EqualTo(100f));
        }
        #endregion

        #region FreeSpellWorksAtZero - 마나 0: 마나가 드는 주문은 못 쓰고, 안 드는 주문(마나 회복)은 됨
        [Test]
        public void FreeSpellWorksAtZero()
        {
            // 마나 0
            var mana = new ManaService(new ManaEntry { Value = 0f });
            Assert.That(mana.CanAfford(5f), Is.False);
            Assert.That(mana.CanAfford(0f), Is.True);
        }
        #endregion

        #region RefillFills - 자고 일어나면 가득
        [Test]
        public void RefillFills()
        {
            // 마나 12
            var mana = new ManaService(new ManaEntry { Value = 12f });
            Assert.That(mana.CanAfford(14f), Is.False);
            mana.Refill();
            Assert.That(mana.Value, Is.EqualTo(100f));
        }
        #endregion
    }
}
```

---

## Prefab 변경

공통: 새 글자는 `Assets/Localization/Prefabs/LocalizedText.prefab` (Auto Size 끔 그대로, 글자 크기·정렬은 칸마다). 장식 Image는 Raycast Target 끔.

### `Assets/Prefabs/World/Codex.prefab` (책상 코덱스·손에 든 코덱스가 같이 씀)

1. `PracticePage/Modes`: `PracticeMode`를 복제해 이름을 `MemorizeMode`로, PracticeMode 바로 다음 (자식 차례 PracticeMode, MemorizeMode, CastMode). 라벨 Codex/`codex.practice.mode.memorize`, Toggle `group` = Modes, Is On 끔
2. 토글 셋 너비 160 (모드 줄 안에 한 줄로. 라벨 글자 22·체크 칸 28 × 28 그대로)
3. 루트 `CodexView`: `_memorizeMode` → MemorizeMode의 Toggle
4. 저장 → 다시 열어 새 칸 연결 확인. Outpost·Forest 씬의 코덱스 인스턴스에 Modes override가 없는지 확인 (있으면 Revert)

### `Assets/Prefabs/World/AimMarker.prefab` (새로)

1. `Assets/Prefabs/World/Telegraph.prefab`을 복제해 이름 바꿈 (루트 크기 1, 자식 `Disc` = 지름 1m 얇은 원판, 콜라이더 없음)
2. `Disc` MeshRenderer 머티리얼 `Warning.mat` → `Assets/Art/Placeholder/Materials/ManaBurst.mat` (마나색 반투명)
3. 코드가 루트 크기를 (지름, 1, 지름)으로 바꾸고 시선이 닿은 땅에 놓음 (좌표 1m·범위 3m)

### `Assets/Prefabs/UI/MemorizeSlot.prefab` (새로)

루트 `MemorizeSlot`: RectTransform 76 × 76, `CanvasGroup`, `MemorizeSlotHandler`, `MemorizeSlotView`. 자식은 이 차례 (뒤가 위에 그려짐):

1. `Active`: Image 색 (1, 0.8, 0.3, 1), 늘림 앵커에 네 변 −4 (칸보다 4px 크게 = 시전 중 칸 테두리), Raycast Target 끔, 꺼 둠
2. `Editable`: Image 색 (0.45, 0.75, 1, 1), 늘림 앵커에 네 변 −3 (바꿀 수 있음 테두리), Raycast Target 끔, 꺼 둠
3. `Background`: Image 색 (0.08, 0.06, 0.05, 0.85), 늘림 앵커 0, Raycast Target 켬 (끌기·놓기·우클릭을 받음. 이벤트는 루트 Handler로 올라감)
4. `Name`: LocalizedText, 늘림 앵커 (offsetMin (4, 4), offsetMax (−4, −18)), 글자 15, 가운데 정렬, 줄바꿈 켬, Raycast Target 끔
5. `Key`: LocalizedText, 왼쪽 위 앵커·pivot (0, 1), 위치 (5, −2), 크기 40 × 18, 글자 14, 왼쪽 위 정렬, Raycast Target 끔
6. `Dim`: Image 검정 (0, 0, 0, 0.6), 늘림 앵커 0, Raycast Target 끔, 꺼 둠

루트 `MemorizeSlotView`: `_key` → Key의 LocalizeStringEvent, `_name` → Name의 LocalizeStringEvent, `_dim` → Dim, `_active` → Active, `_editable` → Editable, `_group` → 루트 CanvasGroup, `_handler` → 루트 MemorizeSlotHandler

### `Assets/Prefabs/UI/MemorizeBar.prefab` (새로)

루트 `MemorizeBar`: RectTransform 아래 가운데 앵커 (anchorMin·anchorMax (0.5, 0)), pivot (0.5, 0), 위치 (0, 24), 크기 896 × 76 (칸 11 × 76 + 사이 10 × 6), Image 없음. `MemorizeBarView`, `MemorizeBarController` (`_view` → 같은 오브젝트의 MemorizeBarView). 자식:

1. `Slots`: 늘림 앵커 0, HorizontalLayoutGroup (spacing 6, 가운데, Control Child Size·Force Expand 끔). 비워 둠 (칸 11개는 `Bind`가 만듦)
2. `ChanceText`: LocalizedText, 위 늘림 앵커 (anchorMin (0, 1), anchorMax (1, 1)), pivot (0.5, 0), 위치 (0, 6), 높이 28, 글자 18, 가운데 정렬, Raycast Target 끔, 꺼 둠

루트 `MemorizeBarView`: `_slots` → Slots, `_slotPrefab` → `MemorizeSlot.prefab`의 MemorizeSlotView, `_chanceText` → ChanceText의 LocalizeStringEvent

저장 → 다시 열어 칸 연결 확인 (빈 칸이 있으면 `Bind`가 콘솔 에러)

---

## 데이터 변경 (SO 에셋)

### 주문 (`Assets/Data/Spells/`)

| 에셋 | `_id` | `_runes` | 효과 | 마나 | 위력 | 범위 | 지속 |
|---|---|---|---|---|---|---|---|
| `ManaRecovery.asset` (새로) | mana_recovery | 마나, 자신 | ManaRecovery | 0 | 10 | 0 | 0 |

- 이름·설명 Spell/`spell.mana_recovery.name`·`.desc`, 연구 글 없음. 위력 = 초당 마나 (임시 값)
- 대상 룬이 자신뿐이라 조준 없이 바로 붙잡기 (`SpellAimCalculator`). 마나 0이라 마나가 없어도 씀

### `Assets/Scenes/Boot.unity` `Managers/DataManager`

- `_spells`: FlameShot, Fireball, Shield, ManaBolt, ManaRecovery (끝에 더함)
- `_starterSpells` (새 칸): ManaBolt, ManaRecovery

빌더 (에디터에서 한 번, 커밋 안 함. 다국어 단계에서 `Spell` 테이블에 새 키를 가져온 뒤, 열린 씬을 저장하고. `using Mage;`):

```csharp
// Spell 테이블 (LocalizedString 칸에 넣을 값)
var spellTable = UnityEditor.Localization.LocalizationEditorSettings.GetStringTableCollection("Spell");
// LocalizedString 칸에 테이블 키를 넣음
void SetKey(SerializedProperty property, UnityEditor.Localization.StringTableCollection table, string key)
{
    property.FindPropertyRelative("m_TableReference.m_TableCollectionName").stringValue = "GUID:" + table.SharedData.TableCollectionNameGuid.ToString("N");
    // 키 id (없으면 다국어를 먼저 가져와야 함)
    long id = table.SharedData.GetId(key);
    if (id == 0) Debug.LogError($"[Builder] {table.TableCollectionName}에 {key} 없음");
    property.FindPropertyRelative("m_TableEntryReference.m_KeyId").longValue = id;
}
// 1) 마나 회복 주문: 마나·자신, 마나 0, 위력 = 초당 마나 10
var spell = ScriptableObject.CreateInstance<SpellSO>();
AssetDatabase.CreateAsset(spell, "Assets/Data/Spells/ManaRecovery.asset");
var so = new SerializedObject(spell);
so.FindProperty("_id").stringValue = "mana_recovery";
SetKey(so.FindProperty("_name"), spellTable, "spell.mana_recovery.name");
SetKey(so.FindProperty("_description"), spellTable, "spell.mana_recovery.desc");
so.FindProperty("_kind").enumValueIndex = (int)SpellKind.Combat;
so.FindProperty("_fieldEffect").enumValueIndex = (int)SpellFieldEffect.ManaRecovery;
so.FindProperty("_manaCost").intValue = 0;
so.FindProperty("_power").floatValue = 10f;
var runeList = so.FindProperty("_runes");
runeList.arraySize = 2;
runeList.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<RuneSO>("Assets/Data/Runes/Mana.asset");
runeList.GetArrayElementAtIndex(1).objectReferenceValue = AssetDatabase.LoadAssetAtPath<RuneSO>("Assets/Data/Runes/Self.asset");
so.ApplyModifiedPropertiesWithoutUndo();
AssetDatabase.SaveAssets();
// 2) Boot DataManager: 주문 목록 끝에 마나 회복, 시작 주문 = 마나 탄·마나 회복
var manaBolt = AssetDatabase.LoadAssetAtPath<SpellSO>("Assets/Data/Spells/ManaBolt.asset");
var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Boot.unity");
var data = new SerializedObject(Object.FindFirstObjectByType<DataManager>());
var spellList = data.FindProperty("_spells");
spellList.arraySize++;
spellList.GetArrayElementAtIndex(spellList.arraySize - 1).objectReferenceValue = spell;
var starterList = data.FindProperty("_starterSpells");
starterList.arraySize = 2;
starterList.GetArrayElementAtIndex(0).objectReferenceValue = manaBolt;
starterList.GetArrayElementAtIndex(1).objectReferenceValue = spell;
data.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
```

만든 뒤: ManaRecovery를 다시 읽어 id·이름·설명 키·효과 ManaRecovery·마나 0·위력 10·룬 2 (마나·자신) 확인. Boot를 다시 열어 DataManager `_spells` 5 (끝이 ManaRecovery)·`_starterSpells` 2, Play 때 `[Data]` 에러 0

---

## 씬 변경

### `Assets/Scenes/Forest.unity`

1. `Canvas/Hud` 마지막 자식으로 `MemorizeBar.prefab` 인스턴스 (위치·크기는 프리팹 그대로: 화면 아래 가운데. 위쪽 조준 글(−70)·알림(−120)·상호작용 안내(−170)와 안 겹침)
2. `FieldView` `_memorizeBar` → 그 인스턴스의 MemorizeBarController
3. `FieldCastController` `_aimMarkerPrefab` → `Assets/Prefabs/World/AimMarker.prefab`
4. Player 프리팹 인스턴스의 `InteractDetector` `_tapOnRelease` override (켬) 정리: 칸이 코드에서 사라져 남은 override라 인스펙터 Overrides 드롭다운의 사용 안 하는 override 지우기로 뺌
5. 저장 → 다시 열어 연결 확인, 콘솔 에러 0

### `Assets/Scenes/Outpost.unity`

1. `Canvas` 자식 `Hud` 바로 다음에 `MemorizeBar.prefab` 인스턴스 (Hud 밖: 책상·손 코덱스를 펼쳐 화면 글자를 숨겨도 칸 줄은 보임. 오른쪽 아래 `SkipHint`는 첫 도착 연출 때만 보이고 그동안 칸 줄은 숨음)
2. `HubView` `_memorizeBar` → 그 인스턴스의 MemorizeBarController
3. 저장 → 다시 열어 연결 확인, 콘솔 에러 0

---

## 입력 변경

### `Assets/InputSystem_Actions.inputactions`

1. `Player` 액션 `Previous` (id `2776c80d-3c14-4091-8c56-d04ced07a2b0`)·`Next` (id `b7230bb6-fc9b-4f52-8b25-f5e19cb2c2ba`) 지움. 바인딩 넷도 지움: `<Keyboard>/1` (`1534dc16-a6aa-499d-9c3a-22b47347b52a`)·`<Gamepad>/dpad/left` (`25060bbd-a3a6-476e-8fba-45ae484aad05`)·`<Keyboard>/2` (`cbac6039-9c09-46a1-b5f2-4e5124ccb5ed`)·`<Gamepad>/dpad/right` (`e15ca19d-e649-4852-97d5-7fe8ccc44e94`). 쓰는 곳 없음 (1·2는 단축키가 씀)
2. `Player` 액션 `Memorize` 새로 (`Codex` 다음): type `Button`, id `66c6c79b-df6f-422f-bb28-da4cd4ee7559`, expectedControlType `Button`
3. `Memorize` 바인딩 11개 (groups `Keyboard&Mouse`), 이 차례 그대로 (바인딩 차례 = 칸 차례. Input Actions 창으로 넣으면 id는 저절로 생김):

| 칸 | path | id |
|---|---|---|
| 1 | `<Keyboard>/backquote` | `99993d81-01bb-444d-89d8-fc9e60bb1079` |
| 2 | `<Keyboard>/1` | `dc039cab-3de8-42bc-86ec-ca8a4bd039ac` |
| 3 | `<Keyboard>/2` | `87c5b8a9-197b-41c0-a2eb-56dabf2ea5dd` |
| 4 | `<Keyboard>/3` | `44011ad2-851d-44c3-9ccb-39735689cf75` |
| 5 | `<Keyboard>/4` | `23a2b008-9d5b-4872-bdfc-12bbb8240949` |
| 6 | `<Keyboard>/5` | `b50484e3-9471-4503-a218-3c9c599a1a00` |
| 7 | `<Keyboard>/6` | `60d6516f-bfa7-4dd6-b991-b0091bc50f02` |
| 8 | `<Keyboard>/7` | `266b99d3-544e-4b7e-b154-d6db5819665e` |
| 9 | `<Keyboard>/8` | `a4b1a651-6fab-4313-8fd1-908678f49679` |
| 10 | `<Keyboard>/9` | `5e331b58-8766-404f-891a-98ae4f03d82c` |
| 11 | `<Keyboard>/0` | `c439a7ab-e0df-4a35-a074-1891c516ead8` |

4. C# 클래스 생성은 꺼진 그대로 (코드는 `InputSystem.actions.FindAction`)

---

## 다국어 변경

원본은 Google 시트. 탭마다 고친 뒤 CSV로 받아 `Assets/Localization/CSV/{탭}.csv`에 덮어쓰고 `Import Tables from CSV` → Check Missing Translations·Check Missing Glyphs. en만 채우고 나머지 언어는 비움. plan-magic-circle의 다국어를 가져온 다음에 함.

### `Codex` 탭

| Key | Comment | ko | en |
|---|---|---|---|
| codex.practice.mode.memorize (새) | 주문 연습 모드 토글: 메모라이즈 (첫날·자고 일어난 날) | 메모라이즈 | Memorize |
| codex.memorize.key (새) | 단축키 칸 왼쪽 위 키 글. {0} 키 이름 | {0} | {0} |
| codex.memorize.chance (새) | 칸 줄 위 글: 오늘 메모라이즈 기회가 있음 | 오늘 메모라이즈할 수 있다 · 코덱스 '메모라이즈' | You can memorize today · Codex: Memorize |
| codex.memorize.chance_edit (새) | 칸 줄 위 글: 메모라이즈 모드로 펼침 (기회를 쓰기 전) | 주문을 그려 칸에 넣는다 · 칸은 끌어서 옮기고 우클릭으로 비움 | Draw a spell to put it in a slot · Drag to move a slot, right-click to empty it |
| codex.memorize.editing (새) | 칸 줄 위 글: 오늘 기회를 쓰고 바꾸는 중 (코덱스를 덮으면 끝) | 메모라이즈 중 · 코덱스를 덮으면 끝 | Memorizing · Close the codex to finish |
| codex.memorize.done (새) | 토스트: 칸에 넣음. {0} 주문 이름 | {0} 메모라이즈 | Memorized {0} |
| codex.memorize.full (새) | 토스트: 칸이 다 참. {0} 주문 이름 | 칸이 다 찼다 · 한 칸을 비워 | All slots are full · Empty one first |
| codex.memorize.duplicate (새) | 토스트: 이미 칸에 있는 주문. {0} 주문 이름 | {0}: 이미 메모라이즈했다 | {0} is already memorized |
| codex.memorize.no_chance (새) | 토스트: 오늘 기회가 없음 (펼친 사이 날이 바뀜). {0} 주문 이름 | 오늘은 메모라이즈 기회가 없다 · 자고 일어나면 생김 | No chance to memorize today · Sleep to get one |

### `Field` 탭

지움: `field.aim`

| Key | Comment | ko | en |
|---|---|---|---|
| field.aim.direction (새) | 조준 글: 방향 (대상 룬 없음). {0} 주문 이름 | {0} · 좌클릭 시전 · 우클릭 취소 | {0} · Left-click to cast · Right-click to cancel |
| field.aim.target (새) | 조준 글: 겨눈 목표에 시전. {0} 주문 이름, {1} 목표 이름 | {0} · {1} · 좌클릭 시전 · 우클릭 취소 | {0} · {1} · Left-click to cast · Right-click to cancel |
| field.aim.target_pick (새) | 조준 글: 목표를 고르고 다음 자리로 (특정 물체 + 좌표·범위). {0} 주문 이름, {1} 목표 이름 | {0} · {1} · 좌클릭으로 고름 · 우클릭 취소 | {0} · {1} · Left-click to choose · Right-click to cancel |
| field.aim.target_none (새) | 조준 글: 겨눈 목표 없음. {0} 주문 이름 | {0} · 겨눌 대상이 없다 · 우클릭 취소 | {0} · No target in sight · Right-click to cancel |
| field.aim.point (새) | 조준 글: 땅 자리 (좌표). {0} 주문 이름 | {0} · 자리를 좌클릭 · 우클릭 취소 | {0} · Left-click a spot · Right-click to cancel |
| field.aim.area (새) | 조준 글: 범위 자리. {0} 주문 이름 | {0} · 범위를 좌클릭 · 우클릭 취소 | {0} · Left-click an area · Right-click to cancel |
| field.channel (새) | 마나 회복 붙잡는 글. {0} 주문 이름 | {0} · 마나를 모으는 중 · 움직이면 풀림 | {0} · Gathering mana · Moving breaks it |
| field.note.no_target (새) | 목표 조준에서 겨눈 목표 없이 좌클릭 | 겨눌 대상이 없다 | No target in sight |
| field.note.mana_full (새) | 마나 회복: 마나가 가득 차서 끝남 | 마나가 가득 찼다 | Mana is full |
| field.note.channel_broken (새) | 마나 회복이 풀림 (움직임·다른 입력·새 시전). {0} 주문 이름 | {0} 풀림 | {0} broken |

`field.note.no_mana`·`.scroll`·`.rune_alone`·`.no_effect`는 그대로 (마나가 모자란 칸을 누를 때도 `no_mana`).

### `Spell` 탭

| Key | Comment | ko | en |
|---|---|---|---|
| spell.mana_recovery.name (새) | 주문 이름 | 마나 회복 | Mana Recovery |
| spell.mana_recovery.desc (새) | 주문 설명 (임시) | 몸 안의 마나를 가다듬는다. 걷거나 다른 행동을 하기 전까지 초마다 마나가 찬다. 마나가 없어도 쓸 수 있다 | Gathers the mana within you. Restores mana every second until you walk or do anything else. Works even with no mana. |

### `Cast` 탭

| Key | Comment | ko | en |
|---|---|---|---|
| cast.result.canceled | 그리기 취소 (선을 긋기 전 우클릭, 연습·메모라이즈의 Esc) | 취소 | Canceled |

Comment만 고침 (Esc·창은 숲 HUD·마법 발동 그리기를 더는 취소하지 않음).

### `Tutorial` 탭

| Key | Comment | ko | en |
|---|---|---|---|
| tutorial.draw.body | 튜토리얼 탭 설명 (임시) | 코덱스의 주문 연습 탭에서 주문을 고르면 마법진에 룬이 흐리게 깔린다. 마법진 안을 좌클릭해 시작하고, 좌클릭을 누른 채 룬을 하나씩 따라 그린다. 다 그린 룬은 켜지고, 틀을 넘거나 남는 선이 있으면 그 룬의 선만 지워진다. 룬이 다 켜지면 완성. 첫날과 자고 일어난 날엔 '메모라이즈'로 바꿔 완성한 주문을 단축키 칸에 넣는다 (그동안 칸은 끌어서 옮기고 우클릭으로 비움). 숲에서 '마법 발동'으로 바꾸면 완성한 주문이 나간다. 우클릭은 취소 (선을 그었으면 룬 수만큼 갈무리). 연습·메모라이즈 중엔 Esc도 취소. | On the Spell Practice tab of your codex, choose a spell and its runes appear faintly in the magic circle. Left-click inside the circle to start, then hold left-click and trace the runes one by one. A finished rune lights up; if you cross its frame or leave stray lines, only that rune's lines are erased. The spell is complete when every rune is lit. On your first day and after you sleep, switch to Memorize and a completed spell goes into a hotkey slot (meanwhile you can drag slots to move them and right-click to empty them). In the field, switch to Cast Magic and a completed spell is cast. Right-click cancels (if you've drawn anything, you recover for one second per rune). In Practice and Memorize, Esc also cancels. |
| tutorial.combat.body | 튜토리얼 탭 설명 | 단축키(` 1~9 0)를 누르면 그 칸 주문의 양피지가 뜬다 → 룬을 하나씩 따라 그려 다 켜면 완성 → 대상 룬대로 겨눔(시간 제한 없음) → 좌클릭 시전. 실패 벌칙은 없다. 우클릭 취소: 그리던 중이면 룬 수만큼 갈무리, 겨누던 중이면 마나를 쓰고 갈무리. Esc는 일시정지. 마나는 저절로 차지 않고, 침대에서 자거나 마나 회복 주문을 쓰면 찬다. 칸은 첫날과 자고 일어난 날 코덱스 '메모라이즈'로 채운다. 동료는 알아서 싸우고, 쓰러지면 죽는다. 마법사가 쓰러지면 금화를 떨어뜨리고 여관에서 깨어나며, 마나는 가득 찬다. | Press a hotkey (` 1-9 0) to bring up the parchment for that slot's spell → trace the runes one by one until all are lit → aim by the target rune (no time limit) → left-click to cast. There's no penalty for failing. Right-click cancels: while drawing you recover for one second per rune; while aiming you also spend the mana. Esc pauses. Mana doesn't refill on its own: sleep in a bed or use Mana Recovery. Fill your slots in your codex's Memorize mode on your first day or after you sleep. Companions fight on their own and die if they fall. If you fall, you drop your gold and wake up at the inn with full mana. |
| tutorial.combat.page1 | 설명창 1장: 단축키 | 적이 다가온다. 단축키(` 1~9 0)를 누르면 그 칸에 메모라이즈한 주문의 양피지가 화면 가운데에 뜨고 바로 그릴 수 있다. 마나가 모자란 칸은 어둡고, 눌러도 양피지가 뜨지 않는다. 양피지가 뜬 뒤엔 시전하거나 취소할 때까지 다른 단축키가 먹지 않는다. | Enemies are coming. Press a hotkey (` 1-9 0) and the parchment for the spell memorized in that slot appears in the middle of the screen, ready to draw. A slot is dark when you don't have enough mana, and pressing it brings up nothing. Once a parchment is up, other hotkeys do nothing until you cast or cancel. |
| tutorial.combat.page2 | 설명창 2장: 판정 | 좌클릭을 누른 채 룬을 하나씩 따라 그린다. 룬을 거의 다 덮으면 그 룬이 켜지고, 틀을 넘거나 남는 선이 있으면 그 룬의 선만 지워진다. 룬이 다 켜지면 완성. 실패 벌칙은 없다. 그리는 동안엔 움직이거나 둘러볼 수 없다. | Hold the left mouse button and trace the runes one by one. Cover most of a rune and it lights up; cross its frame or leave stray lines and only that rune's lines are erased. The spell is complete when every rune is lit. There's no penalty for failing. You can't move or look around while drawing. |
| tutorial.combat.page3 | 설명창 3장: 조준 | 완성하면 겨눈다. 시간 제한은 없고, 좌클릭하면 나간다. 대상 룬이 없으면 바라보는 쪽으로, 특정 물체 룬이 있으면 겨눈 적에게 (겨눈 적이 없으면 안 나감), 좌표·범위 룬이 있으면 시선이 닿은 땅에 쓴다. 대상 룬이 자신뿐이면 겨누지 않고 바로 나간다. 겨누는 동안엔 둘러볼 수 있지만 움직일 수 없다. | Once it's complete, take aim. There's no time limit; left-click to cast. With no target rune it goes where you're looking; with the Target rune it goes to the enemy in your sights (nothing happens without one); with the Coordinate or Area rune it lands on the ground you're looking at. If its only target rune is Self, it goes off right away without aiming. You can look around while aiming, but you can't move. |
| tutorial.combat.page4 | 설명창 4장: 취소 | 우클릭하면 취소한다. 선을 긋기 전이면 그냥 닫히고, 그리던 중이면 룬 수만큼 초 동안 갈무리한다 (마나는 그대로). 겨누다 취소하면 마나를 쓰고 갈무리한다. 갈무리하는 동안엔 아무것도 못 한다. Esc는 취소가 아니라 일시정지다. | Right-click to cancel. Before you draw a line it simply closes; while drawing, you recover for one second per rune (your mana is kept). Canceling while aiming spends the mana, and you recover as well. You can't do anything while recovering. Esc pauses the game instead of canceling. |
| tutorial.combat.page5 | 설명창 5장: 마나와 룬 주문 | 마나는 저절로 차지 않는다. 여관 침대에서 자고 일어나거나 쓰러졌다 깨어나면 가득 차고, 숲에서는 마나 회복 주문으로 채운다. 마나 회복은 걷거나 다른 행동을 하기 전까지 계속 찬다. 룬 하나짜리 룬 주문은 불·물처럼 무언가를 만드는 룬만 혼자 나간다. | Mana doesn't refill on its own. It fills up when you sleep in the inn bed or wake up after falling; in the field, use the Mana Recovery spell. Mana Recovery keeps filling until you walk or do anything else. Among rune spells, only runes that create something, like Fire and Water, work on their own. |

`tutorial.combat.title`·`.page6` (동료와 죽음)은 그대로. 장 수도 그대로 (`Assets/Data/Tutorials/Combat.asset`이 제목·설명·1~6장 키를 씀).

---

## 주의사항

- plan-magic-circle이 들어간 다음에 함 (코드 자리·키는 그 plan 적용 뒤 기준. 그 plan의 3초 조준·`field.aim`·마나 9/초·조준 중 F 안 막음을 이 plan이 바꿈)
- 다국어를 먼저 가져온 뒤 빌더를 돌림 (새 키 id가 있어야 LocalizedString 칸을 채움)
- 입력 `Memorize` 바인딩 차례 = 칸 차례 (`GetBindingIndexForControl`, 칸 키 글도 바인딩 차례). 다른 바인딩(게임패드 등)을 끼우면 칸이 어긋남
- 마나는 판 데이터(`RunEntry.Mana`)라 씬을 넘어도 그대로. 차는 때는 여관 침대에서 자고 일어날 때(`HubState.OnSleepBlack`, 디버그 '자고 일어나기'도), 죽었다가 깨어날 때(여관 침대·정문, `HubState.OnSceneReady`), 마나 회복 주문뿐: 숲의 밤·숲 ↔ 전초기지는 안 참. 새 판은 가득. 전초기지엔 마나 표시가 없음 (칸 어둠으로만 보임)
- 메모라이즈 기회: 새 판 첫날 1번, 자고 일어난 날 1번. 날이 바뀌면(숲의 밤) 쓰지 않은 기회는 사라짐. 처음 바꾸는 순간(넣기·옮기기·비우기) 기회를 쓰고, 그 코덱스를 덮을 때까지(책상은 일어날 때까지) 계속 바꿈. 펼쳐 놓고 아무것도 안 바꾸면 기회가 남음. 같은 주문은 한 칸만
- 펼친 채 날이 바뀌면 '메모라이즈' 토글은 다시 펼칠 때 흐려짐 (그사이 그리면 '기회가 없다' 토스트)
- Esc: 양피지 그리기·조준·코덱스 '마법 발동' 그리기 중엔 취소하지 않고 일시정지 메뉴 (메뉴가 입력을 꺼서 긋던 획만 끊기고 그림·조준은 남음). 연습·메모라이즈·따라 그리기는 Esc로 갈무리 없이 취소 (그대로). '마법 발동'으로 그리는 중엔 C도 안 먹음 (우클릭으로 취소)
- 단축키가 안 먹는 때 (알림 없음): 펼친 코덱스에서 그리는 중·책장 넘김 중, 양피지·조준 중, 갈무리 중, 빈 칸, 전초기지. 마나가 모자란 칸은 '마나가 부족하다'. 마나 회복을 붙잡는 중 단축키를 누르면 풀고 그 칸을 시전
- 잠금: 그리기 = 이동·시점·상호작용, 조준 = 이동·상호작용, 갈무리 = 다. 이동 잠금이 점프·앉기·달리기도 막음 (`PlayerController.MoveLocked`). 마나 회복은 잠그지 않고 움직이면 풂 (시점 돌리기는 됨)
- 조준 단계는 주문 룬 목록의 대상 룬만 봄 (결합 룬 재료 안은 안 셈: 방호막은 필드 = 좌표·확산이라도 바로). 좌표·범위 룬이 든 주문이 아직 없어 그 조준은 디버그 '시전 > 조준 시험'으로만 봄. 범위 표시 3m·자리 표시 1m는 임시 (범위 크기는 주문 기획)
- 탄은 고른 목표·자리 쪽으로 곧게 쏨 (유도·포물선은 범위 밖). 불벽은 고른 자리·목표 발밑·시선이 닿은 곳 차례로 세움
- 마나 회복 위력 10/초·마나 0은 임시 값. 물약·장비 마나는 나중
- 칸 줄은 오버레이 캔버스라 펼친 코덱스 아래쪽과 겹치면 칸이 먼저 클릭됨 (겹치면 칸 줄 위치를 맞춤)
- 메모라이즈 글 키는 `Codex` 테이블에 둠 (코덱스 기능이라 새 테이블을 안 만듦)
- 칸 어둠·기회 글은 칸 줄이 매 프레임 확인 (마나·날짜가 바뀌어도 알림 없이 맞춤), 칸 이름·테두리는 메모라이즈 알림 때
- `DataManager._castFailSound`·`field.note.canceled`는 그대로 안 씀 (plan-magic-circle부터)
- Play 중엔 코드·에셋을 고치지 않음 (리로드로 판 데이터가 날아감)

---

## 진행 추적

- [ ] 묶음 Logic — 새 파일 13 (마나 3·메모라이즈 7·SpellAimCalculator·FieldAimSpec·FieldCastController.Debug) + 테스트 3, 전체 교체 3 (FieldCastController·SpellEffectService·InteractDetector), 부분 15
- [ ] 묶음 Input — `Memorize` 액션·바인딩 11, `Previous`·`Next` 지움
- [ ] 묶음 Localization — 시트 Codex·Field·Spell·Cast·Tutorial 탭 → CSV 5개 → Import → Missing Translations·Glyphs
- [ ] 묶음 Data — 빌더 (ManaRecovery·Boot DataManager `_spells`·`_starterSpells`), 다시 읽어 확인
- [ ] 묶음 Prefab/Scene — Codex.prefab MemorizeMode, AimMarker·MemorizeSlot·MemorizeBar 프리팹, Forest (칸 줄·조준 표시·`_tapOnRelease` 정리)·Outpost (칸 줄)
- [ ] 묶음 Compile/Test — 콘솔 에러 0, EditMode 테스트 (SpellAimCalculatorTests·MemorizeServiceTests·ManaServiceTests) 통과
- [ ] 묶음 Verify — 사용자 확인 목록

---

## 확인 목록 (사용자, 에디터 Play)

디버그 패널은 `Tools > Mage > 디버그 패널`. 숲에선 '메모라이즈 > 코덱스 주문으로 칸 채우기'로 등록한 다중 룬 마법을 칸에 바로 넣고, '마나 > 마나'로 마나를 맞추고, '시전 > 상태'로 시전 단계를 봄. 코덱스 '룬 전부 익힘'·'다중 룬 마법 전부 등록'을 켜면 화염구 같은 주문도 씀.

1. 새로 시작 → 캐릭터 생성 → 역마차 오프닝 동안 → 화면 아래 칸 줄이 안 보임
2. 오프닝이 끝남 → 화면 아래 가운데에 빈 칸 11개 (칸 왼쪽 위 키 `` ` ``·1~9·0), 칸 위에 기회 글 ('오늘 메모라이즈할 수 있다 …')
3. 여관 책상에 앉아 코덱스 → 다중 룬 마법 탭에 마나 탄·마나 회복이 있음
4. 주문 연습 탭 → 아래 모드 줄에 '연습'·'메모라이즈'·'마법 발동'이 한 줄 ('마법 발동'만 흐림)
5. '메모라이즈'를 켬 → 칸마다 바꾸기 테두리가 켜지고 칸 위 글 '주문을 그려 칸에 넣는다 …'
6. 마나 탄을 고르고 다 그림 → 토스트 '마나 탄 메모라이즈', 첫 칸에 '마나 탄', 칸 위 글 '메모라이즈 중 · 코덱스를 덮으면 끝'
7. 이어서 마나 회복을 그림 → 둘째 칸에 '마나 회복'
8. 마나 탄을 다시 그림 → 토스트 '마나 탄: 이미 메모라이즈했다', 칸 그대로
9. 룬 주문 탭에서 마나 룬 주문을 그림 → 셋째 칸에 '마나 룬 주문'
10. 첫 칸을 끌어 둘째 칸에 놓음 → 두 칸이 자리를 바꿈 (끄는 동안 끄는 칸이 흐림)
11. 칸을 끌어 빈 칸에 놓음 → 그 자리로 옮겨짐
12. 칸을 우클릭 → 그 칸이 비워짐
13. '연습'으로 바꿈 → 바꾸기 테두리가 꺼지고 끌기·우클릭이 안 됨
14. 일어났다 다시 앉아 코덱스 → '메모라이즈'가 흐림 (오늘 기회를 씀), 칸 위 글 없음
15. 디버그 '전초기지 > 자고 일어나기' (또는 침대에서 잠) → 잠 연출 동안 칸 줄이 숨고, 깨면 다시 보이며 칸 위 기회 글
16. 책상에서 '메모라이즈'를 켜고 아무것도 안 바꾸고 일어남 → 다시 앉으면 '메모라이즈'를 또 누를 수 있음 (기회가 남음)
17. 디버그 코덱스 '룬 전부 익힘' → 룬 주문으로 칸 11개를 다 채우고 하나 더 그림 → 토스트 '칸이 다 찼다 · 한 칸을 비워'
18. 정문 앞에서 C로 손 코덱스 → 기회가 있으면 '메모라이즈'를 켜고 칸에 넣을 수 있음 (책상과 같음)
19. 전초기지에서 칸 키 → 아무 일 없음
20. 숲에 나가 디버그 '마나 > 마나' 30 → 전초기지에 들어갔다 다시 나옴 → 마나 30 그대로
21. 숲에서 마나 탄 칸 키 → 화면 가운데 양피지에 마나 탄 마법진, 펜이 가운데에서 바로 그리기 시작, 그 칸 테두리 켜짐
22. 양피지에 그리는 동안 걷기·시점·Space·Shift·Ctrl·F → 다 안 됨
23. 마나 탄을 다 그림 → '마나 탄 완성', 조준 원과 '마나 탄 · 좌클릭 시전 · 우클릭 취소' (기다려도 안 나감), 시점은 돌아가고 걷기·F는 안 됨
24. 조준 중 좌클릭 → 바라보는 쪽으로 발사, 마나가 5 줄고 칸 테두리 꺼짐
25. 마나 탄 칸 키 → 선을 긋기 전 우클릭 → '취소', 갈무리 없음, 마나 그대로
26. 마나 탄 칸 키 → 한두 획 긋고 우클릭 → '갈무리 중' 2초 (마나 그대로), 그동안 단축키·걷기·시점이 안 됨
27. 마나 탄 칸 키 → 완성 → 조준 중 우클릭 → 마나가 5 줄고 2초 갈무리
28. 양피지가 뜬 동안 다른 칸 키 → 아무 일 없음 (처음 칸 그대로)
29. 양피지에 그리는 중 Esc → 일시정지 메뉴, 닫으면 그리던 마법진이 그대로 (긋던 획만 끊김)
30. 조준 중 Esc → 일시정지 메뉴, 닫으면 조준 그대로
31. 디버그 '마나' 3 → 마나 탄 칸이 어두워짐, 누르면 '마나가 부족하다'만 뜨고 양피지는 안 뜸
32. 마나 룬 주문 칸 키 → '혼자서는 효과가 없다: 마나 룬 주문', 양피지 안 뜸
33. 디버그 '마나' 0 → 마나 회복 칸은 밝음 → 다 그림 → 조준 없이 '마나 회복 · 마나를 모으는 중 · 움직이면 풀림', 마나가 초마다 10씩 참
34. 마나 회복 중 걷기 (또는 Space·Ctrl·Shift·F·C·좌클릭·우클릭) → '마나 회복 풀림', 마나가 거기서 멈춤. 시점 돌리기로는 안 풀림
35. 마나 회복을 그대로 둠 → 100이 되면 '마나가 가득 찼다'로 끝남
36. C로 코덱스를 펼친 채 마나 탄 칸 키 → 코덱스가 덮이고 양피지가 뜸
37. 펼친 코덱스에서 그리는 중 (연습·메모라이즈·마법 발동) 칸 키 → 아무 일 없음
38. 코덱스 '마법 발동'으로 그리는 중 Esc → 일시정지 메뉴 (그림 남음), C → 아무 일 없음, 우클릭 → 룬 수만큼 갈무리
39. 디버그 '룬 전부 익힘'·'다중 룬 마법 전부 등록' → 코덱스 '마법 발동'으로 화염구 완성 → 겨눈 고블린에 조준 원과 '화염구 · 고블린 · 좌클릭 시전 · 우클릭 취소', 좌클릭 → 그 고블린에게
40. 화염구 조준 중 겨눈 적이 없음 → '화염구 · 겨눌 대상이 없다 · 우클릭 취소', 좌클릭 → '겨눌 대상이 없다', 안 나감
41. '마법 발동'으로 방호막 완성 → 조준 없이 바로 방호막
42. 디버그 '시전 > 조준 시험' 1 → 마나 탄 시전 → 완성 뒤 시선이 닿은 땅에 지름 1m 마나색 원판과 '마나 탄 · 자리를 좌클릭 …', 좌클릭 → 그 자리 쪽으로 발사
43. '조준 시험' 2 → 마나 탄 완성 뒤 지름 3m 원판과 '마나 탄 · 범위를 좌클릭 …'
44. '조준 시험' 3 → 마나 탄 완성 뒤 고블린을 겨눠 '… 좌클릭으로 고름', 좌클릭 뒤 땅 원판, 다시 좌클릭 → 발사 (끝나면 '조준 시험' 0)
45. 기회가 남은 채 숲에서 디버그 '시계 > 날짜'를 하루 올림 → 칸 위 기회 글이 사라지고 C 코덱스 '메모라이즈'가 흐림
46. 숲에서 밤을 넘김 (또는 '시계 > 날짜') → 마나 그대로
47. 디버그 '마나' 20 → '숲 > 죽기' → 여관에서 깨어나 숲에 나감 → 마나 100 (정문에서 깨어나도 같음)
48. 침대에서 자고 숲에 나감 → 마나 100
49. 전초기지·숲에서 F를 누름 → 누르는 순간 상호작용 (꾹 눌러도 한 번, 뗄 때 아무 일 없음)
50. 숲 첫 전투 설명창 → 6장이 단축키·판정·조준·취소·마나와 룬 주문·동료와 죽음 (F 꾹·3초·실패 벌칙 글 없음)
51. Esc 메뉴 튜토리얼 탭 → '주문 그리기'·'전투' 설명이 새 글

---

## 커밋 메시지

```
Add — 메모라이즈·시전: 단축키 11칸(` 1~9 0)·첫날과 자고 일어난 날 메모라이즈 기회(코덱스 메모라이즈 모드)·칸 줄, 단축키 → 양피지 HUD → 대상 룬 조준(시간 제한 없음), 마나는 자거나 부활하거나 마나 회복 주문으로만

- 메모라이즈(MemorizeService): 칸 11개, 그린 주문은 빈 칸 맨 앞, 같은 주문은 한 칸, 기회는 그날만(처음 바꿀 때 쓰고 코덱스를 덮을 때까지 바꿈)
- 칸 줄(MemorizeBarController): 화면 아래 가운데, 키·주문 이름, 마나가 모자라면 어두움, 메모라이즈 모드에서 끌어 옮기기·우클릭 비우기, 기회 글
- 단축키 시전: 칸 주문의 양피지가 HUD에 바로 뜨고(펼친 코덱스는 덮음), 완성하면 대상 룬대로 조준(방향·특정 물체·좌표·범위, 자신은 바로), 좌클릭 발사
- 끝나는 법 넷: 안 그리고 취소·그리다 취소(갈무리)·조준 취소(마나 쓰고 갈무리)·발사(마나). 시전 중 다른 단축키 막음, Esc는 일시정지
- 마나(ManaService): 판 데이터로 옮겨 씬을 넘어도 그대로, 저절로 안 참, 침대에서 자거나 부활하면 가득. 마나 회복 주문(마나·자신): 걷거나 다른 입력 전까지 초당 10
- 시작 주문(마나 탄·마나 회복), 잠금에 달리기·앉기 포함, F는 누르는 순간 상호작용만(짧게/꾹 나눔 없앰), 전투 설명창 다시 씀

Why: 기획 메모라이즈·시전 결정(단축키 칸·하루 한 번 메모라이즈·대상 룬 조준·끝나는 법 넷·마나 규칙)을 마법진 틀 위에 얹어, 숲에서 코덱스를 펴지 않고 싸우는 흐름을 만듦

Alternatives: 3초 조준 남기기 — 기획이 시간 제한을 없앰. 숲에 들어올 때 마나 가득(전 방식) — 잠·부활·마나 회복 주문으로만 채우기로 정함. Esc로 양피지 취소(전 방식) — 일시정지 메뉴를 열고 그림·조준은 남기기로 함
```
