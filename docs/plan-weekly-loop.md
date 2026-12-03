# Plan: 한 바퀴 잇기 — 날짜로 흐르는 주(여관 침대에서 자면 하루·7일 = 1주), 주마다 새 후보·새 의뢰, 방값 7일치, 접수원 보고 정산(금화 + '{주문 이름} 연구'), 책상 연구 공부, 숲에서 하루마다 식량

범위: 기획 결정 97~105 (2026-12-03) + 같은 날 사용자 답 (기간이 지난 의뢰는 보고할 때 실패, 게시판에서 기간 안이면 바로 바꾸기) + 구현 뒤 고침 (결정 111~114, 주의사항 뒤 '고친 것'. 의뢰·연구·코덱스의 아래 코드 블록은 고치기 전 것) + 손에 든 코덱스·지팡이 (2026-12-04, 결정 115~117, '고친 것' 뒤). 범위 밖: 상점, 저장, 용병 → 모험가 이름 바꾸기 (화면 글은 계속 '용병').

## 현행 분석 (`5999b29`)

- 시계: `ClockEntry.PlaySeconds`가 숲에서만 흐름 (`FieldClockController.Update`), 하루 600초, `Day` = 1 + 초/600. 주 개념 없음. 숲 HUD에 'N일째', 기지엔 날짜 표시 없음. `FieldClockController.Ticked`는 의뢰 기한 검사(`FieldQuestService.Tick`)만 받음
- 여관: `InnEntry.HasRoom` bool, 방값 70을 처음 한 번만 냄 (`InnService.Rent`). 방 문(`room_door`)·죽음 부활 자리(`HubState.RespawnPoint`)·여관 주인 선택지·목표가 이 bool을 봄. 침대(`Interiors/RoomInterior/Bed`, BoxCollider 있음)는 상호작용 없음
- 원정: 출발 때 `ExpeditionService.Depart(필요한 식량)`이 식량을 한꺼번에 뺌. 경비병은 첫 출발 전에만 파티·의뢰·식량을 봄 (`Check`, 그대로 둠)
- 의뢰: `QuestEntry`는 받은 의뢰 하나(`Current`·`Cleared`·`Deadline`)와 끝낸 id(`CompletedIds`). 게시판은 의뢰 목록 첫 칸 하나만 보임 (`HubState.OpenBoard`, 창은 의뢰 한 개 고정 칸 `QuestBoardView`). 기한은 첫 출발 때 정함 (`StartDeadline`). 숲에서 소탕 전 의뢰는 기한이 지나면 바로 실패·게시판에 다시 붙음 (`FieldQuestService.Tick` → `field.quest_expired` 토스트), 소탕을 끝낸 의뢰는 기한을 안 따짐. 정문·죽음으로 돌아오면 `HubState.FinishQuestIfCleared`가 끝낸 의뢰를 바로 비우고 "의뢰를 끝냈어" 토스트 (보상·보고 없음)
- 목표: 숲 소탕 목표가 화면 참조에 고정 (`HubView._forestObjective`·`FieldView._clearObjective` = '1지역의 고블린 소탕')
- 영입: `RecruitService.EnsureCandidates`가 처음 영입 창을 열 때 한 번만 4명을 뽑음 (`PartyEntry.CandidatesDrawn`)
- 코덱스·책상: 앉으면 `DeskService.Sit` → `CodexController.Open(코덱스 캡슐)`. 탭 셋(룬 주문·다중 룬 마법·주문 연습). 주문 연습은 그리기 칸(`SpellDrawController`, `PracticePage` 아래, 꺼지면 그리기를 끝냄)을 코덱스 캡슐 판정으로 씀. 판정 비교 그림은 익힌 룬 기준이라 안 익힌 룬 그림은 '미습득'으로 취소. 다중 룬 마법은 생략 없이 처음 완성하면 등록 (`TryRegister`). 연구 아이템·연구 글 없음
- 디버그 패널: 전초기지(`HubState.Debug`: 금화·첫 도착·방·용병·식량·첫 출발·경비병·첫 의뢰·소탕), 숲(`FieldState.Debug` + 시계·의뢰·숲 적·리셋·차원문·금화·던전·코덱스)
- 데이터: 의뢰는 `Forest01` 하나 (고블린, 원정 3일), 목표 SO 5개, 룬 7·다중 룬 마법 9 (연구 글 없음). `DataManager._quests` 첫 칸이 첫 의뢰

---

## C# 변경

### `Assets/Scripts/Field/Clock/ClockEntry.cs` (전체 교체)

```csharp
using UnityEngine;

namespace Mage
{
    /// <summary>판 시계 데이터 (RunEntry가 씬을 넘어 들고 다님). 숲에서는 FieldClockController가 흘리고, 기지에서는 ClockService가 잠으로 다음 날 아침으로 넘김</summary>
    public sealed class ClockEntry
    {
        /// <summary>하루 길이 (게임 초, 기획: 하루 10분)</summary>
        public const float DaySeconds = 600f;

        /// <summary>한 주 날 수 (기획: 7일 = 1주)</summary>
        public const int WeekDays = 7;

        /// <summary>판에서 흐른 게임 시간 (초). 숲에서 흐르고, 기지에서는 여관 침대에서 자면 다음 날 0초로 넘어감</summary>
        public float PlaySeconds { get; set; }

        /// <summary>지금 날짜 (1일부터)</summary>
        public int Day => 1 + Mathf.FloorToInt(PlaySeconds / DaySeconds);

        /// <summary>지금 주 (1주부터. 1~7일이 1주)</summary>
        public int Week => 1 + (Day - 1) / WeekDays;
    }
}
```

---

### `Assets/Scripts/Field/Clock/ClockService.cs` (새 파일)

```csharp
using System;

namespace Mage
{
    /// <summary>판 시계 캡슐의 기지 쪽 (MonoBehaviour 아님. HubState가 만들고 이음): 시계 판 데이터를 받아 지금 판 시각·날짜·주를 알려 주고, 여관 침대에서 자면 다음 날 아침(그날 0초)으로 넘김. 숲에서 흐르게 하는 건 FieldClockController</summary>
    public sealed partial class ClockService
    {
        /// <summary>시계 판 데이터</summary>
        readonly ClockEntry _data;

        /// <summary>지금 판 시각 (초)</summary>
        public float Now => _data.PlaySeconds;

        /// <summary>지금 날짜 (1일부터)</summary>
        public int Day => _data.Day;

        /// <summary>지금 주 (1주부터)</summary>
        public int Week => _data.Week;

        #region ClockService - 시계 판 데이터를 받음
        /// <param name="data">시계 판 데이터</param>
        public ClockService(ClockEntry data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
        }
        #endregion

        #region Sleep - 자고 일어남: 판 시각을 다음 날 0초로 (그날 남은 시간은 버림). 새 날짜
        public int Sleep()
        {
            _data.PlaySeconds = _data.Day * ClockEntry.DaySeconds;
            return _data.Day;
        }
        #endregion
    }
}
```

**호출/구독 관계:**
- `HubState`가 만들어 날짜 표시·방값·의뢰 기간·주 갱신에 씀, 침대에서 자면 `Sleep`

---

### `Assets/Scripts/Field/Clock/ClockService.Debug.cs` (새 파일)

```csharp
#if UNITY_EDITOR
using System.Globalization;
using UnityEngine;

namespace Mage
{
    /// <summary>판 시계 캡슐(기지 쪽) 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 날짜·주 값 줄, 날짜 넣기, 이번 주 마지막 날로 옮기기 (자기 시계 데이터만 씀. 주 갱신·방값 끝은 자고 일어나거나 다시 들어와야 반영)</summary>
    public sealed partial class ClockService
    {
        #region DebugStatus - 날짜·주·판 시각
        [DebugControl("시계", "시계")]
        string DebugStatus => string.Format(CultureInfo.InvariantCulture, "{0}일째 · {1}주째 ({2:F0}초)", Day, Week, Now);
        #endregion

        #region DebugDay - 날짜 (넣으면 그날 아침으로. 1 이상)
        [DebugControl("시계", "날짜")]
        int DebugDay
        {
            get => Day;
            set => _data.PlaySeconds = (Mathf.Max(1, value) - 1) * ClockEntry.DaySeconds;
        }
        #endregion

        #region DebugWeekEnd - 이번 주 마지막 날(7의 배수 날) 아침으로 (자면 다음 주)
        [DebugControl("시계", "이번 주 마지막 날로")]
        string DebugWeekEnd()
        {
            // 이번 주 마지막 날
            int last = Week * ClockEntry.WeekDays;
            _data.PlaySeconds = (last - 1) * ClockEntry.DaySeconds;
            return string.Format(CultureInfo.InvariantCulture, "{0}일째 아침으로 (자면 {1}주째)", last, Week + 1);
        }
        #endregion
    }
}
#endif
```

---

### `Assets/Scripts/Field/Clock/FieldClockController.cs` (전체 교체)

`Ticked`는 받는 곳(의뢰 기한 검사)이 없어져서 `DayPassed`로 바꿈.

```csharp
using System;
using UnityEngine;

namespace Mage
{
    /// <summary>숲 시계 캡슐: 시계 판 데이터를 받아 게임 시간만큼 판 시간을 흐르게 하고 (숲에서만, 멈췄으면 안 흐름) 날짜가 넘어갈 때마다 하루씩 알림 (식량). 기지에서 잠으로 넘기는 건 ClockService</summary>
    public sealed partial class FieldClockController : MonoBehaviour
    {
        /// <summary>시계 판 데이터 (없으면 안 함)</summary>
        ClockEntry _data;

        /// <summary>마지막으로 알린 날짜 (받을 때 지금 날짜)</summary>
        int _day;

        /// <summary>하루가 지남 (새 날짜. 디버그로 여러 날을 건너뛰면 하루마다 한 번씩)</summary>
        public event Action<int> DayPassed;

        /// <summary>지금 날짜 (1일부터. 받기 전엔 1)</summary>
        public int Day => _data != null ? _data.Day : 1;

        #region Init - 시계 판 데이터를 받고 지금 날짜를 알린 날짜로 둠
        /// <param name="data">시계 판 데이터</param>
        public void Init(ClockEntry data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _day = _data.Day;
        }
        #endregion

        #region Update - 멈췄으면 안 함. 시간을 더하고, 날짜가 넘어갔으면 넘어간 날마다 알림 (디버그로 날짜를 되돌렸으면 거기서부터 셈)
        void Update()
        {
            if (_data == null) return;
            // 이번 프레임 게임 시간 (초)
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
#if UNITY_EDITOR
            // 디버그 패널 시계 배속 (에디터 전용)
            dt *= _debugSpeed;
#endif
            _data.PlaySeconds += dt;
            if (_data.Day < _day) _day = _data.Day;
            while (_day < _data.Day)
            {
                _day++;
                DayPassed?.Invoke(_day);
            }
        }
        #endregion
    }
}
```

(`FieldClockController.Debug.cs`는 그대로. '날짜'를 넣어 여러 날 건너뛰면 하루마다 `DayPassed`)

---

### `Assets/Scripts/Hub/Inn/InnEntry.cs` (전체 교체)

```csharp
namespace Mage
{
    /// <summary>여관 판 데이터 (RunEntry가 씬을 넘어 들고 다님). InnService만 만짐</summary>
    public sealed class InnEntry
    {
        /// <summary>방값을 낸 기간이 끝나는 날 (이날부터 방이 안 열림. 0이면 방을 잡은 적 없음)</summary>
        public int PaidUntilDay { get; set; }
    }
}
```

---

### `Assets/Scripts/Hub/Inn/InnService.cs` (전체 교체)

```csharp
using System;

namespace Mage
{
    /// <summary>여관 캡슐 (MonoBehaviour 아님. HubState가 만들고 이음): 여관 판 데이터를 받아 방값을 낸 기간(그날 방이 있는지·남은 날)·방 잡기(7일치)·식량 하루치 값을 맡음. 날짜는 상태가 넘기고, 금화를 내는 일과 대화는 상태가 함</summary>
    public sealed partial class InnService
    {
        /// <summary>여관 방값 (금화, 7일치를 미리 냄. 임시)</summary>
        public const int RoomPrice = 70;

        /// <summary>방값 한 번에 묵는 날 수 (7일 = 침대에서 7번 잠)</summary>
        public const int RoomDays = 7;

        /// <summary>원정 식량 1인분 값 (금화, 한 사람 하루치. 임시)</summary>
        public const int RationPrice = 3;

        /// <summary>여관 판 데이터</summary>
        readonly InnEntry _data;

        #region InnService - 여관 판 데이터를 받음
        /// <param name="data">여관 판 데이터</param>
        public InnService(InnEntry data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
        }
        #endregion

        #region HasRoom - 그날 방이 있는지 (방값을 낸 기간 안: 방 문이 열리고, 침대에서 자고, 숲에서 죽으면 방 침대에서 깨어남)
        /// <param name="day">지금 날짜</param>
        public bool HasRoom(int day) => day < _data.PaidUntilDay;
        #endregion

        #region DaysLeft - 그날부터 방값이 남은 날 (침대에서 잘 수 있는 밤 수. 없으면 0)
        /// <param name="day">지금 날짜</param>
        public int DaysLeft(int day) => Math.Max(0, _data.PaidUntilDay - day);
        #endregion

        #region Rent - 그날부터 7일치 방을 잡음 (방값 기간이 남아 있으면 그대로)
        /// <param name="day">지금 날짜</param>
        public void Rent(int day)
        {
            if (HasRoom(day)) return;
            _data.PaidUntilDay = day + RoomDays;
        }
        #endregion

        #region FoodPrice - 그 인원의 하루치 식량 값 (금화)
        /// <param name="partySize">원정 인원 (플레이어 포함)</param>
        public static int FoodPrice(int partySize) => RationPrice * Math.Max(0, partySize);
        #endregion
    }
}
```

---

### `Assets/Scripts/Hub/Inn/InnService.Debug.cs` (전체 교체)

```csharp
#if UNITY_EDITOR
namespace Mage
{
    /// <summary>여관 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 방값 남은 날 넣기 (자기 여관 데이터만 씀)</summary>
    public sealed partial class InnService
    {
        #region DebugSetDaysLeft - 그날부터 방값 남은 날을 그 수로 (0 이하면 방 없음. 금화는 안 씀)
        /// <param name="day">지금 날짜</param>
        /// <param name="days">남길 날 수</param>
        public void DebugSetDaysLeft(int day, int days) => _data.PaidUntilDay = days > 0 ? day + days : 0;
        #endregion
    }
}
#endif
```

---

### `Assets/Scripts/Hub/Inn/SleepSequence.cs` (새 파일)

```csharp
using System;
using System.Collections;
using UnityEngine;

namespace Mage
{
    /// <summary>여관 침대에서 자는 연출 (Outpost 씬 Canvas/Sleep): 화면을 검게 덮고 → 다 덮이면 할 일(상태가 날짜를 넘기고 잠 깬 글을 채움) → 잠 깬 글을 띄워 잠깐 둠 → 글과 함께 걷고 끝 알림. 실제 시간</summary>
    public sealed class SleepSequence : MonoBehaviour
    {
        /// <summary>검은 화면 투명도 (같은 오브젝트. 인스펙터에서만 연결)</summary>
        [SerializeField] CanvasGroup _group;

        /// <summary>잠 깬 글 묶음 투명도 (Sleep/Texts. 인스펙터에서만 연결)</summary>
        [SerializeField] CanvasGroup _texts;

        /// <summary>덮거나 걷는 데 걸리는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _fadeSeconds = 0.6f;

        /// <summary>잠 깬 글을 띄우는 데 걸리는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _textSeconds = 0.3f;

        /// <summary>잠 깬 글을 두는 시간 (초)</summary>
        [SerializeField, Min(0f)] float _holdSeconds = 2f;

        /// <summary>지금 도는 연출. 없으면 null</summary>
        Coroutine _routine;

        /// <summary>연출 중인지</summary>
        public bool IsPlaying => _routine != null;

        #region Awake - 연결 확인, 처음엔 투명·클릭 통과
        void Awake()
        {
            if (_group == null || _texts == null)
            {
                Debug.LogError("[Sleep] CanvasGroup 연결 안 됨", this);
                return;
            }
            Hide();
        }
        #endregion

        #region Play - 덮기 → onBlack → 글 띄우기 → 두기 → 걷기 → onDone. 연결이 없거나 이미 도는 중이면 안 틀고 false
        /// <param name="onBlack">다 덮였을 때 할 일 (없으면 null)</param>
        /// <param name="onDone">다 걷힌 뒤 할 일 (없으면 null)</param>
        public bool Play(Action onBlack, Action onDone)
        {
            if (_group == null || _texts == null || _routine != null) return false;
            _routine = StartCoroutine(Run(onBlack, onDone));
            return true;
        }
        #endregion

        #region Stop - 연출을 멈추고 바로 투명하게 (알림 없음. 상태를 나갈 때)
        public void Stop()
        {
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }
            if (_group != null && _texts != null) Hide();
        }
        #endregion

        #region Run - 덮는 동안 클릭을 막고, 덮인 뒤 할 일, 글을 띄워 두고, 걷은 뒤 끝 알림
        /// <param name="onBlack">다 덮였을 때 할 일</param>
        /// <param name="onDone">다 걷힌 뒤 할 일</param>
        IEnumerator Run(Action onBlack, Action onDone)
        {
            _group.blocksRaycasts = true;
            _texts.alpha = 0f;
            yield return FadeTo(_group, 1f, _fadeSeconds);
            onBlack?.Invoke();
            yield return FadeTo(_texts, 1f, _textSeconds);
            yield return new WaitForSecondsRealtime(_holdSeconds);
            yield return FadeTo(_group, 0f, _fadeSeconds);
            Hide();
            _routine = null;
            onDone?.Invoke();
        }
        #endregion

        #region FadeTo - 투명도를 목표까지 정해진 시간 동안 바꿈 (실제 시간)
        /// <param name="group">바꿀 투명도</param>
        /// <param name="target">목표 투명도 (0~1)</param>
        /// <param name="seconds">걸리는 시간 (초)</param>
        static IEnumerator FadeTo(CanvasGroup group, float target, float seconds)
        {
            // 시작 투명도
            float start = group.alpha;
            // 지난 시간 (초)
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(start, target, elapsed / seconds);
                yield return null;
            }
            group.alpha = target;
        }
        #endregion

        #region Hide - 검은 화면·글을 투명하게, 클릭 통과
        void Hide()
        {
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _texts.alpha = 0f;
        }
        #endregion
    }
}
```

---

### `Assets/Scripts/Hub/Expedition/ExpeditionEntry.cs` (전체 교체)

```csharp
namespace Mage
{
    /// <summary>원정 판 데이터 (RunEntry가 씬을 넘어 들고 다님). ExpeditionService만 만짐</summary>
    public sealed class ExpeditionEntry
    {
        /// <summary>원정 식량 (인분. 한 사람 하루치가 1인분. 숲에서 하루마다 인원만큼 먹음)</summary>
        public int Rations { get; set; }

        /// <summary>정문으로 한 번이라도 나갔는지. 그 전(첫 의뢰)엔 경비병이 파티·의뢰·식량을 봄</summary>
        public bool HasDeparted { get; set; }
    }
}
```

---

### `Assets/Scripts/Hub/Expedition/ExpeditionService.cs` (전체 교체)

```csharp
using System;
using UnityEngine;

namespace Mage
{
    /// <summary>정문에서 원정을 막는 이유 (첫 출발 전에만)</summary>
    public enum ExpeditionBlock
    {
        /// <summary>막는 것 없음 (나갈 수 있음)</summary>
        None,

        /// <summary>용병이 모자람</summary>
        Party,

        /// <summary>받은 의뢰가 없음</summary>
        Quest,

        /// <summary>식량이 모자람</summary>
        Food,
    }

    /// <summary>원정 캡슐 (MonoBehaviour 아님. HubState·FieldState가 만들고 이음): 원정 판 데이터를 받아 식량(여관에서 산 만큼 더함, 숲에서 하루마다 인원만큼 먹음)·첫 출발 전 검사(용병·의뢰·식량)·출발 표시를 맡음. 대화·화면 전환·토스트는 상태가 함</summary>
    public sealed partial class ExpeditionService
    {
        /// <summary>원정 판 데이터</summary>
        readonly ExpeditionEntry _data;

        /// <summary>원정 식량 (인분)</summary>
        public int Rations => _data.Rations;

        /// <summary>정문으로 한 번이라도 나갔는지</summary>
        public bool HasDeparted => _data.HasDeparted;

        #region ExpeditionService - 원정 판 데이터를 받음
        /// <param name="data">원정 판 데이터</param>
        public ExpeditionService(ExpeditionEntry data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
        }
        #endregion

        #region AddRations - 식량을 더함 (0 이하면 무시)
        /// <param name="count">더할 인분</param>
        public void AddRations(int count)
        {
            if (count > 0) _data.Rations += count;
        }
        #endregion

        #region Check - 첫 출발 전이면 용병·의뢰·식량 순서로 모자란 것을 알려 줌. 출발한 적이 있거나 다 됐으면 None
        /// <param name="members">파티 용병 수</param>
        /// <param name="required">필요한 용병 수</param>
        /// <param name="hasQuest">받은 의뢰가 있는지</param>
        /// <param name="neededRations">필요한 식량 (인분)</param>
        public ExpeditionBlock Check(int members, int required, bool hasQuest, int neededRations)
        {
            if (_data.HasDeparted) return ExpeditionBlock.None;
            if (members < required) return ExpeditionBlock.Party;
            if (!hasQuest) return ExpeditionBlock.Quest;
            return _data.Rations < neededRations ? ExpeditionBlock.Food : ExpeditionBlock.None;
        }
        #endregion

        #region Depart - 출발 표시 (식량은 안 빼고 숲에서 하루마다 먹음)
        public void Depart() => _data.HasDeparted = true;
        #endregion

        #region Eat - 하루치를 먹음: 인원만큼 빼고(모자라면 있는 만큼) 먹은 인분 (인원보다 적으면 굶음)
        /// <param name="people">먹을 인원 (마법사 + 살아 있는 용병)</param>
        public int Eat(int people)
        {
            // 먹은 인분
            int eaten = Mathf.Min(_data.Rations, Mathf.Max(0, people));
            _data.Rations -= eaten;
            return eaten;
        }
        #endregion
    }
}
```

(`ExpeditionService.Debug.cs`는 그대로)

---

### `Assets/Scripts/Quest/QuestSO.cs`

**추가/변경 내용:**

1. 클래스 summary: `/// <summary>의뢰 하나 (길드 임무 게시판에 붙음). 목록 첫 칸은 첫 주 의뢰(튜토리얼), 나머지는 주마다 뽑혀 붙음</summary>`
2. `_days` 주석: `/// <summary>원정 기간 (일). 첫 출발 때 경비병이 (플레이어 + 용병) × 기간 인분 식량을 봄. 게시판에 보임</summary>`
3. `_periodDays` 주석: `/// <summary>의뢰 기간 (일, 첫 출발부터 셈. 지난 뒤 보고하면 실패). 0이면 원정 기간(_days)과 같음 (튜토리얼 의뢰)</summary>`
4. `_periodDays` 필드 아래에 추가:

```csharp

        /// <summary>숲에서 소탕하는 동안 목표 (임무 일지. 첫 의뢰는 ForestClear, 다른 의뢰는 QuestHunt)</summary>
        [SerializeField] ObjectiveSO _objective;

        /// <summary>보고하면 받는 금화 (임시)</summary>
        [SerializeField, Min(0)] int _rewardGold;

        /// <summary>보상 연구가 다중 룬 마법 연구인지 (어려운 의뢰. 끄면 룬 주문 연구, 줄 게 없으면 다른 쪽. 임시)</summary>
        [SerializeField] bool _magicReward;
```

5. `PeriodDays` 프로퍼티 아래에 추가:

```csharp

        /// <summary>숲에서 소탕하는 동안 목표 (없으면 null)</summary>
        public ObjectiveSO Objective => _objective;

        /// <summary>보고하면 받는 금화</summary>
        public int RewardGold => _rewardGold;

        /// <summary>보상 연구가 다중 룬 마법 연구인지</summary>
        public bool MagicReward => _magicReward;
```

---

### `Assets/Scripts/Quest/QuestEntry.cs` (전체 교체)

`CompletedIds` → `CompletedCount` (주마다 같은 의뢰가 다시 붙을 수 있어서 id로 '끝냄'을 안 셈).

```csharp
using System.Collections.Generic;

namespace Mage
{
    /// <summary>의뢰 판 데이터 (RunEntry가 씬을 넘어 들고 다님). 의뢰 캡슐(숲: FieldQuestService, 전초기지: 게시판·보고·정문)만 만짐</summary>
    public sealed class QuestEntry
    {
        /// <summary>지금 받은 의뢰. 받기 전·보고한 뒤엔 null</summary>
        public QuestSO Current { get; set; }

        /// <summary>받은 의뢰의 목표를 숲에서 끝냈는지 (소탕 대상을 다 쓰러뜨림). 길드 접수원에게 보고하면 정산</summary>
        public bool Cleared { get; set; }

        /// <summary>받은 의뢰가 끝나는 판 시각 (ClockEntry.PlaySeconds 기준). 0이면 아직 안 셈 (처음 출발할 때 정함). 이 시각부터 보고하면 실패</summary>
        public float Deadline { get; set; }

        /// <summary>게시판에 붙은 의뢰 (이번 주. 받은 의뢰는 빠지고, 바꾸면 놓은 의뢰가 돌아옴)</summary>
        public List<QuestSO> Board { get; } = new();

        /// <summary>게시판을 붙인 주 (0이면 아직 안 붙임)</summary>
        public int BoardWeek { get; set; }

        /// <summary>보고해서 끝낸 의뢰 수 (실패는 안 셈)</summary>
        public int CompletedCount { get; set; }
    }
}
```

---

### `Assets/Scripts/Quest/QuestService.cs` (전체 교체)

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>받은 의뢰를 지금 보고하면 어떻게 되는지 (접수원 보고·게시판 받은 의뢰 줄·목표)</summary>
    public enum QuestReport
    {
        /// <summary>받은 의뢰가 없음</summary>
        None,

        /// <summary>아직 소탕 중이고 기간 안 (보고해도 의뢰는 남음)</summary>
        InProgress,

        /// <summary>소탕을 끝냈고 기간 안 (보고하면 보상)</summary>
        Success,

        /// <summary>기간이 지남 (끝냈어도 보고하면 실패, 의뢰는 사라짐)</summary>
        Failed,
    }

    /// <summary>의뢰 캡슐의 전초기지 쪽 (MonoBehaviour 아님. HubState가 만들고 이음): 의뢰 판 데이터를 받아 주마다 게시판 붙이기(첫 의뢰는 첫 출발 전까지, 둘째 주부터 나머지에서 몇 개 무작위), 게시판 의뢰 받기·바꾸기(받은 의뢰가 소탕 중이고 기간 안일 때. 놓은 의뢰는 게시판으로), 출발할 때 기한 정하기(처음 한 번), 접수원 보고(기간은 보고한 날 기준: 지났으면 실패, 끝냈으면 정산)를 맡음. 목록은 복사본으로만 내줌</summary>
    public sealed partial class QuestService
    {
        /// <summary>첫 주 뒤 주마다 게시판에 붙는 의뢰 수 (임시)</summary>
        public const int WeeklyCount = 2;

        /// <summary>의뢰 판 데이터</summary>
        readonly QuestEntry _data;

        /// <summary>받은 의뢰가 있는지</summary>
        public bool HasQuest => _data.Current != null;

        /// <summary>보고해서 끝낸 의뢰가 하나라도 있는지</summary>
        public bool HasCompletedAny => _data.CompletedCount > 0;

        /// <summary>받은 의뢰의 원정 기간 (일, 첫 출발 식량 계산. 의뢰가 없으면 0)</summary>
        public int NeededDays => _data.Current != null ? _data.Current.Days : 0;

        /// <summary>받은 의뢰 (없으면 null. 임무 일지 의뢰 줄)</summary>
        public QuestSO Current => _data.Current;

        /// <summary>받은 의뢰 기한 (판 시각 초, 아직 안 셌으면 0. 임무 일지 남은 날)</summary>
        public float Deadline => _data.Deadline;

        /// <summary>게시판에 붙은 의뢰 (이번 주, 받은 의뢰는 빠짐. 복사본)</summary>
        public QuestSO[] Board => _data.Board.ToArray();

        #region QuestService - 의뢰 판 데이터를 받음
        /// <param name="data">의뢰 판 데이터</param>
        public QuestService(QuestEntry data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
        }
        #endregion

        #region PostWeek - 그 주 게시판을 아직 안 붙였으면 붙임: 첫 의뢰(의뢰 목록 첫 칸)는 첫 주와 첫 출발 전까지, 둘째 주부터는 나머지에서 WeeklyCount개 무작위 (빈 칸·받은 의뢰는 빼고). 앞 주의 안 받은 의뢰는 내려감. 새로 붙였으면 true (여러 주가 지나도 한 번)
        /// <param name="week">지금 주</param>
        /// <param name="quests">의뢰 전부 (DataManager 순서, 첫 칸이 첫 의뢰)</param>
        /// <param name="keepFirst">첫 의뢰를 계속 붙여 둘지 (첫 출발 전. 다른 의뢰는 경비병이 보는 식량 값이 남은 금화로 모자라 못 나갈 수 있어서)</param>
        public bool PostWeek(int week, IReadOnlyList<QuestSO> quests, bool keepFirst)
        {
            if (quests == null) throw new ArgumentNullException(nameof(quests));
            if (_data.BoardWeek >= week) return false;
            _data.BoardWeek = week;
            _data.Board.Clear();
            if ((week <= 1 || keepFirst) && quests.Count > 0 && quests[0] != null && quests[0] != _data.Current) _data.Board.Add(quests[0]);
            if (week <= 1) return true;
            // 뽑을 수 있는 의뢰 (첫 의뢰 뒤 전부)
            var pool = new List<QuestSO>();
            for (int i = 1; i < quests.Count; i++)
                if (quests[i] != null && quests[i] != _data.Current) pool.Add(quests[i]);
            // 뽑을 수
            int count = Mathf.Min(WeeklyCount, pool.Count);
            for (int i = 0; i < count; i++)
            {
                // 이번에 붙일 자리 (i 뒤에서 무작위로 골라 i와 바꿈)
                int pick = UnityEngine.Random.Range(i, pool.Count);
                (pool[i], pool[pick]) = (pool[pick], pool[i]);
                _data.Board.Add(pool[i]);
            }
            return true;
        }
        #endregion

        #region IsLate - 받은 의뢰의 기간이 지났는지 (기한을 셌고 지금이 기한 뒤. 의뢰가 없으면 false)
        /// <param name="now">지금 판 시각 (초)</param>
        public bool IsLate(float now) => _data.Current != null && _data.Deadline > 0f && now >= _data.Deadline;
        #endregion

        #region Status - 받은 의뢰를 지금 보고하면 어떻게 되는지 (판 데이터는 안 바꿈)
        /// <param name="now">지금 판 시각 (초)</param>
        public QuestReport Status(float now)
        {
            if (_data.Current == null) return QuestReport.None;
            if (IsLate(now)) return QuestReport.Failed;
            return _data.Cleared ? QuestReport.Success : QuestReport.InProgress;
        }
        #endregion

        #region DaysLeft - 받은 의뢰의 남은 기간 (일, 올림. 기한을 안 셌으면 의뢰 기간, 지났거나 의뢰가 없으면 0)
        /// <param name="now">지금 판 시각 (초)</param>
        public int DaysLeft(float now)
        {
            if (_data.Current == null) return 0;
            if (_data.Deadline <= 0f) return _data.Current.PeriodDays;
            return Mathf.Max(0, Mathf.CeilToInt((_data.Deadline - now) / ClockEntry.DaySeconds));
        }
        #endregion

        #region CanTake - 게시판 의뢰를 받을 수 있는지: 받은 의뢰가 없거나, 소탕 중이고 기간 안 (그러면 바꿈. 끝냈거나 지났으면 보고 먼저)
        /// <param name="now">지금 판 시각 (초)</param>
        public bool CanTake(float now) => Status(now) is QuestReport.None or QuestReport.InProgress;
        #endregion

        #region Take - 게시판 의뢰를 받음 (받을 수 있고 게시판에 있을 때). 받은 의뢰가 있으면 게시판으로 돌려놓고 바꿈. 목표 끝냄·기한을 비움. 받았으면 true
        /// <param name="quest">받을 의뢰 (게시판에 붙은 것)</param>
        /// <param name="now">지금 판 시각 (초)</param>
        public bool Take(QuestSO quest, float now)
        {
            if (quest == null) throw new ArgumentNullException(nameof(quest));
            if (!CanTake(now) || !_data.Board.Remove(quest)) return false;
            if (_data.Current != null) _data.Board.Add(_data.Current);
            _data.Current = quest;
            _data.Cleared = false;
            _data.Deadline = 0f;
            return true;
        }
        #endregion

        #region StartDeadline - 받은 의뢰가 있고 기한을 아직 안 셌으면 지금부터 의뢰 기간만큼 뒤로 기한을 정함 (처음 출발할 때)
        /// <param name="now">지금 판 시각 (초)</param>
        /// <param name="daySeconds">하루 길이 (초)</param>
        public void StartDeadline(float now, float daySeconds)
        {
            if (_data.Current == null || _data.Deadline > 0f) return;
            _data.Deadline = now + _data.Current.PeriodDays * daySeconds;
        }
        #endregion

        #region Report - 접수원 보고 (기간은 보고한 날 기준): 기간이 지났으면 의뢰를 비우고 Failed, 소탕을 끝냈으면 끝낸 수를 세고 비우고 Success, 소탕 중이면 그대로 InProgress, 받은 의뢰가 없으면 None. quest는 보고한 의뢰 (없으면 null)
        /// <param name="now">지금 판 시각 (초)</param>
        /// <param name="quest">보고한 의뢰</param>
        public QuestReport Report(float now, out QuestSO quest)
        {
            quest = _data.Current;
            // 보고 결과
            QuestReport result = Status(now);
            if (result == QuestReport.Success) _data.CompletedCount++;
            if (result is QuestReport.Success or QuestReport.Failed) Clear();
            return result;
        }
        #endregion

        #region Clear - 받은 의뢰를 비움 (끝냄·기한도. 게시판엔 안 돌려놓음)
        void Clear()
        {
            _data.Current = null;
            _data.Cleared = false;
            _data.Deadline = 0f;
        }
        #endregion
    }
}
```

---

### `Assets/Scripts/Quest/QuestService.Debug.cs` (전체 교체)

```csharp
#if UNITY_EDITOR
using System.Collections.Generic;

namespace Mage
{
    /// <summary>의뢰 캡슐(전초기지 쪽) 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 소탕을 끝냈는지 읽고 바꾸기, 게시판과 상관없이 의뢰 받기·비우기, 그 주 게시판 다시 붙이기, 기한 바꾸기 (목표 갱신은 전초기지 상태 디버그 진입점이 함. 자기 의뢰 데이터와 받은 목록만 씀)</summary>
    public sealed partial class QuestService
    {
        /// <summary>받은 의뢰의 소탕을 끝냈는지 (의뢰가 없으면 false)</summary>
        public bool DebugCleared => _data.Current != null && _data.Cleared;

        #region DebugSetCleared - 받은 의뢰의 소탕을 끝냄·되돌림 (의뢰가 없으면 안 함)
        /// <param name="cleared">끝냈는지</param>
        public void DebugSetCleared(bool cleared)
        {
            if (_data.Current != null) _data.Cleared = cleared;
        }
        #endregion

        #region DebugTake - 게시판·바꾸기 검사 없이 그 의뢰를 받음 (게시판에 있으면 뺌, 받던 의뢰는 그냥 놓음. 끝냄·기한을 비움)
        /// <param name="quest">받을 의뢰</param>
        public void DebugTake(QuestSO quest)
        {
            if (quest == null) return;
            _data.Board.Remove(quest);
            _data.Current = quest;
            _data.Cleared = false;
            _data.Deadline = 0f;
        }
        #endregion

        #region DebugDrop - 받은 의뢰를 비움 (끝낸 수로 안 셈, 게시판에 안 돌려놓음)
        public void DebugDrop() => Clear();
        #endregion

        #region DebugRepost - 그 주 게시판을 다시 붙임 (받은 의뢰는 그대로)
        /// <param name="week">지금 주</param>
        /// <param name="quests">의뢰 전부</param>
        /// <param name="keepFirst">첫 의뢰를 계속 붙여 둘지 (첫 출발 전)</param>
        public void DebugRepost(int week, IReadOnlyList<QuestSO> quests, bool keepFirst)
        {
            _data.BoardWeek = week - 1;
            PostWeek(week, quests, keepFirst);
        }
        #endregion

        #region DebugSetDeadline - 받은 의뢰의 기한을 그 판 시각으로 (의뢰가 없으면 false)
        /// <param name="at">새 기한 (판 시각, 초)</param>
        public bool DebugSetDeadline(float at)
        {
            if (_data.Current == null) return false;
            _data.Deadline = at;
            return true;
        }
        #endregion
    }
}
#endif
```

---

### `Assets/Scripts/Quest/QuestBoardSpec.cs` (새 파일)

```csharp
using System;
using System.Collections.Generic;

namespace Mage
{
    /// <summary>게시판 창에 보일 것 (상태가 열 때·받을 때마다 만들어 넘김): 받은 의뢰와 지금 보고하면 어떻게 되는지·남은 기간, 이번 주 게시판 의뢰, 받기·바꾸기를 누를 수 있는지</summary>
    public readonly struct QuestBoardSpec
    {
        /// <summary>받은 의뢰 (없으면 null)</summary>
        public QuestSO Held { get; }

        /// <summary>받은 의뢰를 지금 보고하면 어떻게 되는지 (소탕 중·끝냄·기간 지남)</summary>
        public QuestReport HeldStatus { get; }

        /// <summary>받은 의뢰의 남은 기간 (일)</summary>
        public int DaysLeft { get; }

        /// <summary>이번 주 게시판 의뢰 (받은 의뢰는 빠짐)</summary>
        public IReadOnlyList<QuestSO> Board { get; }

        /// <summary>받기·바꾸기를 누를 수 있는지 (받은 의뢰가 없거나 소탕 중이고 기간 안)</summary>
        public bool CanTake { get; }

        #region QuestBoardSpec - 받은 의뢰·상태·남은 기간·게시판·받을 수 있는지로 만듦
        /// <param name="held">받은 의뢰 (없으면 null)</param>
        /// <param name="heldStatus">받은 의뢰를 지금 보고하면 어떻게 되는지</param>
        /// <param name="daysLeft">받은 의뢰의 남은 기간 (일)</param>
        /// <param name="board">이번 주 게시판 의뢰</param>
        /// <param name="canTake">받기·바꾸기를 누를 수 있는지</param>
        public QuestBoardSpec(QuestSO held, QuestReport heldStatus, int daysLeft, IReadOnlyList<QuestSO> board, bool canTake)
        {
            Held = held;
            HeldStatus = heldStatus;
            DaysLeft = daysLeft;
            Board = board ?? Array.Empty<QuestSO>();
            CanTake = canTake;
        }
        #endregion
    }
}
```

---

### `Assets/Scripts/Quest/FieldQuestService.cs` (전체 교체)

기간은 보고한 날 기준이라 숲에서는 기한을 안 따짐 (`Tick`·`Expired`·`_expired` 지움).

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>의뢰 캡슐의 숲 쪽 (MonoBehaviour 아님. FieldState가 만들고 이음): 의뢰 판 데이터를 받아, 받은 의뢰의 소탕 대상인 적을 따라가다 다 쓰러지면 목표를 끝냄(Cleared 알림). 기간은 보고한 날 기준이라 숲에서는 안 따짐 (실패는 접수원 보고 때). 지도 목표 자리(남은 대상 집의 가운데)를 알려 줌</summary>
    public sealed partial class FieldQuestService
    {
        /// <summary>의뢰 판 데이터</summary>
        readonly QuestEntry _data;

        /// <summary>살아 있는 소탕 대상</summary>
        readonly List<EnemyController> _targets = new();

        /// <summary>받은 의뢰가 있는지</summary>
        public bool HasQuest => _data.Current != null;

        /// <summary>받은 의뢰의 목표를 끝냈는지 (의뢰가 없으면 false)</summary>
        public bool IsCleared => _data.Current != null && _data.Cleared;

        /// <summary>받은 의뢰 (없으면 null. 임무 일지 의뢰 줄)</summary>
        public QuestSO Current => _data.Current;

        /// <summary>받은 의뢰 기한 (판 시각 초, 아직 안 셌으면 0. 임무 일지 남은 날)</summary>
        public float Deadline => _data.Deadline;

        /// <summary>받은 의뢰가 있고 아직 목표를 안 끝냈는지</summary>
        bool IsActive => _data.Current != null && !_data.Cleared;

        /// <summary>소탕 대상을 다 쓰러뜨려 목표를 끝냄 (끝낸 의뢰)</summary>
        public event Action<QuestSO> Cleared;

        #region FieldQuestService - 의뢰 판 데이터를 받음
        /// <param name="data">의뢰 판 데이터</param>
        public FieldQuestService(QuestEntry data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
        }
        #endregion

        #region Track - 받은 의뢰의 소탕 대상이면 따라감 (아니면 무시)
        /// <param name="enemy">놓인 적</param>
        public void Track(EnemyController enemy)
        {
            if (!IsActive || enemy == null || _data.Current.Target == null || enemy.Monster != _data.Current.Target || _targets.Contains(enemy)) return;
            _targets.Add(enemy);
        }
        #endregion

        #region Untrack - 쓰러진 적을 뺌. 마지막 소탕 대상이었으면 목표를 끝내고 알림
        /// <param name="enemy">쓰러진 적</param>
        public void Untrack(EnemyController enemy)
        {
            if (!_targets.Remove(enemy) || _targets.Count > 0 || !IsActive) return;
            _data.Cleared = true;
            Cleared?.Invoke(_data.Current);
        }
        #endregion

        #region SettleIfEmpty - 받은 의뢰가 진행 중인데 남은 소탕 대상이 없으면 알림 없이 목표를 끝냄 (들어올 때·리셋 뒤)
        public void SettleIfEmpty()
        {
            if (IsActive && _targets.Count == 0) _data.Cleared = true;
        }
        #endregion

        #region TargetCenter - 남은 소탕 대상 집의 가운데 (없으면 null)
        public Vector3? TargetCenter()
        {
            // 남은 대상 집의 합과 수
            Vector3 sum = Vector3.zero;
            int count = 0;
            foreach (EnemyController enemy in _targets)
            {
                if (enemy == null) continue;
                sum += enemy.Home;
                count++;
            }
            return count > 0 ? sum / count : null;
        }
        #endregion
    }
}
```

---

### `Assets/Scripts/Quest/FieldQuestService.Debug.cs` (전체 교체)

```csharp
#if UNITY_EDITOR
using System.Globalization;

namespace Mage
{
    /// <summary>의뢰 캡슐(숲 쪽) 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 의뢰 값 줄(남은 소탕 대상), 기한 바꾸기, 소탕 끝냄 켜고 끄기 (판 시각·목표 갱신은 숲 상태 디버그 진입점이 함. 자기 의뢰 데이터만 씀)</summary>
    public sealed partial class FieldQuestService
    {
        #region DebugStatus - 받은 의뢰가 없으면 없음, 끝냈으면 목표 끝냄, 아니면 의뢰 이름·남은 소탕 대상 수
        [DebugControl("의뢰", "의뢰 상태")]
        string DebugStatus
        {
            get
            {
                if (_data.Current == null) return "없음";
                if (_data.Cleared) return string.Format(CultureInfo.InvariantCulture, "{0} · 목표 끝냄 (정문으로, 접수원에게 보고)", _data.Current.name);
                return string.Format(CultureInfo.InvariantCulture, "{0} · 남은 소탕 대상 {1}", _data.Current.name, _targets.Count);
            }
        }
        #endregion

        #region DebugSetDeadline - 받은 의뢰의 기한을 그 판 시각으로 (지나도 숲에선 아무 일 없음, 보고하면 실패). 받은 의뢰가 없으면 false
        /// <param name="at">새 기한 (판 시각, 초)</param>
        public bool DebugSetDeadline(float at)
        {
            if (_data.Current == null) return false;
            _data.Deadline = at;
            return true;
        }
        #endregion

        #region DebugSetCleared - 받은 의뢰의 소탕을 끝냄·되돌림 (의뢰가 없으면 안 함)
        /// <param name="cleared">끝냈는지</param>
        public void DebugSetCleared(bool cleared)
        {
            if (_data.Current != null) _data.Cleared = cleared;
        }
        #endregion
    }
}
#endif
```

---

### `Assets/Scripts/Journal/JournalSpec.cs` (전체 교체)

```csharp
using UnityEngine;

namespace Mage
{
    /// <summary>임무 일지 탭에 보일 것 (상태가 탭이 열릴 때마다 만들어 넘김): 지금 목표·받은 의뢰·의뢰 줄 날 수·기간이 지났는지</summary>
    public readonly struct JournalSpec
    {
        /// <summary>지금 목표 (없으면 null)</summary>
        public ObjectiveSO Objective { get; }

        /// <summary>받은 의뢰 (없으면 null)</summary>
        public QuestSO Quest { get; }

        /// <summary>의뢰 기간을 세는 중인지 (처음 출발 뒤)</summary>
        public bool Counting { get; }

        /// <summary>기간이 지났는지 (세는 중이고 지금이 기한 뒤. 접수원에게 보고하면 실패)</summary>
        public bool Late { get; }

        /// <summary>의뢰 줄에 보일 날 수 (세는 중이면 남은 날 올림, 아니면 의뢰 기간. 의뢰가 없으면 0)</summary>
        public int Days { get; }

        #region JournalSpec - 목표·의뢰·기한·지금 판 시각으로 만듦 (기한이 0이면 아직 안 셈)
        /// <param name="objective">지금 목표 (없으면 null)</param>
        /// <param name="quest">받은 의뢰 (없으면 null)</param>
        /// <param name="deadline">의뢰 기한 (판 시각 초, 아직 안 셌으면 0)</param>
        /// <param name="now">지금 판 시각 (초)</param>
        public JournalSpec(ObjectiveSO objective, QuestSO quest, float deadline, float now)
        {
            Objective = objective;
            Quest = quest;
            Counting = quest != null && deadline > 0f;
            Late = Counting && now >= deadline;
            if (quest == null) Days = 0;
            else Days = Counting ? Mathf.Max(0, Mathf.CeilToInt((deadline - now) / ClockEntry.DaySeconds)) : quest.PeriodDays;
        }
        #endregion
    }
}
```

---

### `Assets/Scripts/Journal/JournalUIBinder.cs`

**추가/변경 내용:**

1. `QuestLeftKey` 상수 아래에 추가:

```csharp

        /// <summary>의뢰 줄 키, 기간이 지남 ({0} 의뢰 이름)</summary>
        const string QuestLateKey = "menu.journal.quest_late";
```

2. `OnEnable` 안 의뢰 줄 키 고르는 줄 교체

변경 전:

```csharp
                _view.QuestText.StringReference.SetReference(MenuTable, spec.Counting ? QuestLeftKey : QuestKey);
```

변경 후:

```csharp
                _view.QuestText.StringReference.SetReference(MenuTable, spec.Late ? QuestLateKey : spec.Counting ? QuestLeftKey : QuestKey);
```

3. 클래스 summary: `(지금 목표·받은 의뢰·의뢰 줄 날 수)` → `(지금 목표·받은 의뢰·의뢰 줄 날 수·기간 지남)`

---

### `Assets/Scripts/Party/PartyEntry.cs` (전체 교체)

```csharp
using System.Collections.Generic;

namespace Mage
{
    /// <summary>용병 파티 판 데이터 (RunEntry가 씬을 넘어 들고 다님). 파티 캡슐(숲: FieldPartyService, 전초기지: 영입)만 만짐</summary>
    public sealed class PartyEntry
    {
        /// <summary>파티에 든 용병들</summary>
        public List<MercenaryEntry> Members { get; } = new();

        /// <summary>길드 영입 후보 (주마다 새로 뽑음, 앞 후보는 떠남)</summary>
        public List<MercenaryEntry> Candidates { get; } = new();

        /// <summary>영입 후보를 뽑은 주 (0이면 아직 안 뽑음)</summary>
        public int CandidatesWeek { get; set; }
    }
}
```

---

### `Assets/Scripts/Party/RecruitService.cs` (전체 교체)

```csharp
using System;
using System.Collections.Generic;

namespace Mage
{
    /// <summary>용병 파티 캡슐의 전초기지 쪽 (MonoBehaviour 아님. HubState가 만들고 이음): 파티 판 데이터를 받아 영입 후보를 주마다 새로 뽑고(앞 후보는 떠남, 여러 주가 지나도 한 번), 후보 영입(자리가 있을 때)·파티원 내보내기를 맡음. 목록은 복사본으로만 내줌</summary>
    public sealed class RecruitService
    {
        /// <summary>파티에 넣을 수 있는 용병 수 (플레이어 + 2명). 첫 출발에도 이만큼 필요</summary>
        public const int MaxMembers = 2;

        /// <summary>파티 판 데이터</summary>
        readonly PartyEntry _data;

        /// <summary>파티 용병 수</summary>
        public int MemberCount => _data.Members.Count;

        /// <summary>영입 후보 (복사본)</summary>
        public MercenaryEntry[] Candidates => _data.Candidates.ToArray();

        /// <summary>파티 용병 (복사본)</summary>
        public MercenaryEntry[] Members => _data.Members.ToArray();

        #region RecruitService - 파티 판 데이터를 받음
        /// <param name="data">파티 판 데이터</param>
        public RecruitService(PartyEntry data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
        }
        #endregion

        #region RefreshWeek - 그 주 후보를 아직 안 뽑았으면 앞 후보를 비우고 직업 목록으로 새로 뽑음. 새로 뽑았으면 true
        /// <param name="week">지금 주</param>
        /// <param name="jobs">직업 목록</param>
        public bool RefreshWeek(int week, IReadOnlyList<JobSO> jobs)
        {
            if (jobs == null) throw new ArgumentNullException(nameof(jobs));
            if (_data.CandidatesWeek >= week) return false;
            _data.Candidates.Clear();
            _data.Candidates.AddRange(RecruitPool.Draw(jobs));
            _data.CandidatesWeek = week;
            return true;
        }
        #endregion

        #region Hire - 후보를 파티로 옮김 (자리가 있을 때). 옮겼으면 true
        /// <param name="entry">영입할 후보</param>
        public bool Hire(MercenaryEntry entry)
        {
            if (_data.Members.Count >= MaxMembers || !_data.Candidates.Remove(entry)) return false;
            _data.Members.Add(entry);
            return true;
        }
        #endregion

        #region Dismiss - 파티원을 후보로 되돌림. 되돌렸으면 true
        /// <param name="entry">내보낼 파티원</param>
        public bool Dismiss(MercenaryEntry entry)
        {
            if (!_data.Members.Remove(entry)) return false;
            _data.Candidates.Add(entry);
            return true;
        }
        #endregion
    }
}
```

---

### `Assets/Scripts/Field/Party/FieldPartyService.cs`

**추가/변경 내용:** `Mercenaries` 프로퍼티 아래에 추가 (`Mercenaries`는 죽은 용병도 남는 목록이라 인원으로 못 씀)

```csharp

        /// <summary>파티에 남은 용병 수 (죽은 용병은 파티에서 빠져 안 셈. 하루치 식량 인원)</summary>
        public int MemberCount => _data.Members.Count;
```

---

### `Assets/Scripts/Spell/SpellSO.cs`

**추가/변경 내용:**

1. `_description` 필드 아래에 추가:

```csharp

        /// <summary>연구 글 (Spell 테이블 spell.{id}.research. '{주문 이름} 연구'를 공부할 때 문장 끝에서 나눠 읽음. 비면 보상 연구로 안 나옴)</summary>
        [SerializeField] LocalizedString _research;
```

2. `Description` 프로퍼티 아래에 추가:

```csharp

        /// <summary>연구 글 (비었으면 IsEmpty)</summary>
        public LocalizedString Research => _research;
```

### `Assets/Scripts/Spell/RuneSO.cs`

**추가/변경 내용:**

1. `_description` 필드 아래에 추가:

```csharp

        /// <summary>연구 글 (Rune 테이블 rune.{id}.research. '{룬 이름} 연구'를 공부할 때 문장 끝에서 나눠 읽음. 비면 보상 연구로 안 나옴)</summary>
        [SerializeField] LocalizedString _research;
```

2. `Description` 프로퍼티 아래에 추가:

```csharp

        /// <summary>연구 글 (비었으면 IsEmpty)</summary>
        public LocalizedString Research => _research;
```

---

### `Assets/Scripts/Spell/Research/ResearchItemEntry.cs` (새 파일, 새 폴더)

```csharp
using System;
using UnityEngine.Localization;

namespace Mage
{
    /// <summary>가진 연구 하나 ('{주문 이름} 연구', 남의 연구가 담긴 아이템): 룬 주문 연구면 룬, 다중 룬 마법 연구면 마법 (둘 중 하나), 공부해서 인정받은 부분 수. ResearchService만 만들고 고침</summary>
    public sealed class ResearchItemEntry
    {
        /// <summary>룬 주문 연구의 룬 (다중 룬 마법 연구면 null)</summary>
        public RuneSO Rune { get; }

        /// <summary>다중 룬 마법 연구의 마법 (룬 주문 연구면 null)</summary>
        public SpellSO Spell { get; }

        /// <summary>인정받은 부분 수 (0부터, 공부 횟수가 되면 다 배움)</summary>
        public int Studied { get; set; }

        /// <summary>주문에 쓰인 룬 수 (룬 주문 1, 다중 룬 마법은 그림 부분 수)</summary>
        public int RuneCount => Spell != null ? Spell.Parts.Count : 1;

        /// <summary>연구 글 (그 룬·마법의 연구 글)</summary>
        public LocalizedString Text => Spell != null ? Spell.Research : Rune.Research;

        /// <summary>따라 그릴 그림 (그 룬·마법의 그림)</summary>
        public SpellShapeEntry Shape => Spell != null ? Spell.Shape : Rune.Shape;

        #region ResearchItemEntry - 룬과 마법 중 하나만 받아 만듦 (인정 0)
        /// <param name="rune">룬 주문 연구의 룬 (다중 룬 마법 연구면 null)</param>
        /// <param name="spell">다중 룬 마법 연구의 마법 (룬 주문 연구면 null)</param>
        public ResearchItemEntry(RuneSO rune, SpellSO spell)
        {
            if ((rune == null) == (spell == null)) throw new ArgumentException("룬과 마법 중 하나만 넣어야 함");
            Rune = rune;
            Spell = spell;
        }
        #endregion
    }
}
```

---

### `Assets/Scripts/Spell/Research/ResearchEntry.cs` (새 파일)

```csharp
using System.Collections.Generic;

namespace Mage
{
    /// <summary>연구 판 데이터 (RunEntry가 씬을 넘어 들고 다님). ResearchService만 만짐</summary>
    public sealed class ResearchEntry
    {
        /// <summary>가진 연구 (받은 순서). 다 배우면 빠짐</summary>
        public List<ResearchItemEntry> Items { get; } = new();

        /// <summary>공부할 수 있는지 (정문으로 돌아오면 채워지고, 한 부분을 인정받으면 씀. 쌓이지 않음)</summary>
        public bool StudyReady { get; set; }
    }
}
```

---

### `Assets/Scripts/Spell/Research/ResearchTextCalculator.cs` (새 파일)

```csharp
using System;
using System.Collections.Generic;

namespace Mage
{
    /// <summary>연구 글 나누기 (static pure function): 글을 문장 끝에서 끊어, 부분 수만큼 길이가 비슷하게 묶음 (부분마다 한 문장 이상. 문장이 부분 수보다 적으면 뒤 부분은 빈 글)</summary>
    public static class ResearchTextCalculator
    {
        /// <summary>뒤가 빈칸이거나 글 끝일 때만 문장 끝으로 치는 글자 (3.5 같은 숫자는 안 끊음)</summary>
        const string HalfEnds = ".!?";

        /// <summary>바로 문장 끝으로 치는 글자 (전각, 뒤에 빈칸을 안 씀)</summary>
        const string FullEnds = "。！？";

        #region Split - 글을 부분 수만큼 나눔: k번째 경계는 앞에서부터 길이가 (전체 × k / 부분 수)에 가장 가까운 문장 끝 (남은 부분마다 한 문장씩 남김)
        /// <param name="text">연구 글 (지금 언어)</param>
        /// <param name="parts">부분 수 (1 아래면 1)</param>
        public static string[] Split(string text, int parts)
        {
            parts = Math.Max(1, parts);
            // 나눈 부분
            var result = new string[parts];
            // 문장
            List<string> sentences = Sentences(text ?? string.Empty);
            // 문장 수
            int n = sentences.Count;
            // i번째 문장 앞까지 누적 길이 (cum[n] = 전체)
            var cum = new int[n + 1];
            for (int i = 0; i < n; i++) cum[i + 1] = cum[i] + sentences[i].Length;
            // 이번 부분이 시작하는 문장 번호
            int start = 0;
            for (int k = 0; k < parts; k++)
            {
                // 이번 부분이 끝나는 문장 번호 (이 앞까지)
                int end = n;
                if (k < parts - 1)
                {
                    // 이 경계의 목표 길이
                    float target = cum[n] * (k + 1) / (float)parts;
                    // 고를 수 있는 경계 (한 문장 이상, 남은 부분마다 한 문장씩 남김)
                    int lo = Math.Min(start + 1, n);
                    int hi = Math.Max(lo, n - (parts - k - 1));
                    end = lo;
                    for (int c = lo + 1; c <= hi; c++)
                        if (Math.Abs(cum[c] - target) < Math.Abs(cum[end] - target)) end = c;
                }
                result[k] = string.Join(" ", sentences.GetRange(start, end - start));
                start = end;
            }
            return result;
        }
        #endregion

        #region Sentences - 글을 문장으로 끊음 (앞뒤 빈칸은 지우고 빈 문장은 뺌, 끝에 문장 끝 글자가 없는 남은 글도 한 문장)
        /// <param name="text">글</param>
        static List<string> Sentences(string text)
        {
            // 끊은 문장
            var list = new List<string>();
            // 지금 문장이 시작한 자리
            int begin = 0;
            for (int i = 0; i < text.Length; i++)
            {
                // 이 글자
                char c = text[i];
                // 문장 끝인지 (전각은 바로, 반각은 뒤가 빈칸이거나 글 끝일 때)
                bool end = FullEnds.IndexOf(c) >= 0 || (HalfEnds.IndexOf(c) >= 0 && (i + 1 >= text.Length || char.IsWhiteSpace(text[i + 1])));
                if (!end) continue;
                Add(list, text.Substring(begin, i + 1 - begin));
                begin = i + 1;
            }
            Add(list, text.Substring(begin));
            return list;
        }
        #endregion

        #region Add - 앞뒤 빈칸을 지운 문장을 넣음 (비면 안 넣음)
        /// <param name="list">문장 목록</param>
        /// <param name="sentence">넣을 문장</param>
        static void Add(List<string> list, string sentence)
        {
            // 앞뒤 빈칸을 지운 문장
            string trimmed = sentence.Trim();
            if (trimmed.Length > 0) list.Add(trimmed);
        }
        #endregion
    }
}
```

---

### `Assets/Scripts/Spell/Research/ResearchService.cs` (새 파일)

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>연구 캡슐 (MonoBehaviour 아님. HubState가 만들어 책상 코덱스에 넘김): 연구 판 데이터와 룬·다중 룬 마법 목록을 받아 보상 연구 주기(모르는·안 가진·연구 글 있는 것 중 무작위), 공부 기회(정문 귀환마다 한 번, 쌓이지 않음), 연구마다 공부 횟수(룬 수 + 1, 임시)·이름·지금 읽을 부분 글(연구 글을 문장 끝에서 횟수만큼 나눔)·배우는 데 모자란 룬(다중 룬 마법은 그 룬을 다 알아야), 따라 그리기 통과로 한 부분 인정(다 배우면 목록에서 빼고 Learned로 알림)을 맡음. 코덱스에 넣는 일은 상태가 함</summary>
    public sealed partial class ResearchService
    {
        /// <summary>연구 이름 키 ({0} 마법 이름 또는 룬 이름: '화염구 연구', '불 연구')</summary>
        const string NameKey = "codex.research.name";

        /// <summary>코덱스 문구 테이블 (연구 이름)</summary>
        static readonly TableReference Table = "Codex";

        /// <summary>연구 판 데이터</summary>
        readonly ResearchEntry _data;

        /// <summary>룬 전부 (DataManager 순서)</summary>
        readonly IReadOnlyList<RuneSO> _runes;

        /// <summary>다중 룬 마법 전부 (DataManager 순서)</summary>
        readonly IReadOnlyList<SpellSO> _spells;

        /// <summary>공부할 수 있는지 (정문으로 돌아온 뒤 아직 안 씀)</summary>
        public bool StudyReady => _data.StudyReady;

        /// <summary>가진 연구 (받은 순서, 복사본)</summary>
        public ResearchItemEntry[] Items => _data.Items.ToArray();

        /// <summary>연구를 다 배움 (배운 연구. 이미 목록에서 빠짐. 상태가 코덱스에 넣음)</summary>
        public event Action<ResearchItemEntry> Learned;

        #region ResearchService - 연구 판 데이터·룬·다중 룬 마법 목록을 받음
        /// <param name="data">연구 판 데이터</param>
        /// <param name="runes">룬 전부</param>
        /// <param name="spells">다중 룬 마법 전부</param>
        public ResearchService(ResearchEntry data, IReadOnlyList<RuneSO> runes, IReadOnlyList<SpellSO> spells)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _runes = runes ?? throw new ArgumentNullException(nameof(runes));
            _spells = spells ?? throw new ArgumentNullException(nameof(spells));
        }
        #endregion

        #region StudyCount - 그 연구를 다 배우는 데 필요한 공부 횟수 (룬 수 + 1, 임시. 룬 주문 2번, 3룬 마법 4번)
        /// <param name="item">연구</param>
        public static int StudyCount(ResearchItemEntry item) => item.RuneCount + 1;
        #endregion

        #region SubjectName - 연구한 주문 이름 (지금 언어. 다중 룬 마법은 마법 이름, 룬 주문은 룬 이름)
        /// <param name="item">연구</param>
        public static string SubjectName(ResearchItemEntry item) => item.Spell != null ? item.Spell.Name.GetLocalizedString() : item.Rune.Name.GetLocalizedString();
        #endregion

        #region NameOf - 연구 이름 (지금 언어): '{주문 이름} 연구'
        /// <param name="item">연구</param>
        public static string NameOf(ResearchItemEntry item) => new LocalizedString(Table, NameKey).GetLocalizedString(SubjectName(item));
        #endregion

        #region PartText - 그 연구에서 지금 읽을 부분 글 (지금 언어): 연구 글을 문장 끝에서 공부 횟수만큼 나눈 것 중 인정받은 다음 부분
        /// <param name="item">연구</param>
        public static string PartText(ResearchItemEntry item)
        {
            // 나눈 연구 글
            string[] parts = ResearchTextCalculator.Split(item.Text.GetLocalizedString(), StudyCount(item));
            return parts[Mathf.Clamp(item.Studied, 0, parts.Length - 1)];
        }
        #endregion

        #region MissingRunes - 배우는 데 모자란 룬 (다중 룬 마법 연구에서 안 익힌 룬, 그림 부분 순서·겹침 없이. 룬 주문 연구는 늘 빔)
        /// <param name="item">연구</param>
        /// <param name="learned">익힌 룬 (코덱스 캡슐)</param>
        public static List<RuneSO> MissingRunes(ResearchItemEntry item, ICollection<RuneSO> learned)
        {
            // 모자란 룬
            var missing = new List<RuneSO>();
            if (item.Spell == null) return missing;
            foreach (SpellPartEntry part in item.Spell.Parts)
                if (part.Rune != null && !learned.Contains(part.Rune) && !missing.Contains(part.Rune)) missing.Add(part.Rune);
            return missing;
        }
        #endregion

        #region Refill - 공부 기회를 채움 (정문으로 돌아올 때. 이미 있으면 그대로, 쌓이지 않음)
        public void Refill() => _data.StudyReady = true;
        #endregion

        #region GiveReward - 보상 연구 하나를 받음: magic이면 다중 룬 마법 연구를, 아니면 룬 주문 연구를 먼저 찾고 없으면 다른 쪽 (코덱스에 없고·안 가졌고·연구 글이 있는 것 중 무작위). 받은 연구 (줄 게 없으면 null)
        /// <param name="magic">다중 룬 마법 연구를 먼저 줄지 (어려운 의뢰)</param>
        /// <param name="learnedRunes">익힌 룬 (코덱스 캡슐)</param>
        /// <param name="collectedSpells">등록한 다중 룬 마법 (코덱스 캡슐)</param>
        public ResearchItemEntry GiveReward(bool magic, ICollection<RuneSO> learnedRunes, ICollection<SpellSO> collectedSpells)
        {
            if (learnedRunes == null) throw new ArgumentNullException(nameof(learnedRunes));
            if (collectedSpells == null) throw new ArgumentNullException(nameof(collectedSpells));
            // 받은 연구
            ResearchItemEntry item = magic
                ? PickSpell(collectedSpells) ?? PickRune(learnedRunes)
                : PickRune(learnedRunes) ?? PickSpell(collectedSpells);
            if (item != null) _data.Items.Add(item);
            return item;
        }
        #endregion

        #region Study - 따라 그리기를 통과해 그 연구의 다음 부분을 인정받음 (공부 기회가 있고 가진 연구이고 룬이 다 있을 때만, 기회를 씀). 다 배웠으면 목록에서 빼고 Learned로 알림. 인정받았으면 true
        /// <param name="item">공부한 연구</param>
        /// <param name="learnedRunes">익힌 룬 (코덱스 캡슐)</param>
        public bool Study(ResearchItemEntry item, ICollection<RuneSO> learnedRunes)
        {
            if (item == null || !_data.StudyReady || !_data.Items.Contains(item) || MissingRunes(item, learnedRunes).Count > 0) return false;
            _data.StudyReady = false;
            item.Studied++;
            if (item.Studied < StudyCount(item)) return true;
            _data.Items.Remove(item);
            Learned?.Invoke(item);
            return true;
        }
        #endregion

        #region PickRune - 줄 수 있는 룬 주문 연구 하나 (모르고·안 가졌고·연구 글이 있는 룬 중 무작위, 없으면 null)
        /// <param name="learned">익힌 룬</param>
        ResearchItemEntry PickRune(ICollection<RuneSO> learned)
        {
            // 줄 수 있는 룬
            var pool = new List<RuneSO>();
            foreach (RuneSO rune in _runes)
                if (rune != null && !learned.Contains(rune) && !_data.Items.Exists(item => item.Rune == rune) && !rune.Research.IsEmpty) pool.Add(rune);
            return pool.Count > 0 ? new ResearchItemEntry(pool[UnityEngine.Random.Range(0, pool.Count)], null) : null;
        }
        #endregion

        #region PickSpell - 줄 수 있는 다중 룬 마법 연구 하나 (등록 안 했고·안 가졌고·연구 글이 있는 마법 중 무작위, 없으면 null. 룬을 다 몰라도 줌: 읽기만)
        /// <param name="collected">등록한 다중 룬 마법</param>
        ResearchItemEntry PickSpell(ICollection<SpellSO> collected)
        {
            // 줄 수 있는 마법
            var pool = new List<SpellSO>();
            foreach (SpellSO spell in _spells)
                if (spell != null && !collected.Contains(spell) && !_data.Items.Exists(item => item.Spell == spell) && !spell.Research.IsEmpty) pool.Add(spell);
            return pool.Count > 0 ? new ResearchItemEntry(null, pool[UnityEngine.Random.Range(0, pool.Count)]) : null;
        }
        #endregion
    }
}
```

**호출/구독 관계:**
- `HubState`가 만들어 정문 귀환 때 `Refill`, 접수원 보고 성공 때 `GiveReward`, `Learned` → 코덱스 캡슐 `LearnRune`·`RegisterSpell` + 토스트
- `DeskService.Sit` → `CodexController.Open`으로 넘어가 연구 탭이 `Items`·`StudyReady`·정적 함수(이름·부분 글·모자란 룬·횟수)·`Study`를 씀

---

### `Assets/Scripts/Spell/Research/ResearchService.Debug.cs` (새 파일)

```csharp
#if UNITY_EDITOR
using System.Globalization;
using System.Linq;

namespace Mage
{
    /// <summary>연구 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 가진 연구 값 줄, 공부 기회 켜고 끄기, 첫 연구 한 부분 인정 (그리기·룬 조건 없이. 다 배우면 Learned로 알려 상태가 코덱스에 넣음), 연구 다 버리기 (자기 연구 데이터만 씀. 연구 넣기는 코덱스를 봐야 해서 전초기지 상태 디버그 진입점)</summary>
    public sealed partial class ResearchService
    {
        #region DebugStatus - 가진 연구 (에셋 이름 인정/횟수, 없으면 없음)
        [DebugControl("연구", "가진 연구")]
        string DebugStatus => _data.Items.Count == 0
            ? "없음"
            : string.Join(", ", _data.Items.Select(item => string.Format(CultureInfo.InvariantCulture, "{0} {1}/{2}",
                item.Spell != null ? item.Spell.name : item.Rune.name, item.Studied, StudyCount(item))));
        #endregion

        #region DebugStudyReady - 공부 기회가 있는지 (켜 두면 화면마다 다시 켜져 늘 공부 가능)
        [DebugControl("연구", "공부 기회 있음")]
        bool DebugStudyReady
        {
            get => _data.StudyReady;
            set => _data.StudyReady = value;
        }
        #endregion

        #region DebugStudyFirst - 첫 연구를 한 부분 인정 (기회·룬·그리기 없이. 다 배우면 빼고 Learned)
        [DebugControl("연구", "첫 연구 한 부분 인정")]
        string DebugStudyFirst()
        {
            if (_data.Items.Count == 0) return "가진 연구 없음";
            // 인정할 연구
            ResearchItemEntry item = _data.Items[0];
            item.Studied++;
            if (item.Studied < StudyCount(item)) return string.Format(CultureInfo.InvariantCulture, "{0} → {1}/{2}", NameOf(item), item.Studied, StudyCount(item));
            _data.Items.Remove(item);
            Learned?.Invoke(item);
            return string.Format(CultureInfo.InvariantCulture, "{0} 다 배움 → 코덱스에", NameOf(item));
        }
        #endregion

        #region DebugClear - 가진 연구를 다 버림
        [DebugControl("연구", "연구 다 버리기")]
        string DebugClear()
        {
            _data.Items.Clear();
            return "가진 연구를 다 지움";
        }
        #endregion
    }
}
#endif
```

---

### `Assets/Scripts/Spell/Codex/CodexService.cs`

**추가/변경 내용:**

1. 클래스 summary 끝 `캐릭터 생성에서 고른 룬을 익힘` → `캐릭터 생성에서 고른 룬을 익힘. 연구를 다 배우면 룬을 익히거나 마법을 등록 (알림 없음, 토스트는 상태). 연구 따라 그리기 동안 그 그림의 룬은 익힌 것으로 판정`
2. `_candidates` 필드 아래에 추가:

```csharp

        /// <summary>따라 그릴 그림 (연구 공부 중. 이 그림의 룬은 안 익혔어도 판정에서 익힌 것으로 침). 없으면 null</summary>
        SpellShapeEntry _trace;
```

3. `TryRegister` region 아래에 추가:

```csharp

        #region LearnRune - 연구로 다 배운 룬을 익힘 (이미 익혔으면 그대로). 판정 비교 그림을 다시 만듦. 새로 익혔으면 true
        /// <param name="rune">익힐 룬</param>
        public bool LearnRune(RuneSO rune)
        {
            if (rune == null || _data.LearnedRunes.Contains(rune)) return false;
            _data.LearnedRunes.Add(rune);
            RebuildCandidates();
            return true;
        }
        #endregion

        #region RegisterSpell - 연구로 다 배운 다중 룬 마법을 등록 (이미 등록했으면 그대로, Registered 알림 없음). 판정 비교 그림을 다시 만듦. 새로 등록했으면 true
        /// <param name="spell">등록할 마법</param>
        public bool RegisterSpell(SpellSO spell)
        {
            if (spell == null || _data.CollectedSpells.Contains(spell)) return false;
            _data.CollectedSpells.Add(spell);
            RebuildCandidates();
            return true;
        }
        #endregion

        #region SetTrace - 연구 따라 그리기 그림을 정함 (끝나면 null). 바뀌면 판정 비교 그림을 다시 만듦 (안 익힌 룬의 연구도 그 그림으로 판정되게)
        /// <param name="shape">따라 그릴 그림 (없으면 null)</param>
        public void SetTrace(SpellShapeEntry shape)
        {
            if (_trace == shape) return;
            _trace = shape;
            RebuildCandidates();
        }
        #endregion

        #region IsTrace - 판정이 따라 그릴 그림을 생략 없이 시전한 것인지 (연구 한 부분 인정. 그림 id로 비교)
        /// <param name="spec">판정 결과</param>
        public bool IsTrace(SpellJudgeSpec spec) =>
            _trace != null && spec.IsCast && spec.Candidate != null && spec.Candidate.Omit.Count == 0
            && string.Equals(spec.Candidate.Shape.Id, _trace.Id, StringComparison.Ordinal);
        #endregion
```

4. `RebuildCandidates` region 교체:

```csharp
        #region RebuildCandidates - 익힌 룬(연구 따라 그리기 중이면 그 그림의 룬도)·등록한 마법·생략 가능 수로 판정 비교 그림을 다시 만듦
        void RebuildCandidates()
        {
            _learnedIds.Clear();
            foreach (RuneSO rune in _data.LearnedRunes)
                if (rune != null) _learnedIds.Add(rune.Id);
            if (_trace != null)
                foreach (string id in _trace.PartRuneIds)
                    if (!string.IsNullOrEmpty(id)) _learnedIds.Add(id);
            // 등록한 마법 id
            var collected = new HashSet<string>(StringComparer.Ordinal);
            foreach (SpellSO spell in _data.CollectedSpells)
                if (spell != null) collected.Add(spell.Id);
            _candidates = SpellRecognitionCalculator.BuildCandidates(_shapes, _learnedIds, collected, _data.OmitLimit);
        }
        #endregion
```

---

### `Assets/Scripts/Spell/Codex/CodexService.Debug.cs`

에디터에서 바로 Play한 디버그 판은 룬·마법을 다 알아서 연구가 안 나옴 → 줄이는 조작을 더함.

**추가/변경 내용:**

1. using에 `using System.Linq;` 추가. 클래스 summary `생략 가능 수.` → `생략 가능 수, 익힌 룬 수, 등록 지우기.`
2. `DebugOmitLimit` region 아래에 추가:

```csharp

        #region DebugRuneCount - 익힌 룬 수 (넣으면 룬 목록 앞에서부터 그만큼만 익힘. 룬을 다 아는 디버그 판에서 연구를 확인할 때)
        [DebugControl("코덱스", "익힌 룬 수 (앞에서부터)")]
        int DebugRuneCount
        {
            get => _data.LearnedRunes.Count;
            set => SetLearned(_runes.Take(Mathf.Max(0, value)));
        }
        #endregion

        #region DebugClearSpells - 등록한 다중 룬 마법을 다 지움 (판정 비교 그림을 다시 만듦)
        [DebugControl("코덱스", "다중 룬 마법 등록 지우기")]
        string DebugClearSpells()
        {
            _data.CollectedSpells.Clear();
            RebuildCandidates();
            return "등록한 다중 룬 마법을 다 지움";
        }
        #endregion
```

---

### `Assets/Scripts/Spell/Codex/CodexView.cs`

**추가/변경 내용:**

1. 클래스 summary: `연습 목록·그리기 칸)` → `연습 목록·그리기 칸, 연구 읽기 장)`
2. `_draw` 필드 아래에 추가:

```csharp

        /// <summary>연구 탭 버튼 (주문 연습 탭 뒤. 인스펙터에서만 연결)</summary>
        [SerializeField] Button _researchTab;

        /// <summary>연구 읽기 장 (오른쪽 장, 주문 연습 장 자리. 인스펙터에서만 연결)</summary>
        [SerializeField] GameObject _researchPage;

        /// <summary>연구 이름 (Codex/codex.research.name, {0} 주문 이름. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _researchTitle;

        /// <summary>몇 번째 부분 (Codex/codex.research.part, {0} 번째·{1} 횟수. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _researchPart;

        /// <summary>지금 읽을 부분 글 (Codex/codex.research.body, {0} 글. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _researchBody;

        /// <summary>상태 줄 (따라 그리기 안내·정문 뒤·읽기만·익힘. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _researchStatus;

        /// <summary>따라 그리기 버튼 (공부 기회가 있고 룬이 다 있을 때만 켬. 인스펙터에서만 연결)</summary>
        [SerializeField] Button _researchTrace;
```

3. `Draw` 프로퍼티 아래에 추가:

```csharp

        /// <summary>연구 탭 버튼</summary>
        public Button ResearchTab => _researchTab;

        /// <summary>연구 읽기 장</summary>
        public GameObject ResearchPage => _researchPage;

        /// <summary>연구 이름</summary>
        public LocalizeStringEvent ResearchTitle => _researchTitle;

        /// <summary>몇 번째 부분</summary>
        public LocalizeStringEvent ResearchPart => _researchPart;

        /// <summary>지금 읽을 부분 글</summary>
        public LocalizeStringEvent ResearchBody => _researchBody;

        /// <summary>상태 줄</summary>
        public LocalizeStringEvent ResearchStatus => _researchStatus;

        /// <summary>따라 그리기 버튼</summary>
        public Button ResearchTrace => _researchTrace;
```

---

### `Assets/Scripts/Spell/Codex/CodexController.cs`

**추가/변경 내용:**

1. 클래스 선언 `public sealed class CodexController : MonoBehaviour` → `public sealed partial class CodexController : MonoBehaviour`, summary 교체:

```csharp
    /// <summary>코덱스 (마법사가 늘 들고 다니는 책이자 주문 도감. 방에선 책상 위에 덮어 두고 앉으면 씀): 덮인 표지를 누르면 왼쪽으로 펼침. 탭은 룬 주문·다중 룬 마법(장마다 하나, 장 바깥 끝 띠로 넘김, 다중 룬 마법은 묶음 드롭다운)·주문 연습(목록 + 그리기 판정, 다중 룬 마법은 생략 없이 처음 완성하면 등록)·연구(가진 연구를 읽고 따라 그려 한 부분씩 익힘, CodexController.Research.cs). 익힌 룬·등록한 마법만 나옴. 판정·등록은 상태가 넘긴 코덱스 캡슐이, 연구 인정은 연구 캡슐이 하고, 연습·따라 그리기 판정은 PracticeJudged로 알림 (소리·튜토리얼·토스트는 상태가 함). 표지 마법진은 CodexEmblemCalculator</summary>
```

2. `Tab` enum `Practice,` 아래에 추가:

```csharp

            /// <summary>연구 (왼쪽 가진 연구, 오른쪽 읽기 장·따라 그리기)</summary>
            Research,
```

3. `_codex` 필드 아래에 추가:

```csharp

        /// <summary>가진 연구·공부를 맡는 연구 캡슐 (앉아 있는 동안. 일어나면 null)</summary>
        ResearchService _research;

        /// <summary>연구 탭에서 고른 연구 (없으면 null)</summary>
        ResearchItemEntry _researchItem;

        /// <summary>연구 따라 그리기 중인지 (주문 연습 칸을 빌려 씀)</summary>
        bool _tracing;
```

4. `_routine` 필드 아래 (프로퍼티 앞)에 추가:

```csharp

        /// <summary>장을 보이는 탭인지 (룬 주문·다중 룬 마법)</summary>
        bool IsPageTab => _tab == Tab.Runes || _tab == Tab.Magic;
```

5. `Awake`: `_view.PracticeTab.onClick.AddListener(...)` 아래에 추가:

```csharp
            _view.ResearchTab.onClick.AddListener(() => ShowTab(Tab.Research));
            _view.ResearchTrace.onClick.AddListener(StartTrace);
```

6. `Open` region 교체:

```csharp
        #region Open - 앉아서 쓰기 시작: 코덱스·연구 캡슐을 받아 장을 만들고 입력을 켬. 책은 덮인 채 (표지를 누르면 펼침)
        /// <param name="codex">판정·등록을 맡는 코덱스 캡슐</param>
        /// <param name="research">가진 연구·공부를 맡는 연구 캡슐</param>
        /// <param name="onLeave">일어나기를 누르면 할 일</param>
        public void Open(CodexService codex, ResearchService research, Action onLeave)
        {
            if (_view == null) return;
            _codex = codex ?? throw new ArgumentNullException(nameof(codex));
            _research = research ?? throw new ArgumentNullException(nameof(research));
            _onLeave = onLeave;
            BuildPages();
            SetSeated(true);
        }
        #endregion
```

7. `Release` region 교체:

```csharp
        #region Release - 따라 그리기를 끝내고 그리기·목록·드롭다운을 지우고 입력을 막고 판 데이터를 놓음
        void Release()
        {
            HideCategories();
            EndTrace();
            _view.Draw.End();
            ClearItems(_listItems);
            SetSeated(false);
            _codex = null;
            _research = null;
            _researchItem = null;
            _onLeave = null;
        }
        #endregion
```

8. `RefreshTabs` region 안에 한 줄 추가 (`PracticeTab` 줄 아래), summary는 그대로:

```csharp
            _view.ResearchTab.interactable = _tab != Tab.Research;
```

9. `ApplyTabLayout` region 교체:

```csharp
        #region ApplyTabLayout - 탭에 맞춰 장을 바꿈 (따라 그리던 연구는 끝냄): 룬 주문·다중 룬 마법은 양쪽 장과 넘김 띠, 주문 연습은 왼쪽 목록과 오른쪽 그리기 칸 (처음엔 자유 그리기), 연구는 왼쪽 가진 연구 목록과 오른쪽 읽기 장
        void ApplyTabLayout()
        {
            EndTrace();
            // 장을 보이는 탭인지
            bool pages = IsPageTab;
            _view.LeftPage.gameObject.SetActive(pages);
            _view.RightPage.gameObject.SetActive(pages);
            _view.PrevStrip.gameObject.SetActive(pages);
            _view.NextStrip.gameObject.SetActive(pages);
            _view.PracticeList.SetActive(!pages);
            _view.PracticePage.SetActive(_tab == Tab.Practice);
            _view.ResearchPage.SetActive(false);
            if (pages)
            {
                ClearItems(_listItems);
                ShowSpread();
                return;
            }
            _view.CategoryButton.gameObject.SetActive(false);
            if (_tab == Tab.Research)
            {
                ShowResearch(null);
                return;
            }
            RebuildList();
            SelectPractice(null);
        }
        #endregion
```

10. `RefreshSpreadControls` 첫 줄 `if (_tab == Tab.Practice) return;` → `if (!IsPageTab) return;`
11. `TurnPage` 첫 줄 `if (!_bookOpen || _busy || _tab == Tab.Practice) return;` → `if (!_bookOpen || _busy || !IsPageTab) return;`

---

### `Assets/Scripts/Spell/Codex/CodexController.Research.cs` (새 파일)

```csharp
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Mage
{
    /// <summary>코덱스 연구 탭 (CodexController 나머지): 왼쪽 장에 가진 연구('이름 · 인정/횟수', 없으면 빈 글), 오른쪽 장에 고른 연구의 다음 부분 글(공부 기회가 없어도 읽힘)과 상태 줄·따라 그리기 버튼(기회가 있고 룬이 다 있을 때). 따라 그리기는 주문 연습 칸에 그 그림을 흐리게 깔고(코덱스 캡슐이 그 그림의 룬을 익힌 것으로 침) 생략 없이 그 그림으로 판정되면 연구 캡슐이 그 부분을 인정 (다 배우면 상태가 코덱스에 넣음)</summary>
    public sealed partial class CodexController
    {
        /// <summary>연구 목록 항목 키 ({0} 연구 이름, {1} 인정, {2} 횟수)</summary>
        const string ResearchItemKey = "codex.research.item";

        /// <summary>연구 이름 키 ({0} 주문 이름)</summary>
        const string ResearchNameKey = "codex.research.name";

        /// <summary>몇 번째 부분 키 ({0} 번째, {1} 횟수)</summary>
        const string ResearchPartKey = "codex.research.part";

        /// <summary>부분 글 키 ({0} 글)</summary>
        const string ResearchBodyKey = "codex.research.body";

        /// <summary>상태 줄: 따라 그리기 안내 키</summary>
        const string ResearchReadyKey = "codex.research.ready";

        /// <summary>상태 줄: 공부 기회 없음 키</summary>
        const string ResearchNoStudyKey = "codex.research.no_study";

        /// <summary>상태 줄: 룬이 모자라 읽기만 키 ({0} 모자란 룬 목록)</summary>
        const string ResearchNeedRunesKey = "codex.research.need_runes";

        /// <summary>상태 줄: 한 부분을 익힘 키 ({0} 인정, {1} 횟수)</summary>
        const string ResearchPassedKey = "codex.research.passed";

        /// <summary>따라 그리기 칸 제목 키 ({0} 연구 이름)</summary>
        const string ResearchTraceTitleKey = "codex.research.trace_title";

        /// <summary>가진 연구가 없을 때 키</summary>
        const string ResearchEmptyKey = "codex.research.empty";

        /// <summary>따라 그리기를 통과한 뒤 판정 글을 보이는 시간 (초, 실제 시간. 이 사이 그리기 칸이 포인터를 시전 전 자리로 되돌림)</summary>
        const float TracePassSeconds = 1f;

        #region ShowResearch - 연구 탭: 따라 그리기를 끝내고 왼쪽 목록을 다시 만들고, 고른 연구(목록에 없으면 첫 연구)의 읽기 장을 보임 (연구가 없으면 빈 글만)
        /// <param name="pick">고를 연구 (없으면 null: 첫 연구)</param>
        void ShowResearch(ResearchItemEntry pick)
        {
            EndTrace();
            // 가진 연구 (연구 캡슐이 없으면 빔)
            ResearchItemEntry[] items = _research != null ? _research.Items : Array.Empty<ResearchItemEntry>();
            _researchItem = pick != null && Array.IndexOf(items, pick) >= 0 ? pick : items.FirstOrDefault();
            RebuildResearchList(items);
            _view.ResearchPage.SetActive(_researchItem != null);
            if (_researchItem != null) FillResearchPage();
        }
        #endregion

        #region RebuildResearchList - 왼쪽 목록: 연구마다 '이름 · 인정/횟수' 항목 (누르면 그 연구를 읽음), 없으면 빈 글 제목 하나
        /// <param name="items">가진 연구</param>
        void RebuildResearchList(ResearchItemEntry[] items)
        {
            ClearItems(_listItems);
            if (items.Length == 0)
            {
                // 빈 글 제목 (눌러도 아무 일 없음)
                TutorialListItemView empty = CreateItem(_view.HeaderPrefab, _view.List, _listItems, () => { });
                SetText(empty.Title, Table, ResearchEmptyKey);
                return;
            }
            foreach (ResearchItemEntry item in items)
            {
                // 누를 때 쓸 연구 (반복 변수를 붙잡지 않게)
                ResearchItemEntry picked = item;
                // 이 연구 항목
                TutorialListItemView row = CreateItem(_view.ItemPrefab, _view.List, _listItems, () => ShowResearch(picked));
                SetText(row.Title, Table, ResearchItemKey, ResearchService.NameOf(item), item.Studied, ResearchService.StudyCount(item));
            }
        }
        #endregion

        #region FillResearchPage - 오른쪽 읽기 장: 연구 이름, 몇 번째 부분, 그 부분 글, 상태 줄(모자란 룬 → 읽기만, 기회 없음 → 정문 뒤, 아니면 따라 그리기 안내)과 따라 그리기 버튼
        void FillResearchPage()
        {
            // 고른 연구
            ResearchItemEntry item = _researchItem;
            SetText(_view.ResearchTitle, Table, ResearchNameKey, ResearchService.SubjectName(item));
            SetText(_view.ResearchPart, Table, ResearchPartKey, item.Studied + 1, ResearchService.StudyCount(item));
            SetText(_view.ResearchBody, Table, ResearchBodyKey, ResearchService.PartText(item));
            // 배우는 데 모자란 룬
            List<RuneSO> missing = ResearchService.MissingRunes(item, _codex.LearnedRunes());
            // 지금 따라 그릴 수 있는지
            bool ready = missing.Count == 0 && _research.StudyReady;
            _view.ResearchTrace.gameObject.SetActive(ready);
            if (missing.Count > 0) SetText(_view.ResearchStatus, Table, ResearchNeedRunesKey, TextListCalculator.Join(missing.Select(rune => rune.Name.GetLocalizedString())));
            else SetText(_view.ResearchStatus, Table, ready ? ResearchReadyKey : ResearchNoStudyKey);
        }
        #endregion

        #region StartTrace - 따라 그리기 버튼: 기회가 있고 룬이 다 있으면 읽기 장을 끄고 주문 연습 칸에 그 그림을 흐리게 깔고 그리기를 받음 (코덱스 캡슐이 그 그림의 룬을 익힌 것으로 침)
        void StartTrace()
        {
            if (!_bookOpen || _busy || _tab != Tab.Research || _researchItem == null || _research == null || !_research.StudyReady) return;
            if (ResearchService.MissingRunes(_researchItem, _codex.LearnedRunes()).Count > 0) return;
            _tracing = true;
            _view.ResearchPage.SetActive(false);
            _view.PracticePage.SetActive(true);
            SetText(_view.PracticeTitle, Table, ResearchTraceTitleKey, ResearchService.NameOf(_researchItem));
            _codex.SetTrace(_researchItem.Shape);
            _view.Draw.Begin(_codex, OnTraceJudged, () => !_busy);
            _view.Draw.ShowGuide(_researchItem.Shape);
        }
        #endregion

        #region OnTraceJudged - 따라 그리기 판정 뒤: 판정을 알림(상태가 소리·튜토리얼). 생략 없이 그 그림이면 연구 캡슐이 그 부분을 인정하고(다 배우면 상태가 코덱스에 넣음) 잠깐 뒤 읽기 장으로, 아니면 그리기 칸 그대로 (판정 글을 보고 다시 그림)
        /// <param name="spec">판정 결과</param>
        void OnTraceJudged(SpellJudgeSpec spec)
        {
            if (_codex == null || _research == null || _researchItem == null) return;
            PracticeJudged?.Invoke(spec);
            if (!_codex.IsTrace(spec)) return;
            // 인정받을 연구
            ResearchItemEntry item = _researchItem;
            // 인정 뒤 인정 수
            int studied = item.Studied + 1;
            // 공부 횟수
            int count = ResearchService.StudyCount(item);
            if (!_research.Study(item, _codex.LearnedRunes())) return;
            _routine = StartCoroutine(TracePassRoutine(item, studied, count));
        }
        #endregion

        #region TracePassRoutine - 통과 뒤: 판정 글을 잠깐 보인 다음(그동안 입력을 막음. 바로 끄면 그리기 칸이 포인터를 못 되돌림) 장·목록을 다시 만들고 읽기 장으로 (다 배웠으면 남은 첫 연구, 아니면 익힘 글)
        /// <param name="item">인정받은 연구</param>
        /// <param name="studied">인정 뒤 인정 수</param>
        /// <param name="count">공부 횟수</param>
        IEnumerator TracePassRoutine(ResearchItemEntry item, int studied, int count)
        {
            _busy = true;
            yield return new WaitForSecondsRealtime(TracePassSeconds);
            _busy = false;
            _routine = null;
            BuildPages();
            ShowResearch(item);
            if (studied < count) SetText(_view.ResearchStatus, Table, ResearchPassedKey, studied, count);
        }
        #endregion

        #region EndTrace - 따라 그리던 중이면 끝냄: 코덱스 캡슐의 따라 그릴 그림을 비우고 주문 연습 칸을 끔 (꺼지면 그리기 칸이 그리기를 끝냄)
        void EndTrace()
        {
            if (!_tracing) return;
            _tracing = false;
            if (_codex != null) _codex.SetTrace(null);
            _view.PracticePage.SetActive(false);
        }
        #endregion
    }
}
```

---

### `Assets/Scripts/Hub/Desk/DeskService.cs`

**추가/변경 내용:**

1. 클래스 summary `코덱스를 엶(덮인 채로)` → `코덱스를 엶(덮인 채로, 코덱스·연구 캡슐을 넘김)`
2. `Sit` region 교체:

```csharp
        #region Sit - 책상에 앉음: 커서를 풀고 머리를 책상 시점으로 옮긴 뒤 코덱스를 엶 (코덱스·연구 캡슐을 넘김, 일어나기 버튼은 TryLeave). 이미 앉았으면 무시
        /// <param name="codex">코덱스 캡슐 (판정·이름·등록. 상태가 만듦)</param>
        /// <param name="research">연구 캡슐 (가진 연구·공부. 상태가 만듦)</param>
        public void Sit(CodexService codex, ResearchService research)
        {
            if (codex == null) throw new ArgumentNullException(nameof(codex));
            if (research == null) throw new ArgumentNullException(nameof(research));
            if (IsActive) return;
            IsActive = true;
            Cursor.lockState = CursorLockMode.None;
            _sequence.Enter(_head, _seat, () => _codex.Open(codex, research, TryLeave));
        }
        #endregion
```

---

### `Assets/Scripts/UI/Views/QuestCardView.cs` (새 파일)

```csharp
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Mage
{
    /// <summary>게시판 의뢰 카드 참조 (QuestCard 프리팹 루트): 이름·설명·원정·기간·보상 줄·상태 줄(받은 의뢰만)·버튼(이번 주 의뢰만)</summary>
    public sealed class QuestCardView : MonoBehaviour
    {
        /// <summary>의뢰 이름 (인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _title;

        /// <summary>의뢰 설명 (인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _description;

        /// <summary>원정·기간·보상 줄 (Hub/hub.board.info. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _info;

        /// <summary>상태 줄 (받은 의뢰: 남은 기간·소탕 끝냄·기간 지남. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _status;

        /// <summary>받기·바꾸기 버튼 (인스펙터에서만 연결)</summary>
        [SerializeField] Button _button;

        /// <summary>버튼 글자 (인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _buttonLabel;

        /// <summary>의뢰 이름</summary>
        public LocalizeStringEvent Title => _title;

        /// <summary>의뢰 설명</summary>
        public LocalizeStringEvent Description => _description;

        /// <summary>원정·기간·보상 줄</summary>
        public LocalizeStringEvent Info => _info;

        /// <summary>상태 줄</summary>
        public LocalizeStringEvent Status => _status;

        /// <summary>받기·바꾸기 버튼</summary>
        public Button Button => _button;

        /// <summary>버튼 글자</summary>
        public LocalizeStringEvent ButtonLabel => _buttonLabel;
    }
}
```

---

### `Assets/Scripts/UI/Views/QuestBoardView.cs` (전체 교체)

```csharp
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Mage
{
    /// <summary>임무 게시판 창 참조 (Boot 씬 UICanvas/QuestBoard 루트. 켜고 끄는 단위는 이 오브젝트): 받은 의뢰 칸, 이번 주 의뢰 칸, 카드 프리팹</summary>
    public sealed class QuestBoardView : MonoBehaviour
    {
        /// <summary>받은 의뢰 칸 제목 (받은 의뢰·받은 의뢰 없음. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _heldLabel;

        /// <summary>받은 의뢰 카드 자리 (VerticalLayoutGroup. 인스펙터에서만 연결)</summary>
        [SerializeField] RectTransform _heldList;

        /// <summary>이번 주 의뢰 칸 제목 (이번 주 의뢰·더 없음. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _boardLabel;

        /// <summary>이번 주 의뢰 카드 자리 (VerticalLayoutGroup. 인스펙터에서만 연결)</summary>
        [SerializeField] RectTransform _list;

        /// <summary>의뢰 카드 프리팹 (QuestCard. 인스펙터에서만 연결)</summary>
        [SerializeField] QuestCardView _cardPrefab;

        /// <summary>닫기 버튼 (인스펙터에서만 연결)</summary>
        [SerializeField] Button _closeButton;

        /// <summary>받은 의뢰 칸 제목</summary>
        public LocalizeStringEvent HeldLabel => _heldLabel;

        /// <summary>받은 의뢰 카드 자리</summary>
        public RectTransform HeldList => _heldList;

        /// <summary>이번 주 의뢰 칸 제목</summary>
        public LocalizeStringEvent BoardLabel => _boardLabel;

        /// <summary>이번 주 의뢰 카드 자리</summary>
        public RectTransform List => _list;

        /// <summary>의뢰 카드 프리팹</summary>
        public QuestCardView CardPrefab => _cardPrefab;

        /// <summary>닫기 버튼</summary>
        public Button CloseButton => _closeButton;
    }
}
```

---

### `Assets/Scripts/UI/Controllers/QuestBoardController.cs` (전체 교체)

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>임무 게시판 창: 맨 위 받은 의뢰 칸(지금 보고하면 어떻게 되는지·남은 기간), 이번 주 의뢰 카드(이름·설명·원정·기간·보상, 받기·바꾸기·보고 먼저). 누르면 상태가 준 할 일을 부르고, 상태가 새 내용으로 다시 띄움. 게시판 내용은 상태가 넘김. 여닫기에 따른 일시정지는 UIManager</summary>
    public sealed class QuestBoardController : MonoBehaviour
    {
        /// <summary>받기 버튼 글자 키 (받은 의뢰가 없을 때)</summary>
        const string TakeKey = "hub.board.take";

        /// <summary>바꾸기 버튼 글자 키 (받은 의뢰가 소탕 중이고 기간 안)</summary>
        const string SwitchKey = "hub.board.switch";

        /// <summary>보고 먼저 버튼 글자 키 (받은 의뢰가 끝났거나 기간 지남. 못 누름)</summary>
        const string ReportFirstKey = "hub.board.report_first";

        /// <summary>받은 의뢰 칸 제목 키</summary>
        const string HeldKey = "hub.board.held";

        /// <summary>받은 의뢰가 없을 때 칸 제목 키</summary>
        const string HeldNoneKey = "hub.board.held_none";

        /// <summary>이번 주 의뢰 칸 제목 키</summary>
        const string WeekKey = "hub.board.week";

        /// <summary>이번 주 의뢰가 더 없을 때 칸 제목 키</summary>
        const string WeekNoneKey = "hub.board.week_none";

        /// <summary>원정·기간·보상 줄 키 ({0} 원정 일, {1} 기간 일, {2} 금화, {3} 보상 연구 종류)</summary>
        const string InfoKey = "hub.board.info";

        /// <summary>보상 연구 종류: 룬 주문 연구 키</summary>
        const string RewardRuneKey = "hub.board.reward_rune";

        /// <summary>보상 연구 종류: 다중 룬 마법 연구 키</summary>
        const string RewardMagicKey = "hub.board.reward_magic";

        /// <summary>받은 의뢰 상태: 남은 기간 키 ({0} 일)</summary>
        const string LeftKey = "hub.board.left";

        /// <summary>받은 의뢰 상태: 소탕 끝냄 키</summary>
        const string ClearedKey = "hub.board.cleared";

        /// <summary>받은 의뢰 상태: 기간 지남 키</summary>
        const string LateKey = "hub.board.late";

        /// <summary>게시판 창 문구 테이블</summary>
        static readonly TableReference Table = "Hub";

        /// <summary>같은 창의 참조 (인스펙터에서만 연결)</summary>
        [SerializeField] QuestBoardView _view;

        /// <summary>지금 만든 카드</summary>
        readonly List<QuestCardView> _cards = new();

        /// <summary>받기·바꾸기를 누르면 할 일 (상태가 의뢰 캡슐로 받음). 창이 닫혀 있으면 null</summary>
        Action<QuestSO> _onTake;

        /// <summary>창이 떠 있는지</summary>
        public bool IsOpen => gameObject.activeSelf;

        /// <summary>닫기 버튼을 누름 (UIManager가 받아 창을 닫음)</summary>
        public event Action CloseClicked;

        #region Awake - 연결 확인, 닫기 버튼 연결 (처음 켜질 때 한 번)
        void Awake()
        {
            if (_view == null)
            {
                Debug.LogError("[Board] QuestBoardView 연결 안 됨", this);
                return;
            }
            _view.CloseButton.onClick.AddListener(() => CloseClicked?.Invoke());
        }
        #endregion

        #region Show - 게시판 내용과 할 일을 받아 창을 켜고 카드를 다시 만듦 (떠 있으면 내용만 바꿈): 받은 의뢰 칸, 이번 주 의뢰 카드 (버튼은 받은 의뢰가 없으면 받기, 바꿀 수 있으면 바꾸기, 아니면 보고 먼저)
        /// <param name="spec">게시판에 보일 것</param>
        /// <param name="onTake">받기·바꾸기를 누르면 할 일</param>
        public void Show(QuestBoardSpec spec, Action<QuestSO> onTake)
        {
            if (_view == null)
            {
                Debug.LogError("[Board] QuestBoardView 연결 안 됨", this);
                return;
            }
            _onTake = onTake ?? throw new ArgumentNullException(nameof(onTake));
            gameObject.SetActive(true);
            ClearCards();
            SetText(_view.HeldLabel, spec.Held != null ? HeldKey : HeldNoneKey);
            if (spec.Held != null) AddHeldCard(spec.Held, spec.HeldStatus, spec.DaysLeft);
            SetText(_view.BoardLabel, spec.Board.Count > 0 ? WeekKey : WeekNoneKey);
            // 카드 버튼 글자 키
            string buttonKey = spec.Held == null ? TakeKey : spec.CanTake ? SwitchKey : ReportFirstKey;
            foreach (QuestSO quest in spec.Board) AddBoardCard(quest, buttonKey, spec.CanTake);
        }
        #endregion

        #region Hide - 창을 끄고 카드·할 일을 비움
        public void Hide()
        {
            ClearCards();
            _onTake = null;
            gameObject.SetActive(false);
        }
        #endregion

        #region FillCard - 카드 하나를 만들어 의뢰 이름·설명·원정·기간·보상 줄을 채움
        /// <param name="list">카드를 넣을 자리</param>
        /// <param name="quest">보일 의뢰</param>
        QuestCardView FillCard(RectTransform list, QuestSO quest)
        {
            // 이 의뢰의 카드
            QuestCardView card = Instantiate(_view.CardPrefab, list);
            card.Title.StringReference.SetReference(quest.Title.TableReference, quest.Title.TableEntryReference);
            card.Description.StringReference.SetReference(quest.Description.TableReference, quest.Description.TableEntryReference);
            // 보상 연구 종류 (지금 언어)
            string reward = new LocalizedString(Table, quest.MagicReward ? RewardMagicKey : RewardRuneKey).GetLocalizedString();
            SetText(card.Info, InfoKey, quest.Days, quest.PeriodDays, quest.RewardGold, reward);
            _cards.Add(card);
            return card;
        }
        #endregion

        #region AddHeldCard - 받은 의뢰 칸: 카드 + 상태 줄 (소탕 중이면 남은 기간, 끝냈으면 보고, 지났으면 기간 지남), 버튼 없음
        /// <param name="quest">받은 의뢰</param>
        /// <param name="status">지금 보고하면 어떻게 되는지</param>
        /// <param name="daysLeft">남은 기간 (일)</param>
        void AddHeldCard(QuestSO quest, QuestReport status, int daysLeft)
        {
            // 받은 의뢰 카드
            QuestCardView card = FillCard(_view.HeldList, quest);
            card.Button.gameObject.SetActive(false);
            card.Status.gameObject.SetActive(true);
            switch (status)
            {
                case QuestReport.Success: SetText(card.Status, ClearedKey); break;
                case QuestReport.Failed: SetText(card.Status, LateKey); break;
                default: SetText(card.Status, LeftKey, daysLeft); break;
            }
        }
        #endregion

        #region AddBoardCard - 이번 주 의뢰 카드: 카드 + 버튼 (받기·바꾸기·보고 먼저), 상태 줄 없음
        /// <param name="quest">게시판 의뢰</param>
        /// <param name="buttonKey">버튼 글자 키</param>
        /// <param name="interactable">버튼을 누를 수 있는지</param>
        void AddBoardCard(QuestSO quest, string buttonKey, bool interactable)
        {
            // 게시판 의뢰 카드
            QuestCardView card = FillCard(_view.List, quest);
            card.Status.gameObject.SetActive(false);
            card.ButtonLabel.StringReference.SetReference(Table, buttonKey);
            card.Button.interactable = interactable;
            // 누를 때 쓸 의뢰 (반복 변수를 붙잡지 않게)
            QuestSO picked = quest;
            card.Button.onClick.AddListener(() => _onTake?.Invoke(picked));
        }
        #endregion

        #region SetText - 이 창 테이블의 키와 자리 값을 넣고 글자 갱신 (자리 값이 없으면 비움)
        /// <param name="text">넣을 글자</param>
        /// <param name="key">문구 키</param>
        /// <param name="args">자리 값</param>
        static void SetText(LocalizeStringEvent text, string key, params object[] args)
        {
            // 글자의 String Reference
            var reference = text.StringReference;
            reference.SetReference(Table, key);
            reference.Arguments = args != null && args.Length > 0 ? args : null;
            text.RefreshString();
        }
        #endregion

        #region ClearCards - 만든 카드를 지움 (누른 버튼의 onClick 안에서 불려도 프레임 끝에 지워짐)
        void ClearCards()
        {
            foreach (QuestCardView card in _cards)
                if (card != null) Destroy(card.gameObject);
            _cards.Clear();
        }
        #endregion
    }
}
```

---

### `Assets/Scripts/Managers/UIManager.cs`

**추가/변경 내용:** `ShowQuestBoard` region 교체

```csharp
        #region ShowQuestBoard - 게시판 창을 띄우고 게임 멈춤 (떠 있으면 내용만 바꿈. 게시판 내용·할 일은 상태가 넘김)
        /// <param name="spec">게시판에 보일 것 (받은 의뢰·이번 주 의뢰·받을 수 있는지)</param>
        /// <param name="onTake">받기·바꾸기를 누르면 할 일</param>
        public void ShowQuestBoard(QuestBoardSpec spec, Action<QuestSO> onTake)
        {
            if (_questBoard == null)
            {
                Debug.LogError("[UI] QuestBoardController 연결 안 됨");
                return;
            }
            _questBoard.Show(spec, onTake);
            RefreshMenuPause();
        }
        #endregion
```

---

### `Assets/Scripts/UI/Views/HubView.cs`

**추가/변경 내용:**

1. `_forestObjective` 필드와 `ForestObjective` 프로퍼티 지움 (소탕 목표는 의뢰 SO가 가짐)
2. `_stamina` 필드 아래에 추가:

```csharp

        /// <summary>날짜 글자 (Hub/hub.date, {0} 날짜·{1} 주. Canvas/Hud/DateText. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _dateText;

        /// <summary>보고 목표 (길드 접수원에게 보고. 인스펙터에서만 연결)</summary>
        [SerializeField] ObjectiveSO _reportObjective;

        /// <summary>침대에서 자는 연출 (Canvas/Sleep. 인스펙터에서만 연결)</summary>
        [SerializeField] SleepSequence _sleep;

        /// <summary>잠 깬 날짜 글 (Hub/hub.sleep.day, {0} 날짜. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _sleepDay;

        /// <summary>잠 깬 주 글 (Hub/hub.sleep.week, {0} 주. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _sleepWeek;

        /// <summary>새 주 알림 줄 (Hub/hub.sleep.new_week, 새 주일 때만 켬. 인스펙터에서만 연결)</summary>
        [SerializeField] GameObject _sleepNewWeek;

        /// <summary>방값 끝 알림 줄 (Hub/hub.sleep.rent_ended, 그날 방값이 끝났을 때만 켬. 인스펙터에서만 연결)</summary>
        [SerializeField] GameObject _sleepRentEnded;
```

3. `Stamina` 프로퍼티 아래에 추가:

```csharp

        /// <summary>날짜 글자</summary>
        public LocalizeStringEvent DateText => _dateText;

        /// <summary>보고 목표</summary>
        public ObjectiveSO ReportObjective => _reportObjective;

        /// <summary>침대에서 자는 연출</summary>
        public SleepSequence Sleep => _sleep;

        /// <summary>잠 깬 날짜 글</summary>
        public LocalizeStringEvent SleepDay => _sleepDay;

        /// <summary>잠 깬 주 글</summary>
        public LocalizeStringEvent SleepWeek => _sleepWeek;

        /// <summary>새 주 알림 줄</summary>
        public GameObject SleepNewWeek => _sleepNewWeek;

        /// <summary>방값 끝 알림 줄</summary>
        public GameObject SleepRentEnded => _sleepRentEnded;
```

---

### `Assets/Scripts/UI/Views/FieldView.cs`

**추가/변경 내용:**

1. `_clearObjective` 필드와 `ClearObjective` 프로퍼티 지움 (소탕 목표는 의뢰 SO가 가짐)
2. `_returnObjective` 주석: `/// <summary>소탕을 끝낸 뒤 목표 (정문으로 돌아가기. 인스펙터에서만 연결)</summary>`

---

### `Assets/Scripts/Core/RunEntry.cs`

**추가/변경 내용:**

1. `Clock` 주석: `/// <summary>판 시계 (숲은 FieldClockController가 흘리고, 기지는 ClockService가 잠으로 넘김)</summary>`
2. `Dungeon` 프로퍼티 아래에 추가:

```csharp

        /// <summary>가진 연구·공부 기회 (ResearchService만 만짐)</summary>
        public ResearchEntry Research { get; } = new();
```

---

### `Assets/Scripts/Managers/GameManager.cs`

**추가/변경 내용:** `FillDebugExpedition` region 교체

```csharp
        #region FillDebugExpedition - 숲에서 바로 Play할 때 디버그 판에 원정을 채움 (캡슐 API로): 그 주 후보에서 앞의 용병 2명을 영입(나머지는 후보), 그 주 게시판(첫 주 = 첫 의뢰)을 붙여 첫 의뢰를 받음, 방(7일치), 출발함 (숲 소탕·죽은 뒤 여관 부활 확인용)
        /// <param name="run">디버그 판 데이터</param>
        static void FillDebugExpedition(RunEntry run)
        {
            // 파티 캡슐 (영입 쪽)
            var recruit = new RecruitService(run.Party);
            recruit.RefreshWeek(run.Clock.Week, DataManager.Instance.Jobs);
            foreach (MercenaryEntry entry in recruit.Candidates)
                if (recruit.MemberCount < RecruitService.MaxMembers) recruit.Hire(entry);
            // 의뢰 목록
            IReadOnlyList<QuestSO> quests = DataManager.Instance.Quests;
            // 의뢰 캡슐 (전초기지 쪽)
            var quest = new QuestService(run.Quest);
            quest.PostWeek(run.Clock.Week, quests, true);
            if (quests.Count > 0 && quests[0] != null) quest.Take(quests[0], run.Clock.PlaySeconds);
            new InnService(run.Inn).Rent(run.Clock.Day);
            new ExpeditionService(run.Expedition).Depart();
        }
        #endregion
```

---

### `Assets/Scripts/Managers/DataManager.cs`

**추가/변경 내용:** `ValidateQuests` 맨 아래 `else if` 뒤에 추가 (summary `이름·설명 키 빔` → `이름·설명 키 빔, 소탕 목표 빔`)

```csharp
                else if (quest.Objective == null)
                    Debug.LogError($"[Data] {quest.name}의 소탕 목표 비어 있음");
```

---

### `Assets/Scripts/Flow/HubState.cs` (전체 교체)

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>전초기지에 어떻게 들어왔는지 (전 상태가 HubState 생성자로 넘김)</summary>
    public enum HubArrival
    {
        /// <summary>그냥 들어옴 (새 판 첫 도착이면 역마차 연출, 아니면 시작 위치)</summary>
        Normal,

        /// <summary>숲 정문으로 귀환 (정문 밖에서 시작, 경비병 자막, 공부 기회를 채움)</summary>
        FromField,

        /// <summary>숲에서 죽음 (여관 방 침대, 방값 기간이 아니면 정문 안쪽에서 깨어남. 공부 기회는 안 채움)</summary>
        FromDeath,
    }

    /// <summary>전초기지. 첫 도착이면 역마차 연출부터. 1인칭으로 돌아다니며 상호작용 키(F)로 여관(방값 7일치·식량)·여관 방 책상(코덱스: 룬 주문·다중 룬 마법·주문 연습·연구)·여관 방 침대(자면 다음 날 아침)·길드(영입·게시판·의뢰 보고)·정문(경비병)을 씀 → 숲. 들어올 때와 잠 깰 때 주가 바뀌었으면 새 영입 후보·게시판 의뢰가 옴 (여러 주가 지나도 한 번). 시계·여관·원정·영입·의뢰·연구·임무 일지·코덱스·책상은 캡슐이 맡고, 여기선 캡슐을 만들어 이음 (대화 선택지·금화·보상·토스트·목표·화면 글자·화면 전환·잠 연출·주문 연습 소리)</summary>
    public sealed partial class HubState : FlowStateBase
    {
        /// <summary>이 상태의 씬 이름</summary>
        public const string Scene = "Outpost";

        /// <summary>여관 주인 지점 id</summary>
        const string InnkeeperId = "innkeeper";

        /// <summary>길드 접수원 지점 id</summary>
        const string ClerkId = "clerk";

        /// <summary>임무 게시판 지점 id</summary>
        const string BoardId = "board";

        /// <summary>정문 경비병 지점 id</summary>
        const string GuardId = "guard";

        /// <summary>여관 방 문 지점 id (방값 기간이어야 열림)</summary>
        const string RoomDoorId = "room_door";

        /// <summary>여관 방 책상 위 코덱스 지점 id</summary>
        const string CodexId = "codex";

        /// <summary>여관 방 침대 지점 id (자기)</summary>
        const string BedId = "bed";

        /// <summary>경비병: 용병이 모자랄 때 대사 키 ({0} 필요한 인원)</summary>
        const string PartyRequiredKey = "hub.party_required";

        /// <summary>의뢰를 받았을 때 토스트 키 ({0} 의뢰 이름)</summary>
        const string QuestTakenKey = "hub.quest_taken";

        /// <summary>게시판에서 의뢰를 바꿨을 때 토스트 키 ({0} 새 의뢰 이름)</summary>
        const string QuestSwitchedKey = "hub.quest_switched";

        /// <summary>경비병: 의뢰 없이 나가려 할 때 대사 키</summary>
        const string QuestRequiredKey = "hub.quest_required";

        /// <summary>방값 기간이 아닐 때 방 문을 쓰면 토스트 키</summary>
        const string RoomLockedKey = "hub.room_locked";

        /// <summary>여관 주인 이름 키 (지점 이름·말한 사람)</summary>
        const string InnkeeperKey = "hub.innkeeper";

        /// <summary>길드 접수원 이름 키</summary>
        const string ClerkKey = "hub.clerk";

        /// <summary>경비병 이름 키</summary>
        const string GuardKey = "hub.guard";

        /// <summary>침대 이름 키 (지점 이름·말한 사람)</summary>
        const string BedKey = "hub.bed";

        /// <summary>여관 주인: 처음 말 걸 때 대사 키</summary>
        const string InnGreetKey = "hub.innkeeper.greet";

        /// <summary>여관 주인: 방을 잡은 뒤 대사 키 (길드를 알려 줌)</summary>
        const string InnRentedKey = "hub.innkeeper.rented";

        /// <summary>여관 주인: 식량을 판 뒤 대사 키 ({0} 지금 식량 인분)</summary>
        const string InnFoodKey = "hub.innkeeper.food_bought";

        /// <summary>여관 주인: 금화가 모자랄 때 대사 키</summary>
        const string InnNoGoldKey = "hub.innkeeper.no_gold";

        /// <summary>길드 접수원: 말 걸 때 대사 키</summary>
        const string ClerkGreetKey = "hub.clerk.greet";

        /// <summary>접수원: 보고 성공 대사 키 ({0} 의뢰 이름, {1} 금화, {2} 연구 이름)</summary>
        const string ReportSuccessKey = "hub.clerk.report_success";

        /// <summary>접수원: 보고 성공인데 줄 연구가 없을 때 대사 키 ({0} 의뢰 이름, {1} 금화)</summary>
        const string ReportGoldKey = "hub.clerk.report_gold";

        /// <summary>접수원: 아직 소탕 중일 때 대사 키 ({0} 남은 기간 일)</summary>
        const string ReportProgressKey = "hub.clerk.report_wip";

        /// <summary>접수원: 기간이 지나 실패일 때 대사 키 ({0} 의뢰 이름)</summary>
        const string ReportFailedKey = "hub.clerk.report_failed";

        /// <summary>경비병: 식량이 모자랄 때 대사 키 ({0} 필요한 인분)</summary>
        const string GuardNoFoodKey = "hub.guard.no_food";

        /// <summary>경비병: 나갈 수 있을 때 대사 키</summary>
        const string GuardReadyKey = "hub.guard.ready";

        /// <summary>경비병: 숲에서 돌아왔을 때 자막 키</summary>
        const string GuardWelcomeKey = "hub.guard.welcome";

        /// <summary>경비병: 숲에 있는 동안 주가 바뀌어 돌아왔을 때 자막 키</summary>
        const string GuardWelcomeWeekKey = "hub.guard.welcome_week";

        /// <summary>침대: 잘지 묻는 줄 키 ({0} 방값 남은 날)</summary>
        const string BedLineKey = "hub.bed.line";

        /// <summary>침대: 방값 기간이 끝나 못 잘 때 줄 키</summary>
        const string BedLockedKey = "hub.bed.locked";

        /// <summary>숲에서 죽어 여관 방에서 깨어났을 때 토스트 키</summary>
        const string RespawnInnKey = "hub.respawn.inn";

        /// <summary>숲에서 죽어 정문에서 깨어났을 때 토스트 키 (방값 기간이 아닐 때)</summary>
        const string RespawnGateKey = "hub.respawn.gate";

        /// <summary>선택지: 방 잡기 키 ({0} 방값, {1} 날 수)</summary>
        const string ChoiceRentKey = "hub.choice.rent";

        /// <summary>선택지: 식량 하루치 사기 키 ({0} 값)</summary>
        const string ChoiceFoodKey = "hub.choice.food";

        /// <summary>선택지: 용병 구하기 키</summary>
        const string ChoiceRecruitKey = "hub.choice.recruit";

        /// <summary>선택지: 의뢰 보고 키</summary>
        const string ChoiceReportKey = "hub.choice.report";

        /// <summary>선택지: 자기 키</summary>
        const string ChoiceSleepKey = "hub.choice.sleep";

        /// <summary>선택지: 출발 키</summary>
        const string ChoiceDepartKey = "hub.depart";

        /// <summary>선택지: 아직 (안 나감) 키</summary>
        const string ChoiceStayKey = "hub.choice.stay";

        /// <summary>선택지: 알았어 키</summary>
        const string ChoiceOkKey = "hub.choice.ok";

        /// <summary>선택지: 그만 (대화 끝) 키</summary>
        const string ChoiceByeKey = "hub.choice.bye";

        /// <summary>이동 튜토리얼 id</summary>
        const string MoveTutorialId = "move";

        /// <summary>둘러보기 튜토리얼 id</summary>
        const string LookTutorialId = "look";

        /// <summary>달리기 튜토리얼 id</summary>
        const string SprintTutorialId = "sprint";

        /// <summary>상호작용 튜토리얼 id (12시 안내 없음, 처음 상호작용 키를 쓰면 배움)</summary>
        const string InteractTutorialId = "interact";

        /// <summary>목표가 바뀌었을 때 토스트 키 ({0} 목표 이름, Menu 테이블)</summary>
        const string ObjectiveUpdatedKey = "menu.journal.updated";

        /// <summary>주문 그리기 튜토리얼 id (책상 연습·따라 그리기에서 판정하면 배움, 직접 취소는 뺌)</summary>
        const string DrawTutorialId = "draw";

        /// <summary>마법 등록 토스트 키 ({0} 마법 이름, Codex 테이블)</summary>
        const string SpellRegisteredKey = "codex.toast.registered";

        /// <summary>연구를 다 배웠을 때 토스트 키 ({0} 연구 이름, Codex 테이블)</summary>
        const string ResearchLearnedKey = "codex.toast.learned";

        /// <summary>전초기지 문구 테이블</summary>
        static readonly TableReference Table = "Hub";

        /// <summary>메뉴 창 문구 테이블</summary>
        static readonly TableReference MenuTable = "Menu";

        /// <summary>코덱스 문구 테이블 (마법 등록·연구 토스트)</summary>
        static readonly TableReference CodexTable = "Codex";

        /// <summary>이 상태의 씬 이름 (빌드 목록과 같음)</summary>
        public override string SceneName => Scene;

        /// <summary>들어올 때 로딩창에 팁을 띄우고 넘기기 버튼을 기다림 (플레이 씬)</summary>
        public override bool WaitsForContinue => true;

        /// <summary>Esc로 일시정지 메뉴를 열 수 있음 (플레이 씬)</summary>
        public override bool UsesPauseMenu => true;

        /// <summary>이 씬의 화면 참조</summary>
        HubView _view;

        /// <summary>판 시계 캡슐 (기지 쪽)</summary>
        ClockService _clock;

        /// <summary>여관 캡슐</summary>
        InnService _inn;

        /// <summary>원정 캡슐</summary>
        ExpeditionService _expedition;

        /// <summary>용병 파티 캡슐 (영입 쪽)</summary>
        RecruitService _recruit;

        /// <summary>의뢰 캡슐 (전초기지 쪽)</summary>
        QuestService _quest;

        /// <summary>연구 캡슐 (가진 연구·공부 기회)</summary>
        ResearchService _research;

        /// <summary>책상 캡슐</summary>
        DeskService _desk;

        /// <summary>코덱스 캡슐 (판정·이름·등록. 책상 코덱스·메뉴 주문 도감에 넘김)</summary>
        CodexService _codex;

        /// <summary>임무 일지 캡슐 (지금 목표)</summary>
        JournalService _journal;

        /// <summary>이번 진입이 첫 도착이라 역마차 연출을 트는지 (OnSceneReady에서 정함)</summary>
        bool _arriving;

        /// <summary>이번 진입이 숲에서 돌아온 것인지 (정문 밖에서 시작. 생성자 값으로 OnSceneReady에서 정함)</summary>
        bool _returning;

        /// <summary>이번 진입이 숲에서 죽어 부활한 것인지 (여관 방 침대·정문에서 시작. 생성자 값으로 OnSceneReady에서 정함)</summary>
        bool _respawning;

        /// <summary>이번 진입에서 주가 바뀌어 새 후보·게시판을 받았는지 (첫 주 제외. 경비병 자막)</summary>
        bool _newWeek;

        /// <summary>자는 사이 목표가 바뀌었는지 (잠 연출이 다 걷힌 뒤 알림)</summary>
        bool _wakeObjectiveChanged;

        /// <summary>어떻게 들어왔는지 (생성자로 받음)</summary>
        readonly HubArrival _arrival;

        #region HubState - 전초기지 상태 만들기 (어떻게 들어왔는지를 받음. 숲 귀환·죽음은 숲 상태가 넘김)
        /// <param name="arrival">어떻게 들어왔는지 (기본: 그냥 들어옴)</param>
        public HubState(HubArrival arrival = HubArrival.Normal) => _arrival = arrival;
        #endregion

        #region OnSceneReady - 캡슐(시계·여관·원정·영입·의뢰·임무 일지·코덱스·연구·책상)을 만들어 잇고 (코덱스 등록 → 토스트, 연구 다 배움 → 코덱스·토스트, 책상 연습·따라 그리기 판정 → 소리·튜토리얼, 메뉴 임무 일지·주문 도감에 출처), 정문으로 돌아왔으면 공부 기회를 채우고, 주가 바뀌었으면 새 후보·게시판을 받음. 첫 도착이면 플레이어를 하차 지점에 두고 숨김·화면 글자 숨김(연출 뒤 켬), 숲에서 죽었으면 여관 방 침대(방값 기간이 아니면 정문 안쪽), 숲에서 돌아왔으면 정문 밖, 아니면 시작 위치. 파티 수·금화·날짜 표시, 안내 글 숨김, 코덱스 표지(이름·마법진), 스태미나 막대
        protected override void OnSceneReady()
        {
            _view = FindView<HubView>();
            if (_view == null) return;
            // 이번 판 데이터
            RunEntry run = Game.Run;
            _clock = new ClockService(run.Clock);
            _inn = new InnService(run.Inn);
            _expedition = new ExpeditionService(run.Expedition);
            _recruit = new RecruitService(run.Party);
            _quest = new QuestService(run.Quest);
            _journal = new JournalService(run.Journal);
            _codex = new CodexService(run.Codex, DataManager.Instance.Spells, DataManager.Instance.Runes);
            _codex.Registered += OnSpellRegistered;
            _research = new ResearchService(run.Research, DataManager.Instance.Runes, DataManager.Instance.Spells);
            _research.Learned += OnResearchLearned;
            _view.Codex.PracticeJudged += OnPracticeJudged;
            _desk = new DeskService(_view.DeskSequence, _view.Codex, _view.Player.Head, _view.DeskSeat);
            _desk.Left += OnDeskLeft;
            _arriving = !run.HasArrived;
            _respawning = !_arriving && _arrival == HubArrival.FromDeath;
            _returning = !_arriving && _arrival == HubArrival.FromField;
            if (_returning) _research.Refill();
            _newWeek = RefreshWeek();
            _view.Player.PlaceAt(_arriving ? _view.ArrivalPoint : _respawning ? RespawnPoint() : _returning ? _view.ReturnPoint : _view.Spawn);
            _view.Player.gameObject.SetActive(!_arriving);
            _view.Hud.SetActive(!_arriving);
            _view.InteractPrompt.gameObject.SetActive(false);
            RefreshParty();
            RefreshMoney();
            RefreshDate();
            _view.Codex.ShowCover(run.PlayerName, DataManager.Instance.Runes);
            UIManager.Instance.SetJournalSource(JournalNow);
            UIManager.Instance.SetCodexSource(_codex, run.PlayerName);
            _view.Stamina.Bind(_view.Player);
        }
        #endregion

        #region Reveal - 커서 잠금. 첫 도착이면 연출을 틀고 끝나면 조작 시작, 아니면 바로 조작 시작·목표를 맞춤. 숲에서 죽어 왔으면 깨어남 토스트. 숲에서 돌아왔으면 경비병 자막(그사이 주가 바뀌었으면 역마차 얘기) → 끝나면 목표 알림 (의뢰는 접수원에게 보고해야 끝남)
        public override void Reveal()
        {
            if (_view == null) return;
            Cursor.lockState = CursorLockMode.Locked;
            if (_arriving)
            {
                _view.Opening.Finished += OnOpeningFinished;
                _view.Opening.Play();
                return;
            }
            StartControl();
            UpdateObjective(false);
            if (_respawning)
            {
                UIManager.Instance.ShowToast(Table, _inn.HasRoom(_clock.Day) ? RespawnInnKey : RespawnGateKey);
                return;
            }
            if (!_returning) return;
            UIManager.Instance.ShowSubtitle(new LocalizedString(Table, GuardKey), new LocalizedString(Table, _newWeek ? GuardWelcomeWeekKey : GuardWelcomeKey), NotifyObjective);
        }
        #endregion

        #region RespawnPoint - 숲에서 죽어 깨어나는 곳: 오늘 방값 기간이면 여관 방 침대 옆, 아니면 정문 안쪽
        Transform RespawnPoint() => _inn.HasRoom(_clock.Day) ? _view.BedPoint : _view.Spawn;
        #endregion

        #region OnOpeningFinished - 연출이 끝남: 도착 표시, 플레이어·화면 글자 켜고 조작 시작 (연출 카메라는 이미 꺼져서 같은 프레임에 플레이어 카메라로 넘어감). 첫 목표를 정하고 동승 용병 대사 자막 → 끝나면 임무 일지 갱신 알림
        void OnOpeningFinished()
        {
            _view.Opening.Finished -= OnOpeningFinished;
            _arriving = false;
            Game.Run.HasArrived = true;
            _view.Player.gameObject.SetActive(true);
            _view.Hud.SetActive(true);
            StartControl();
            UpdateObjective(false);
            UIManager.Instance.ShowSubtitle(_view.ArrivalSpeaker, _view.ArrivalLine, NotifyObjective);
        }
        #endregion

        #region NotifyObjective - 지금 목표가 있으면 "임무 일지 갱신: 이름" 토스트
        void NotifyObjective()
        {
            // 지금 목표 (임무 일지 캡슐)
            ObjectiveSO objective = _journal.Current;
            if (objective == null) return;
            UIManager.Instance.ShowToast(MenuTable, ObjectiveUpdatedKey, objective.Title.GetLocalizedString());
        }
        #endregion

        #region StartControl - 지점 알림 구독, 조작·지점 찾기 켬 (로딩창을 넘길 때 누른 키는 구독 전이라 안 들어감), 안 배운 조작 안내 알림
        void StartControl()
        {
            _view.Detector.TargetChanged += OnTargetChanged;
            _view.Detector.Interacted += OnInteracted;
            SetControl(true);
            // 안 배운 조작 안내만 차례로 12시에 (배운 건 TutorialManager가 거름)
            TutorialManager.Instance.Notify(MoveTutorialId);
            TutorialManager.Instance.Notify(LookTutorialId);
            TutorialManager.Instance.Notify(SprintTutorialId);
        }
        #endregion

        #region SetControl - 조작·지점 찾기 켜고 끄기 (문을 드나드는 페이드·잠 연출 동안 끔. 씬이 내려갔으면 무시)
        /// <param name="on">켤지</param>
        void SetControl(bool on)
        {
            if (_view == null) return;
            _view.Player.enabled = on;
            _view.Detector.enabled = on;
        }
        #endregion

        #region Exit - 연출(첫 도착·잠) 중이면 알림 없이 멈춤, 알림 구독 해제, 책상이면 코덱스를 바로 덮고 머리를 바로 되돌림(책상 캡슐), 조작·지점 찾기 끔, 커서 풀기, 조작 안내·자막 정리, 메뉴 임무 일지·주문 도감 출처를 놓음
        public override void Exit()
        {
            if (_view != null)
            {
                _view.Opening.Finished -= OnOpeningFinished;
                _view.Opening.Cancel();
                _view.Sleep.Stop();
                _view.Detector.TargetChanged -= OnTargetChanged;
                _view.Detector.Interacted -= OnInteracted;
                _view.Codex.PracticeJudged -= OnPracticeJudged;
                if (_desk != null)
                {
                    _desk.Left -= OnDeskLeft;
                    _desk.ForceStop();
                }
                SetControl(false);
            }
            if (_codex != null) _codex.Registered -= OnSpellRegistered;
            if (_research != null) _research.Learned -= OnResearchLearned;
            TutorialManager.Instance.Clear();
            UIManager.Instance.HideSubtitle();
            UIManager.Instance.ClearJournalSource();
            UIManager.Instance.ClearCodexSource();
            Cursor.lockState = CursorLockMode.None;
        }
        #endregion

        #region OnTargetChanged - 바라보는 지점이 있으면 "[키] 이름", 없으면 숨김 (Play를 끌 때처럼 안내 글이 먼저 지워졌으면 무시)
        /// <param name="target">바라보는 지점 (없으면 null)</param>
        void OnTargetChanged(InteractPointView target)
        {
            // 안내 글 (씬이 내려가는 중이면 없음)
            var prompt = _view != null ? _view.InteractPrompt : null;
            if (prompt == null) return;
            if (target == null)
            {
                prompt.gameObject.SetActive(false);
                return;
            }
            prompt.StringReference.Arguments = new object[] { _view.Detector.KeyName, target.Label.GetLocalizedString() };
            prompt.gameObject.SetActive(true);
            prompt.RefreshString();
        }
        #endregion

        #region OnInteracted - 처음 쓰면 상호작용 배움. 문이면 드나들고, 아니면 지점 id로 나눔: 여관 주인·접수원·게시판·경비병·코덱스·침대. 모르는 id는 경고
        /// <param name="target">상호작용 키를 누를 때 바라본 지점</param>
        void OnInteracted(InteractPointView target)
        {
            TutorialManager.Instance.MarkLearned(InteractTutorialId);
            if (target.TryGetComponent(out DoorView door))
            {
                UseDoor(target, door);
                return;
            }
            switch (target.Id)
            {
                case InnkeeperId: TalkInnkeeper(InnGreetKey); break;
                case ClerkId: TalkClerk(); break;
                case BoardId: OpenBoard(); break;
                case GuardId: TalkGuard(); break;
                case CodexId: UseDesk(); break;
                case BedId: TalkBed(); break;
                default: Debug.LogWarning($"[Hub] 모르는 지점 id: {target.Id} ({target.name})"); break;
            }
        }
        #endregion

        #region UseDoor - 방 문은 오늘 방값 기간이어야 열림. 화면이 덮인 사이 도착 지점으로 옮기고, 다 걷히면 조작을 돌려줌
        /// <param name="target">쓴 문 지점</param>
        /// <param name="door">문 도착 지점</param>
        void UseDoor(InteractPointView target, DoorView door)
        {
            if (door.Destination == null)
            {
                Debug.LogError($"[Hub] 문 도착 지점 없음: {target.name}", target);
                return;
            }
            if (string.Equals(target.Id, RoomDoorId, StringComparison.Ordinal) && !_inn.HasRoom(_clock.Day))
            {
                UIManager.Instance.ShowToast(Table, RoomLockedKey);
                return;
            }
            if (!UIManager.Instance.FadeThrough(() => _view.Player.PlaceAt(door.Destination), () => SetControl(true))) return;
            SetControl(false);
        }
        #endregion

        #region UseDesk - 책상에 앉음: 조작·화면 글자를 끄고 책상 캡슐이 커서를 풀고 머리를 옮긴 뒤 코덱스를 엶 (코덱스·연구 캡슐을 넘김)
        void UseDesk()
        {
            if (_desk.IsActive) return;
            SetControl(false);
            _view.Hud.SetActive(false);
            _desk.Sit(_codex, _research);
        }
        #endregion

        #region OnDeskLeft - 책상에서 일어나기 연출이 끝남 (책상 캡슐 알림): 화면 글자·조작 켬
        void OnDeskLeft()
        {
            if (_view == null) return;
            _view.Hud.SetActive(true);
            SetControl(true);
        }
        #endregion

        #region OnPracticeJudged - 책상 연습·따라 그리기 판정 (코덱스 알림): 성공이면 그 주문의 성공 사운드, 실패면 실패 사운드 (실전과 같게. 소리를 안 넣었으면 조용히 넘어감), 직접 취소가 아니면 주문 그리기 배움
        /// <param name="spec">판정 결과</param>
        void OnPracticeJudged(SpellJudgeSpec spec)
        {
            // 소리를 낼 곳 (없으면 무음)
            AudioManager audio = AudioManager.Instance;
            if (audio != null)
            {
                if (spec.IsFailure) audio.Play(DataManager.Instance.CastFailSound);
                else if (spec.IsCast) audio.Play(_codex.SuccessSoundAt(spec.Candidate.ShapeIndex));
            }
            if (spec.Reason != SpellJudgeReason.Canceled) TutorialManager.Instance.MarkLearned(DrawTutorialId);
        }
        #endregion

        #region OnSpellRegistered - 다중 룬 마법을 새로 등록함 (코덱스 캡슐 알림): 토스트
        /// <param name="spell">등록한 마법</param>
        void OnSpellRegistered(SpellSO spell) => UIManager.Instance.ShowToast(CodexTable, SpellRegisteredKey, spell.Name.GetLocalizedString());
        #endregion

        #region OnResearchLearned - 연구를 다 배움 (연구 캡슐 알림): 코덱스 캡슐에 넣음 (다중 룬 마법 연구는 등록, 룬 주문 연구는 룬을 익힘), 토스트
        /// <param name="item">다 배운 연구</param>
        void OnResearchLearned(ResearchItemEntry item)
        {
            if (item.Spell != null) _codex.RegisterSpell(item.Spell);
            else _codex.LearnRune(item.Rune);
            UIManager.Instance.ShowToast(CodexTable, ResearchLearnedKey, ResearchService.NameOf(item));
        }
        #endregion

        #region HandleCancel - Esc: 책상이면 책상 캡슐이 처리 (그리는 중엔 그리기 취소, 아니면 일어남), 잠 연출 중이면 먹음 (일시정지 메뉴 안 엶). 아니면 처리 안 함
        public override bool HandleCancel() => _view != null && ((_desk != null && _desk.HandleCancel()) || _view.Sleep.IsPlaying);
        #endregion

        #region TalkInnkeeper - 여관 주인 대화: 방 잡기(오늘 방값 기간이 아닐 때, 7일치)·식량 하루치 사기·그만
        /// <param name="lineKey">이번 대사 키</param>
        /// <param name="lineArgs">대사 자리 값</param>
        void TalkInnkeeper(string lineKey, params object[] lineArgs)
        {
            // 이번 선택지
            var choices = new List<DialogueChoiceEntry>();
            if (!_inn.HasRoom(_clock.Day)) choices.Add(new DialogueChoiceEntry(Table, ChoiceRentKey, RentRoom, InnService.RoomPrice, InnService.RoomDays));
            choices.Add(new DialogueChoiceEntry(Table, ChoiceFoodKey, BuyFood, InnService.FoodPrice(PartySize())));
            choices.Add(new DialogueChoiceEntry(Table, ChoiceByeKey, UIManager.Instance.HideDialogue));
            UIManager.Instance.ShowDialogue(Table, InnkeeperKey, lineKey, choices, lineArgs);
        }
        #endregion

        #region RentRoom - 금화가 되면 방값을 내고 여관 캡슐로 오늘부터 7일치 방을 잡음. 주인이 길드를 알려 주고 목표 갱신
        void RentRoom()
        {
            if (Game.Run.Gold < InnService.RoomPrice)
            {
                TalkInnkeeper(InnNoGoldKey);
                return;
            }
            Game.Run.Gold -= InnService.RoomPrice;
            _inn.Rent(_clock.Day);
            RefreshMoney();
            TalkInnkeeper(InnRentedKey);
            UpdateObjective(true);
        }
        #endregion

        #region BuyFood - 금화가 되면 지금 인원의 하루치 식량을 사서 원정 캡슐에 더함
        void BuyFood()
        {
            // 하루치 값 (금화)
            int price = InnService.FoodPrice(PartySize());
            if (Game.Run.Gold < price)
            {
                TalkInnkeeper(InnNoGoldKey);
                return;
            }
            Game.Run.Gold -= price;
            _expedition.AddRations(PartySize());
            RefreshMoney();
            TalkInnkeeper(InnFoodKey, _expedition.Rations);
        }
        #endregion

        #region TalkClerk - 길드 접수원 대화: 의뢰 보고(받은 의뢰가 있을 때)·용병 구하기·그만
        void TalkClerk()
        {
            // 이번 선택지
            var choices = new List<DialogueChoiceEntry>();
            if (_quest.HasQuest) choices.Add(new DialogueChoiceEntry(Table, ChoiceReportKey, Report));
            choices.Add(new DialogueChoiceEntry(Table, ChoiceRecruitKey, OpenRecruit));
            choices.Add(new DialogueChoiceEntry(Table, ChoiceByeKey, UIManager.Instance.HideDialogue));
            UIManager.Instance.ShowDialogue(Table, ClerkKey, ClerkGreetKey, choices);
        }
        #endregion

        #region Report - 접수원 보고 (의뢰 캡슐이 보고한 날로 판정): 성공이면 금화와 보상 연구(연구 캡슐이 코덱스에 없는 것 중에서)를 주고 결과 대사, 기간이 지났으면 실패 대사, 소탕 중이면 남은 기간. 목표 갱신
        void Report()
        {
            // 보고 결과와 보고한 의뢰
            QuestReport result = _quest.Report(_clock.Now, out QuestSO quest);
            switch (result)
            {
                case QuestReport.Success:
                    Game.Run.Gold += quest.RewardGold;
                    RefreshMoney();
                    // 받은 보상 연구 (줄 게 없으면 null)
                    ResearchItemEntry research = _research.GiveReward(quest.MagicReward, _codex.LearnedRunes(), _codex.CollectedSpells());
                    if (research != null) LineOk(ClerkKey, ReportSuccessKey, quest.Title.GetLocalizedString(), quest.RewardGold, ResearchService.NameOf(research));
                    else LineOk(ClerkKey, ReportGoldKey, quest.Title.GetLocalizedString(), quest.RewardGold);
                    break;
                case QuestReport.Failed:
                    LineOk(ClerkKey, ReportFailedKey, quest.Title.GetLocalizedString());
                    break;
                case QuestReport.InProgress:
                    LineOk(ClerkKey, ReportProgressKey, _quest.DaysLeft(_clock.Now));
                    break;
                default:
                    UIManager.Instance.HideDialogue();
                    return;
            }
            UpdateObjective(true);
        }
        #endregion

        #region OpenRecruit - 영입 창을 엶 (후보는 그 주에 이미 뽑혀 있음. 대화는 창을 연 뒤 닫아서 게임이 안 풀림)
        void OpenRecruit()
        {
            ShowRecruit();
            UIManager.Instance.HideDialogue();
        }
        #endregion

        #region ShowRecruit - 영입 창을 지금 후보·파티 복사본으로 띄움 (영입·내보내기 뒤에도 다시 불러 목록을 새로 넘김)
        void ShowRecruit() => UIManager.Instance.ShowRecruit(_recruit.Candidates, _recruit.Members, RecruitService.MaxMembers, Hire, Dismiss);
        #endregion

        #region Hire - 영입 캡슐이 후보를 파티로 옮기면(자리가 있을 때) 창 목록·파티 수·목표 갱신
        /// <param name="entry">영입할 후보</param>
        void Hire(MercenaryEntry entry)
        {
            if (!_recruit.Hire(entry)) return;
            ShowRecruit();
            RefreshParty();
            UpdateObjective(true);
        }
        #endregion

        #region Dismiss - 영입 캡슐이 파티원을 후보로 되돌리면 창 목록·파티 수·목표 갱신
        /// <param name="entry">내보낼 파티원</param>
        void Dismiss(MercenaryEntry entry)
        {
            if (!_recruit.Dismiss(entry)) return;
            ShowRecruit();
            RefreshParty();
            UpdateObjective(true);
        }
        #endregion

        #region OpenBoard - 게시판 창: 받은 의뢰와 이번 주 의뢰 (받기·바꾸기는 의뢰 캡슐이 정함)
        void OpenBoard() => UIManager.Instance.ShowQuestBoard(BoardNow(), TakeQuest);
        #endregion

        #region BoardNow - 게시판 창에 보일 것: 의뢰 캡슐의 받은 의뢰·지금 보고하면 어떻게 되는지·남은 기간, 이번 주 의뢰, 받기·바꾸기를 누를 수 있는지
        QuestBoardSpec BoardNow() => new(_quest.Current, _quest.Status(_clock.Now), _quest.DaysLeft(_clock.Now), _quest.Board, _quest.CanTake(_clock.Now));
        #endregion

        #region TakeQuest - 의뢰 캡슐로 게시판 의뢰를 받거나 바꿈 (못 받으면 무시). 창을 새로 그리고, 목표가 바뀌면 목표 알림, 아니면 "의뢰를 받았어"·"의뢰를 바꿨어" 토스트
        /// <param name="quest">받을 의뢰</param>
        void TakeQuest(QuestSO quest)
        {
            // 바꾸기인지 (받은 의뢰가 있었는지)
            bool switching = _quest.HasQuest;
            if (!_quest.Take(quest, _clock.Now)) return;
            UIManager.Instance.ShowQuestBoard(BoardNow(), TakeQuest);
            if (!UpdateObjective(true)) UIManager.Instance.ShowToast(Table, switching ? QuestSwitchedKey : QuestTakenKey, quest.Title.GetLocalizedString());
        }
        #endregion

        #region TalkGuard - 정문 경비병: 원정 캡슐이 첫 출발 전 모자란 것(용병·의뢰·식량)을 찾으면 말로 막음. 됐거나 첫 출발 뒤면 출발·아직
        void TalkGuard()
        {
            switch (_expedition.Check(_recruit.MemberCount, RecruitService.MaxMembers, _quest.HasQuest, NeededRations()))
            {
                case ExpeditionBlock.Party:
                    LineOk(GuardKey, PartyRequiredKey, RecruitService.MaxMembers);
                    return;
                case ExpeditionBlock.Quest:
                    LineOk(GuardKey, QuestRequiredKey);
                    return;
                case ExpeditionBlock.Food:
                    LineOk(GuardKey, GuardNoFoodKey, NeededRations());
                    return;
            }
            // 나갈 때 선택지
            var choices = new[]
            {
                new DialogueChoiceEntry(Table, ChoiceDepartKey, Depart),
                new DialogueChoiceEntry(Table, ChoiceStayKey, UIManager.Instance.HideDialogue),
            };
            UIManager.Instance.ShowDialogue(Table, GuardKey, GuardReadyKey, choices);
        }
        #endregion

        #region LineOk - 한마디 + 알았어 (경비병·접수원·침대)
        /// <param name="speakerKey">말한 사람 키</param>
        /// <param name="lineKey">대사 키</param>
        /// <param name="lineArgs">대사 자리 값</param>
        void LineOk(string speakerKey, string lineKey, params object[] lineArgs)
        {
            // 하나뿐인 선택지
            var choices = new[] { new DialogueChoiceEntry(Table, ChoiceOkKey, UIManager.Instance.HideDialogue) };
            UIManager.Instance.ShowDialogue(Table, speakerKey, lineKey, choices, lineArgs);
        }
        #endregion

        #region Depart - 원정 캡슐이 출발 표시(식량은 숲에서 하루마다 먹음), 의뢰 캡슐이 기한을 정함(처음 한 번), 대화를 닫고 숲으로
        void Depart()
        {
            _expedition.Depart();
            _quest.StartDeadline(_clock.Now, ClockEntry.DaySeconds);
            UpdateObjective(false);
            UIManager.Instance.HideDialogue();
            Game.ChangeState(new FieldState());
        }
        #endregion

        #region TalkBed - 침대: 오늘 방값 기간이면 잘지 묻고 (방값 남은 날), 끝났으면 못 잔다는 줄
        void TalkBed()
        {
            // 오늘 날짜
            int day = _clock.Day;
            if (!_inn.HasRoom(day))
            {
                LineOk(BedKey, BedLockedKey);
                return;
            }
            // 잘지 고르는 선택지
            var choices = new[]
            {
                new DialogueChoiceEntry(Table, ChoiceSleepKey, StartSleep),
                new DialogueChoiceEntry(Table, ChoiceByeKey, UIManager.Instance.HideDialogue),
            };
            UIManager.Instance.ShowDialogue(Table, BedKey, BedLineKey, choices, _inn.DaysLeft(day));
        }
        #endregion

        #region StartSleep - 자기: 대화를 닫고 잠 연출을 틀면(덮이면 날짜를 넘김, 걷히면 조작을 돌려줌) 조작·화면 글자를 끔. 이미 도는 중이면 무시
        void StartSleep()
        {
            UIManager.Instance.HideDialogue();
            if (!_view.Sleep.Play(OnSleepBlack, OnSleepDone)) return;
            SetControl(false);
            _view.Hud.SetActive(false);
        }
        #endregion

        #region OnSleepBlack - 잠 연출이 다 덮음: 시계 캡슐로 다음 날 아침, 주가 바뀌었으면 새 후보·게시판, 그날로 방값이 끝났는지, 침대 옆에 세우고 잠 깬 글(날짜·주·새 주·방값 끝)과 날짜 표시·목표를 맞춤
        void OnSleepBlack()
        {
            if (_view == null) return;
            // 자기 전에 방값 기간이었는지 (디버그로 침대 없이 자면 아닐 수 있음)
            bool hadRoom = _inn.HasRoom(_clock.Day);
            // 새 날짜
            int day = _clock.Sleep();
            // 새 주가 와서 후보·게시판을 받았는지
            bool newWeek = RefreshWeek();
            _view.Player.PlaceAt(_view.BedPoint);
            SetArgs(_view.SleepDay, day);
            SetArgs(_view.SleepWeek, _clock.Week);
            _view.SleepNewWeek.SetActive(newWeek);
            _view.SleepRentEnded.SetActive(hadRoom && !_inn.HasRoom(day));
            RefreshDate();
            _wakeObjectiveChanged = UpdateObjective(false);
        }
        #endregion

        #region OnSleepDone - 잠 연출이 다 걷힘: 화면 글자·조작을 켜고, 자는 사이 목표가 바뀌었으면 알림
        void OnSleepDone()
        {
            if (_view == null) return;
            _view.Hud.SetActive(true);
            SetControl(true);
            if (_wakeObjectiveChanged) NotifyObjective();
        }
        #endregion

        #region RefreshWeek - 지금 주에 영입 캡슐이 새 후보를, 의뢰 캡슐이 게시판을 아직 안 받았으면 받음 (여러 주가 지나도 한 번). 첫 주가 아니고 새로 받았으면 true (새 주 알림)
        bool RefreshWeek()
        {
            // 지금 주
            int week = _clock.Week;
            // 새 후보를 뽑았는지
            bool candidates = _recruit.RefreshWeek(week, DataManager.Instance.Jobs);
            // 새 게시판을 붙였는지 (첫 출발 전이면 첫 의뢰도 계속 붙음)
            bool board = _quest.PostWeek(week, DataManager.Instance.Quests, !_expedition.HasDeparted);
            return week > 1 && (candidates || board);
        }
        #endregion

        #region PartySize - 원정 인원 (플레이어 + 파티 용병)
        int PartySize() => 1 + _recruit.MemberCount;
        #endregion

        #region NeededRations - 받은 의뢰에 필요한 식량 (인원 × 원정 기간 인분. 의뢰가 없으면 0. 첫 출발 검사)
        int NeededRations() => _quest.NeededDays * PartySize();
        #endregion

        #region NextObjective - 캡슐 상태로 지금 목표를 정함: (받은 의뢰를 끝냈거나 기간이 지났으면) 보고 → 방 → (의뢰를 받고 나간 뒤) 그 의뢰의 소탕 → 길드(파티·의뢰) → 정문 → 없음
        ObjectiveSO NextObjective()
        {
            if (_quest.Status(_clock.Now) is QuestReport.Success or QuestReport.Failed) return _view.ReportObjective;
            if (!_inn.HasRoom(_clock.Day)) return _view.FirstObjective;
            if (_quest.HasQuest && _expedition.HasDeparted) return _quest.Current.Objective;
            if (_recruit.MemberCount < RecruitService.MaxMembers || !_quest.HasQuest) return _quest.HasCompletedAny ? null : _view.GuildObjective;
            return _expedition.HasDeparted ? null : _view.DepartObjective;
        }
        #endregion

        #region UpdateObjective - 캡슐 상태로 정한 목표를 임무 일지 캡슐에 넣고, 바뀌었으면 (notify면) 알림. 바뀌었으면 true
        /// <param name="notify">바뀌면 "임무 일지 갱신" 토스트를 띄울지</param>
        bool UpdateObjective(bool notify)
        {
            if (!_journal.Set(NextObjective())) return false;
            if (notify) NotifyObjective();
            return true;
        }
        #endregion

        #region JournalNow - 메뉴 임무 일지 탭에 보일 것: 임무 일지 캡슐의 목표, 의뢰 캡슐의 받은 의뢰·기한, 판 시각 (탭이 열릴 때마다 부름)
        JournalSpec JournalNow() => new(_journal.Current, _quest.Current, _quest.Deadline, _clock.Now);
        #endregion

        #region RefreshParty - 파티 수 표시 갱신 ({0}/{1})
        void RefreshParty()
        {
            _view.PartyText.StringReference.Arguments = new object[] { _recruit.MemberCount, RecruitService.MaxMembers };
            _view.PartyText.RefreshString();
        }
        #endregion

        #region RefreshMoney - 금화·식량 표시 갱신 ({0} 금화, {1} 식량 인분)
        void RefreshMoney()
        {
            _view.MoneyText.StringReference.Arguments = new object[] { Game.Run.Gold, _expedition.Rations };
            _view.MoneyText.RefreshString();
        }
        #endregion

        #region RefreshDate - 날짜 표시 갱신 ({0} 날짜, {1} 주)
        void RefreshDate() => SetArgs(_view.DateText, _clock.Day, _clock.Week);
        #endregion

        #region SetArgs - 글자에 자리 값을 넣고 다시 읽음 (키는 씬에 넣어 둔 것)
        /// <param name="text">넣을 글자</param>
        /// <param name="args">자리 값</param>
        static void SetArgs(LocalizeStringEvent text, params object[] args)
        {
            text.StringReference.Arguments = args;
            text.RefreshString();
        }
        #endregion
    }
}
```

---

### `Assets/Scripts/Flow/HubState.Debug.cs` (전체 교체)

```csharp
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Mage
{
    /// <summary>전초기지 상태 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 디버그 패널(DebugWindow)에 붙일 곳(이 상태·시계·코덱스·연구 캡슐)을 넘기고, 여러 캡슐·판 데이터에 걸치는 조작(금화·첫 도착 연출·방·방값 남은 날·용병·식량·첫 출발·의뢰·소탕·기간 지나게·게시판 다시 붙이기·연구 넣기)을 캡슐 진입점으로 만든 뒤 화면 글자·목표를 맞춤. 어디서든 경비병·접수원과 말하기, 침대 없이 자고 일어나기 (실제 경로 그대로)</summary>
    public sealed partial class HubState
    {
        /// <summary>조작을 막을지 (씬 준비 전·첫 도착 연출 중·잠 연출 중)</summary>
        public override bool DebugBusy => _view == null || _arriving || _view.Sleep.IsPlaying;

        #region DebugTargets - 조작을 붙일 곳: 기본(이 상태·튜토리얼 담당), 시계·코덱스·연구 캡슐 (씬 준비 전엔 기본만)
        public override IEnumerable<object> DebugTargets()
        {
            foreach (object target in base.DebugTargets()) yield return target;
            if (_view == null) yield break;
            yield return _clock;
            yield return _codex;
            yield return _research;
        }
        #endregion

        #region DebugGold - 금화 (넣으면 0 이상으로 자르고 금화·식량 표시 갱신)
        [DebugControl("판", "금화")]
        int DebugGold
        {
            get => Game.Run.Gold;
            set
            {
                Game.Run.Gold = Mathf.Max(0, value);
                RefreshMoney();
            }
        }
        #endregion

        #region DebugArrived - 첫 도착 연출(역마차)을 봤는지 (끄면 다음 전초기지 진입 때 연출부터)
        [DebugControl("판", "첫 도착 연출 봄")]
        bool DebugArrived
        {
            get => Game.Run.HasArrived;
            set => Game.Run.HasArrived = value;
        }
        #endregion

        #region DebugRoom - 오늘 방값 기간인지 (켜면 여관 캡슐로 오늘부터 7일치, 끄면 방 없음. 금화는 안 씀). 목표 갱신
        [DebugControl("전초기지", "여관 방 잡음")]
        bool DebugRoom
        {
            get => _inn.HasRoom(_clock.Day);
            set
            {
                if (value == _inn.HasRoom(_clock.Day)) return;
                if (value) _inn.Rent(_clock.Day);
                else _inn.DebugSetDaysLeft(_clock.Day, 0);
                UpdateObjective(true);
            }
        }
        #endregion

        #region DebugRoomDays - 오늘부터 방값 남은 날 (0이면 방 없음, 1이면 오늘 밤이 마지막). 목표 갱신
        [DebugControl("전초기지", "방값 남은 날")]
        int DebugRoomDays
        {
            get => _inn.DaysLeft(_clock.Day);
            set
            {
                _inn.DebugSetDaysLeft(_clock.Day, Mathf.Max(0, value));
                UpdateObjective(true);
            }
        }
        #endregion

        #region DebugMembers - 파티 용병 수 (0~최대. 영입 캡슐로 그 주 후보를 받고 앞에서부터 영입, 줄이면 뒤에서부터 내보냄). 파티 수·목표 갱신
        [DebugControl("전초기지", "용병 수")]
        int DebugMembers
        {
            get => _recruit.MemberCount;
            set
            {
                // 맞출 용병 수
                int target = Mathf.Clamp(value, 0, RecruitService.MaxMembers);
                _recruit.RefreshWeek(_clock.Week, DataManager.Instance.Jobs);
                foreach (MercenaryEntry entry in _recruit.Candidates)
                    if (_recruit.MemberCount < target) _recruit.Hire(entry);
                // 지금 파티 (뒤에서부터 내보냄)
                MercenaryEntry[] members = _recruit.Members;
                for (int i = members.Length - 1; i >= 0 && _recruit.MemberCount > target; i--) _recruit.Dismiss(members[i]);
                RefreshParty();
                UpdateObjective(true);
            }
        }
        #endregion

        #region DebugRations - 원정 식량 (인분, 금화는 안 씀). 금화·식량 표시 갱신
        [DebugControl("전초기지", "식량 (인분)")]
        int DebugRations
        {
            get => _expedition.Rations;
            set
            {
                _expedition.DebugSetRations(value);
                RefreshMoney();
            }
        }
        #endregion

        #region DebugDeparted - 첫 출발을 했는지 (켜면 경비병이 모자란 걸 안 따짐). 목표 갱신
        [DebugControl("전초기지", "첫 출발함")]
        bool DebugDeparted
        {
            get => _expedition.HasDeparted;
            set
            {
                if (value == _expedition.HasDeparted) return;
                _expedition.DebugSetDeparted(value);
                UpdateObjective(true);
            }
        }
        #endregion

        #region DebugTalkGuard - 정문 경비병과 말하기 (모자란 게 있으면 막는 말, 아니면 출발 선택지)
        [DebugControl("전초기지", "경비병과 말하기")]
        string DebugTalkGuard()
        {
            if (DebugBusy) return "지금은 안 됨";
            TalkGuard();
            return "경비병 대화 (출발을 고르면 숲으로)";
        }
        #endregion

        #region DebugTalkClerk - 길드 접수원과 말하기 (받은 의뢰가 있으면 의뢰 보고 선택지)
        [DebugControl("전초기지", "접수원과 말하기")]
        string DebugTalkClerk()
        {
            if (DebugBusy) return "지금은 안 됨";
            TalkClerk();
            return "접수원 대화 (의뢰 보고·용병 구하기)";
        }
        #endregion

        #region DebugSleep - 침대 없이 자고 일어나기 (잠 연출·날짜·주 갱신·방값 끝 실제 경로. 방값 검사 없음)
        [DebugControl("전초기지", "자고 일어나기")]
        string DebugSleep()
        {
            if (DebugBusy || _desk.IsActive) return "지금은 안 됨";
            StartSleep();
            return string.Format(CultureInfo.InvariantCulture, "잠 연출 → {0}일째 아침", _clock.Day + 1);
        }
        #endregion

        #region DebugQuestTaken - 첫 의뢰를 받았는지 (켜면 의뢰 캡슐로 게시판과 상관없이 받기, 끄면 의뢰를 비움). 목표 갱신
        [DebugControl("의뢰", "첫 의뢰 받음")]
        bool DebugQuestTaken
        {
            get => _quest.HasQuest;
            set
            {
                if (value == _quest.HasQuest) return;
                if (value)
                {
                    // 게시판 의뢰 목록
                    IReadOnlyList<QuestSO> quests = DataManager.Instance.Quests;
                    if (quests.Count == 0 || quests[0] == null) return;
                    _quest.DebugTake(quests[0]);
                }
                else _quest.DebugDrop();
                UpdateObjective(true);
            }
        }
        #endregion

        #region DebugQuestCleared - 받은 의뢰의 소탕을 끝냈는지 (의뢰가 없으면 안 바뀜. 접수원에게 보고하면 정산). 목표 갱신
        [DebugControl("의뢰", "소탕 끝냄")]
        bool DebugQuestCleared
        {
            get => _quest.DebugCleared;
            set
            {
                _quest.DebugSetCleared(value);
                UpdateObjective(true);
            }
        }
        #endregion

        #region DebugQuestLate - 받은 의뢰의 기한을 지금으로 (보고하면 실패, 게시판 바꾸기 막힘). 판 시각이 0이면 못 넣음 (기한 0 = 안 셈). 목표 갱신
        [DebugControl("의뢰", "기간 지나게")]
        string DebugQuestLate()
        {
            if (_clock.Now <= 0f) return "판 시각이 0이라 못 넣음 (한 번 자거나 숲을 다녀온 뒤)";
            if (!_quest.DebugSetDeadline(_clock.Now)) return "받은 의뢰 없음";
            UpdateObjective(true);
            return "기한 = 지금 (보고하면 실패, 게시판 바꾸기 막힘)";
        }
        #endregion

        #region DebugRepost - 이번 주 게시판을 다시 붙임 (받은 의뢰는 그대로)
        [DebugControl("의뢰", "게시판 다시 붙이기")]
        string DebugRepost()
        {
            _quest.DebugRepost(_clock.Week, DataManager.Instance.Quests, !_expedition.HasDeparted);
            return string.Format(CultureInfo.InvariantCulture, "{0}주째 게시판 {1}개", _clock.Week, _quest.Board.Length);
        }
        #endregion

        #region DebugGiveRune - 룬 주문 연구 하나 넣기 (보고 보상과 같은 경로, 없으면 다중 룬 마법 연구)
        [DebugControl("연구", "룬 주문 연구 넣기")]
        string DebugGiveRune() => DebugGive(false);
        #endregion

        #region DebugGiveMagic - 다중 룬 마법 연구 하나 넣기 (보고 보상과 같은 경로, 없으면 룬 주문 연구)
        [DebugControl("연구", "다중 룬 마법 연구 넣기")]
        string DebugGiveMagic() => DebugGive(true);
        #endregion

        #region DebugGive - 연구 캡슐이 코덱스에 없는 것 중 하나를 줌. 받은 연구 이름·횟수 (줄 게 없으면 그렇다고)
        /// <param name="magic">다중 룬 마법 연구를 먼저 줄지</param>
        string DebugGive(bool magic)
        {
            // 받은 연구
            ResearchItemEntry item = _research.GiveReward(magic, _codex.LearnedRunes(), _codex.CollectedSpells());
            return item == null
                ? "줄 연구 없음 (다 알거나 다 가짐, 연구 글 있는 것만)"
                : string.Format(CultureInfo.InvariantCulture, "{0} ({1}번)", ResearchService.NameOf(item), ResearchService.StudyCount(item));
        }
        #endregion
    }
}
#endif
```

---

### `Assets/Scripts/Flow/FieldState.cs`

**추가/변경 내용:**

1. 클래스 summary 교체:

```csharp
    /// <summary>숲. 전초기지를 둘러싼 원형 3지역 회색 숲에 마법사·용병·적(쓰러뜨린 적은 쓰러진 자리에 시체), 지역마다 차원문(24m 안에 가면 발견), 1지역 고블린 던전(지하, 보스)을 두고 현장 시전·안개 지도·시계·12시 안내(전투 중엔 숨김)를 켬. 숲이 70% 넘게 빈 채 나갔으면 들어올 때 가장 가까운 차원문의 리셋 연출 뒤 시체가 일어남. 숲 가운데 전초기지 정문에서 F로 귀환, 소탕 대상을 다 쓰러뜨리면 의뢰 목표 달성 (기간은 접수원 보고 때 따짐). 하루가 지날 때마다 원정 식량을 인원만큼 먹고 모자라면 굶음. 죽으면 금화를 떨구고 덮개 밑에서 용병 도망을 빠르게 돌린 뒤 여관 방 침대(방값 기간이 아니면 정문)에서 부활. 숲 적·의뢰·원정·용병·던전·숲 리셋·차원문·떨어진 금화·임무 일지·코덱스는 캡슐이 맡고, 여기선 캡슐을 만들어 이음 (토스트·금화·목표·튜토리얼·화면 전환·시전 소리·벌칙·조작 잠금)</summary>
```

2. 상수: `QuestExpiredKey` 지움. `PortalFoundKey` 아래에 추가:

```csharp

        /// <summary>하루가 지나 식량을 먹었을 때 토스트 키 ({0} 날짜, {1} 먹은 인분, {2} 남은 인분)</summary>
        const string MealKey = "field.meal";

        /// <summary>식량이 모자라 굶었을 때 토스트 키 ({0} 날짜, {1} 먹은 인분, {2} 인원)</summary>
        const string StarveKey = "field.starve";
```

3. 필드: `_journal` 아래에 추가:

```csharp

        /// <summary>원정 캡슐 (식량, 하루마다 먹음)</summary>
        ExpeditionService _expedition;
```

4. `OnSceneReady`: `_quest.Expired += OnQuestExpired;` 줄 지움, `_journal = new JournalService(run.Journal);` 아래에 `_expedition = new ExpeditionService(run.Expedition);` 추가. region summary `캡슐(의뢰·임무 일지·…` → `캡슐(의뢰·임무 일지·원정·…`
5. `Reveal`: `_view.Clock.Ticked += _quest.Tick;` → `_view.Clock.DayPassed += OnDayPassed;`, region summary `시계 → 의뢰 기한` → `시계 하루 → 식량`
6. `Exit`: `if (_quest != null) _view.Clock.Ticked -= _quest.Tick;` → `_view.Clock.DayPassed -= OnDayPassed;`
7. `Unwire`: `_quest` 블록을 한 줄로 (`_quest.Expired` 해제는 없어짐): `if (_quest != null) _quest.Cleared -= OnQuestCleared;`
8. `OnQuestCleared` summary: `목표를 '숲 입구로 돌아가기'로` → `목표를 '정문으로 돌아가기'로`
9. `UpdateObjective` region 교체:

```csharp
        #region UpdateObjective - 받은 의뢰가 없으면 없음, 목표를 안 끝냈으면 그 의뢰의 소탕 목표, 끝냈으면 돌아가기. 임무 일지 캡슐에 넣고, 바뀌었으면 (notify면) 알림. 바뀌었으면 true
        /// <param name="notify">바뀌면 "임무 일지 갱신" 토스트를 띄울지</param>
        bool UpdateObjective(bool notify)
        {
            // 정한 목표
            ObjectiveSO next = !_quest.HasQuest ? null : _quest.IsCleared ? _view.ReturnObjective : _quest.Current.Objective;
            if (!_journal.Set(next)) return false;
            if (notify) NotifyObjective();
            return true;
        }
        #endregion
```

10. `OnQuestExpired` region 지움, 그 자리에 추가:

```csharp
        #region OnDayPassed - 숲에서 하루가 지남 (시계 알림): 원정 캡슐이 마법사 + 살아 있는 용병만큼 먹음. 다 먹었으면 남은 식량, 모자라면 굶었다 토스트 (굶주림 벌칙은 아직 없음). 죽어서 가는 중엔 안 먹음
        /// <param name="day">새 날짜</param>
        void OnDayPassed(int day)
        {
            if (_dying || _view == null) return;
            // 먹을 인원
            int people = 1 + _party.MemberCount;
            // 먹은 인분
            int eaten = _expedition.Eat(people);
            if (eaten < people) UIManager.Instance.ShowToast(Table, StarveKey, day, eaten, people);
            else UIManager.Instance.ShowToast(Table, MealKey, day, eaten, _expedition.Rations);
        }
        #endregion
```

---

### `Assets/Scripts/Flow/FieldState.Debug.cs`

**추가/변경 내용:**

1. 클래스 summary `(금화·무적·소탕 끝냄·…` → `(금화·무적·식량·소탕 끝냄·…`
2. `DebugInvincible` region 아래에 추가:

```csharp

        #region DebugRations - 원정 식량 (인분, 원정 캡슐. 0 이상. 하루가 지날 때 먹는 식량)
        [DebugControl("숲", "식량 (인분)")]
        int DebugRations
        {
            get => _expedition.Rations;
            set => _expedition.DebugSetRations(value);
        }
        #endregion
```

3. `DebugDeadlineStatus` region 교체:

```csharp
        #region DebugDeadlineStatus - 의뢰 기한까지 남은 판 시간 (의뢰 캡슐 기한 - 판 시각. 받은 의뢰·기한이 없으면 -, 지났으면 기간 지남)
        [DebugControl("의뢰", "의뢰 마감까지")]
        string DebugDeadlineStatus
        {
            get
            {
                if (!_quest.HasQuest || _quest.Deadline <= 0f) return "-";
                // 남은 판 시간 (초)
                float left = _quest.Deadline - Game.Run.Clock.PlaySeconds;
                return left > 0f ? string.Format(CultureInfo.InvariantCulture, "{0:F0}초", left) : "기간 지남 (보고하면 실패)";
            }
        }
        #endregion
```

4. `DebugExpireSoon` region 교체:

```csharp
        #region DebugExpireSoon - 의뢰 캡슐에 기한 = 지금 판 시각 + 5초 (지나도 숲에선 아무 일 없음, 보고하면 실패)
        [DebugControl("의뢰", "기간 5초 남기기")]
        string DebugExpireSoon()
        {
            if (DebugBusy) return "지금은 안 됨";
            return _quest.DebugSetDeadline(Game.Run.Clock.PlaySeconds + DebugDeadlineLead) ? "의뢰 기한을 5초 뒤로 (지나면 임무 일지 '기간 지남')" : "받은 의뢰 없음";
        }
        #endregion
```

---

## Prefab 변경

### `Assets/Prefabs/UI/QuestCard.prefab` (새로)

루트 `QuestCard`: Image (카드 바탕, `RecruitRow.prefab`과 같은 색), VerticalLayoutGroup (padding 10, spacing 4, Control Child Size 가로·세로 켬, Child Force Expand 가로만), LayoutElement (preferred width 600), QuestCardView. 자식:

1. `Header`: HorizontalLayoutGroup (spacing 8, Control Child Size 켬)
   - `Title`: `LocalizedText.prefab` (크기 22, 왼쪽 정렬, LayoutElement flexible width 1)
   - `Button`: `Button.prefab` (LayoutElement preferred width 140, height 40), 자식 글자 = `_buttonLabel` (Hub/`hub.board.take`)
2. `Description`: `LocalizedText.prefab` (크기 18, 줄바꿈, 왼쪽 위)
3. `Info`: `LocalizedText.prefab` (크기 16, 회색, Hub/`hub.board.info`)
4. `Status`: `LocalizedText.prefab` (크기 16, Hub/`hub.board.left`, 꺼 둠)

QuestCardView: `_title` → Header/Title, `_description` → Description, `_info` → Info, `_status` → Status, `_button` → Header/Button, `_buttonLabel` → Header/Button 글자

---

## 데이터 변경 (SO 에셋)

### 목표 (`Assets/Data/Objectives/`, 새로 2개)

| 에셋 | `_id` | `_title` | `_description` |
|---|---|---|---|
| `QuestHunt.asset` | quest_hunt | Objective/`objective.quest_hunt.title` | Objective/`objective.quest_hunt.desc` |
| `Report.asset` | report | Objective/`objective.report.title` | Objective/`objective.report.desc` |

### 의뢰 (`Assets/Data/Quests/`)

`Forest01.asset`: `_objective` = `ForestClear.asset`, `_rewardGold` 60, `_magicReward` 끔 (나머지 그대로)

새로 5개 (전부 임시. `_objective` = `QuestHunt.asset`):

| 에셋 | `_id` | 이름·설명 키 (Quest 테이블) | `_days` | `_periodDays` | `_target` | `_rewardGold` | `_magicReward` |
|---|---|---|---|---|---|---|---|
| `ForestBoar.asset` | forest_boar | `quest.forest_boar.title`·`.desc` | 2 | 4 | `Boar.asset` | 50 | 끔 |
| `ForestWolf.asset` | forest_wolf | `quest.forest_wolf.title`·`.desc` | 3 | 5 | `Wolf.asset` | 70 | 끔 |
| `ForestSpider.asset` | forest_spider | `quest.forest_spider.title`·`.desc` | 4 | 6 | `Spider.asset` | 90 | 켬 |
| `ForestBear.asset` | forest_bear | `quest.forest_bear.title`·`.desc` | 4 | 6 | `Bear.asset` | 100 | 켬 |
| `ForestMutant.asset` | forest_mutant | `quest.forest_mutant.title`·`.desc` | 5 | 7 | `Mutant.asset` | 120 | 켬 |

### 룬·다중 룬 마법 연구 글

- 룬 7개 (`Assets/Data/Runes/`: Fire·Condense·Line·Block·Water·Spread·Wall): `_research` = Rune/`rune.{id}.research`
- 다중 룬 마법 4개 (`Assets/Data/Spells/`: FlameShot·Fireball·WaterShot·Shield): `_research` = Spell/`spell.{id}.research`
- FlameFan·FlameWall·FireballScroll·FlameShotScroll·ShieldScroll은 비워 둠 (보상 연구로 안 나옴)

---

## 씬 변경

### `Assets/Scenes/Outpost.unity`

1. `Interiors/RoomInterior/Bed`: Add Component → `InteractPointView` (`_id` = `bed`, `_label` = Hub/`hub.bed`). BoxCollider는 이미 있음
2. `Canvas/Hud/DateText`: `Canvas/Hud/MoneyText`를 복제해 이름 바꿈, 키 Hub/`hub.date`, MoneyText 바로 아래 줄 (같은 앵커, y만 한 줄 내림)
3. `Canvas/Sleep` 새로 (Canvas 마지막 자식 = 맨 위): RectTransform 전체 늘림, Image 검정 (0, 0, 0, 1, Raycast Target 켬), CanvasGroup (alpha 0, Interactable 끔, Blocks Raycasts 끔), `SleepSequence` (`_group` = 이 CanvasGroup, `_texts` = Texts의 CanvasGroup, 0.6 / 0.3 / 2)
   - `Sleep/Texts`: RectTransform 가운데 (700 × 260), CanvasGroup (alpha 0), VerticalLayoutGroup (가운데 정렬, spacing 10, Control Child Size 켬)
   - `Texts/Day`: `LocalizedText.prefab`, Hub/`hub.sleep.day`, 크기 44, 흰색, 가운데
   - `Texts/Week`: Hub/`hub.sleep.week`, 크기 26, 회색 (0.7, 0.7, 0.68)
   - `Texts/NewWeek`: Hub/`hub.sleep.new_week`, 크기 22, 흰색, 꺼 둠
   - `Texts/RentEnded`: Hub/`hub.sleep.rent_ended`, 크기 22, 흰색, 꺼 둠
4. 코덱스 `Interiors/RoomInterior/Codex`:
   - `SeatedBar/Tabs/ResearchTab`: `PracticeTab`을 복제해 그 뒤에, 글자 키 Codex/`codex.tab.research`, TooltipHandler 제목·본문 Codex/`codex.tab.research`·`codex.tab.research.tip`
   - `OpenBook/RightHalf/RightPage/ResearchPage` 새로 (`PracticePage`와 같은 RectTransform, 꺼 둠). 자식 (위에서부터):
     - `Title`: `LocalizedText.prefab` (`PracticePage/Title`과 같은 모양), Codex/`codex.research.name`
     - `Part`: `LocalizedText.prefab` (크기 18, 회색), Codex/`codex.research.part`
     - `Body`: `LocalizedText.prefab` (크기 20, 줄바꿈, 왼쪽 위, 장 가운데를 채움), Codex/`codex.research.body`
     - `Status`: `LocalizedText.prefab` (크기 18), Codex/`codex.research.ready`
     - `TraceButton`: `Button.prefab` (장 아래 가운데), 글자 Codex/`codex.research.trace`
5. `HubView` (Hub 오브젝트): `_dateText` → Canvas/Hud/DateText, `_reportObjective` → `Report.asset`, `_sleep` → Canvas/Sleep, `_sleepDay` → Sleep/Texts/Day, `_sleepWeek` → Sleep/Texts/Week, `_sleepNewWeek` → Sleep/Texts/NewWeek, `_sleepRentEnded` → Sleep/Texts/RentEnded (`_forestObjective`는 코드에서 지워져 사라짐)
6. `CodexView` (Codex): `_researchTab` → ResearchTab, `_researchPage` → ResearchPage, `_researchTitle`·`_researchPart`·`_researchBody`·`_researchStatus` → ResearchPage의 Title·Part·Body·Status, `_researchTrace` → TraceButton
7. 저장 → 다시 열어 HubView 새 칸 7개, CodexView 새 칸 7개, Bed 지점 id·이름 키, Sleep 연결 확인. 콘솔 에러 0

### `Assets/Scenes/Forest.unity`

1. 바꿀 것 없음 (`FieldView._clearObjective`는 코드에서 지워져 사라짐). 저장만 다시 해서 사라진 칸 정리

### `Assets/Scenes/Boot.unity`

1. `UICanvas/QuestBoard` (WindowFrame 인스턴스) `Panel` 안: 옛 `QuestBoardView` 칸이 가리키던 의뢰 이름·설명·기간 글자와 받기 버튼 오브젝트 지움 → 창 제목 아래에 위에서부터 `HeldLabel` (`LocalizedText.prefab`, Hub/`hub.board.held`), `HeldList` (빈 RectTransform + VerticalLayoutGroup spacing 8·Control Child Size 켬 + ContentSizeFitter 세로 Preferred), `BoardLabel` (Hub/`hub.board.week`), `List` (HeldList와 같게). Panel에 VerticalLayoutGroup이 없으면 `Content` 빈 오브젝트를 만들어 그 아래에 쌓음. 카드 4장(받은 의뢰 1 + 이번 주 최대 3)이 들어가게 창 높이를 늘림
2. `QuestBoardView`: `_heldLabel` → HeldLabel, `_heldList` → HeldList, `_boardLabel` → BoardLabel, `_list` → List, `_cardPrefab` → `QuestCard.prefab`, `_closeButton`은 그대로
3. `Managers/DataManager` `_quests`: Forest01, ForestBoar, ForestWolf, ForestSpider, ForestBear, ForestMutant (Forest01이 첫 칸)
4. 저장 → 다시 열어 QuestBoardView 칸·DataManager 의뢰 6개 확인

---

## 다국어 변경

1. 시트 `Hub`·`Codex`·`Quest`·`Objective`·`Field`·`Menu`·`Spell`·`Rune` 탭에서 고침 (ko·en만. 글은 전부 임시)

**`Hub`**

| Key | Comment | ko | en |
|---|---|---|---|
| `hub.date` (새) | 기지 HUD 날짜. {0} 날짜, {1} 주 | {0}일째 · {1}주째 | Day {0} · Week {1} |
| `hub.bed` (새) | 여관 방 침대 이름 (지점·말한 사람) | 침대 | Bed |
| `hub.bed.line` (새) | 침대: 잘지 물음. {0} 방값 남은 날 | 잘까? 자고 나면 다음 날 아침이다. (방값 남은 날 {0}일) | Go to sleep? You'll wake up the next morning. (Room paid for {0} more days) |
| `hub.bed.locked` (새) | 침대: 방값 기간이 끝나 못 잠 | 방값 기간이 끝났다. 여관 주인에게 다시 내야 여기서 잘 수 있다 | Your room's paid time is up. Pay the innkeeper again to sleep here. |
| `hub.choice.sleep` (새) | 침대 선택지: 자기 | 자기 | Sleep |
| `hub.choice.rent` | 여관 선택지: 방 잡기. {0} 방값, {1} 날 수 | 방 잡기 (금화 {0} · {1}일) | Get a room ({0} gold · {1} days) |
| `hub.choice.report` (새) | 길드 선택지: 의뢰 보고 | 의뢰 보고 | Report on the quest |
| `hub.clerk.greet` | 길드 접수원 대사 (임시) | 길드에 온 걸 환영해. 용병이 필요하면 말해. 의뢰는 저 게시판에 붙어 있고, 마쳤으면 나한테 보고해 | Welcome to the guild. Tell me if you need mercenaries. Quests are on that board, and report to me when you're done. |
| `hub.clerk.report_success` (새) | 접수원: 보고 성공. {0} 의뢰 이름, {1} 금화, {2} 연구 이름 | {0}, 수고했어. 보상이야: 금화 {1}, {2}. 연구는 방 책상에서 공부하면 돼 | {0}: nice work. Here's your reward: {1} gold and {2}. Study the research at the desk in your room. |
| `hub.clerk.report_gold` (새) | 접수원: 보고 성공, 줄 연구 없음. {0} 의뢰 이름, {1} 금화 | {0}, 수고했어. 보상이야: 금화 {1} | {0}: nice work. Here's your reward: {1} gold. |
| `hub.clerk.report_wip` (새) | 접수원: 아직 소탕 중. {0} 남은 기간 일 | 아직 소탕이 안 끝났네. 기간은 {0}일 남았어 | The job isn't done yet. You have {0} days left. |
| `hub.clerk.report_failed` (새) | 접수원: 기간이 지나 실패. {0} 의뢰 이름 | {0}, 기간이 지났네. 이번 의뢰는 실패야 | {0}: the deadline has passed. This quest is a failure. |
| `hub.quest_switched` (새) | 토스트: 게시판에서 의뢰를 바꿈. {0} 새 의뢰 이름 | 의뢰를 바꿨어: {0} | Quest changed: {0} |
| `hub.guard.welcome_week` (새) | 경비병 자막: 숲에 있는 동안 주가 바뀜 (임시) | 무사히 돌아왔군. 그사이 역마차가 새 사람들을 태우고 왔어 | Glad you made it back. The stagecoach brought new people while you were out. |
| `hub.sleep.day` (새) | 잠 깬 화면 날짜. {0} 날짜 | {0}일째 아침 | Morning, Day {0} |
| `hub.sleep.week` (새) | 잠 깬 화면 주. {0} 주 | {0}주째 | Week {0} |
| `hub.sleep.new_week` (새) | 잠 깬 화면: 새 주 (역마차 도착, 임시) | 역마차가 새 용병과 의뢰를 싣고 왔다 | The stagecoach brought new mercenaries and quests |
| `hub.sleep.rent_ended` (새) | 잠 깬 화면: 방값 기간 끝 | 방값 기간이 끝났다. 여관 주인에게 다시 내야 한다 | Your room's paid time is up. Pay the innkeeper again. |
| `hub.board.held` (새) | 게시판 받은 의뢰 칸 제목 | 받은 의뢰 | Your quest |
| `hub.board.held_none` (새) | 게시판 받은 의뢰 칸: 없음 | 받은 의뢰 없음 | No quest taken |
| `hub.board.week` (새) | 게시판 이번 주 의뢰 칸 제목 | 이번 주 의뢰 | This week's quests |
| `hub.board.week_none` (새) | 게시판 이번 주 의뢰 칸: 더 없음 | 이번 주에 붙은 의뢰가 더 없다 | No more quests posted this week |
| `hub.board.info` (새) | 의뢰 카드 줄. {0} 원정 일, {1} 마감날, {2} 금화, {3} 보상 연구 종류 | 원정 {0}일 · 마감 {1}일째 · 보상: 금화 {2} · {3} | {0}-day trip · Due Day {1} · Reward: {2} gold · {3} |
| `hub.board.reward_rune` (새) | 보상 연구 종류: 룬 주문 | 룬 주문 연구 1개 | 1 rune spell research |
| `hub.board.reward_magic` (새) | 보상 연구 종류: 다중 룬 마법 | 다중 룬 마법 연구 1개 | 1 multi-rune magic research |
| `hub.board.switch` (새) | 게시판 버튼: 받은 의뢰를 이 의뢰로 바꿈 | 바꾸기 | Switch |
| `hub.board.report_first` (새) | 게시판 버튼: 받은 의뢰를 끝냈거나 기간이 지나 못 바꿈 | 보고 먼저 | Report first |
| `hub.board.left` (새) | 받은 의뢰 상태: 남은 기간. {0} 일 | 남은 기간 {0}일 | {0} days left |
| `hub.board.cleared` (새) | 받은 의뢰 상태: 소탕 끝냄 | 소탕 끝냄 · 접수원에게 보고 | Job done · Report to the clerk |
| `hub.board.late` (새) | 받은 의뢰 상태: 기간 지남 | 기간 지남 · 접수원에게 보고 | Past the deadline · Report to the clerk |

**`Codex`**

| Key | Comment | ko | en |
|---|---|---|---|
| `codex.tab.research` (새) | 코덱스 탭 (툴팁 제목도) | 연구 | Research |
| `codex.tab.research.tip` (새) | 코덱스 탭 툴팁 | 가진 연구를 읽고 공부한다. 하루에 한 부분을 따라 그려 익힐 수 있다. | Read and study the research you have. You can trace and learn one part a day. |
| `codex.research.name` (새) | 연구 이름. {0} 마법 이름 또는 룬 이름 | {0} 연구 | {0} Research |
| `codex.research.item` (새) | 연구 목록 항목. {0} 연구 이름, {1} 인정, {2} 횟수 | {0} · {1}/{2} | {0} · {1}/{2} |
| `codex.research.part` (새) | 연구 읽기 장: 몇 번째 부분. {0} 번째, {1} 횟수 | {0}번째 부분 · {1}개 중 | Part {0} of {1} |
| `codex.research.body` (새) | 연구 읽기 장: 부분 글. {0} 글. 번역 안 함: 모든 언어 칸에 같은 값 | {0} | {0} |
| `codex.research.ready` (새) | 연구 상태 줄: 따라 그리기 안내 | 다 읽었으면 따라 그리기를 통과해야 이 부분이 인정된다 | When you've read it, pass the tracing to learn this part. |
| `codex.research.no_study` (새) | 연구 상태 줄: 오늘은 이미 공부함 | 오늘은 공부를 마쳤다. 하루가 지나면 다시 할 수 있다 | You've finished studying for today. You can study again once a day has passed. |
| `codex.research.need_runes` (새) | 연구 상태 줄: 룬이 모자라 읽기만. {0} 모자란 룬 목록 | {0} 룬을 알아야 배울 수 있다. 지금은 읽기만 할 수 있다 | You need to know the {0} rune to learn this. For now you can only read it. |
| `codex.research.passed` (새) | 연구 상태 줄: 한 부분을 익힘. {0} 인정, {1} 횟수 | {0}번째 부분을 익혔다 ({0}/{1}). 다음 공부는 하루가 지난 뒤에 | Learned part {0} ({0}/{1}). Study again once a day has passed. |
| `codex.research.trace` (새) | 연구 버튼: 따라 그리기 | 따라 그리기 | Trace |
| `codex.research.trace_title` (새) | 따라 그리기 칸 제목. {0} 연구 이름 | {0} · 따라 그리기 | {0} · Tracing |
| `codex.research.empty` (새) | 연구 탭에 가진 연구가 없을 때 | 가진 연구가 없다. 의뢰를 끝내고 길드 접수원에게 보고하면 받는다 | You have no research. Finish a quest and report to the guild clerk to get some. |
| `codex.toast.learned` (새) | 토스트: 연구를 다 배움. {0} 연구 이름 | 연구를 다 배웠다: {0}. 코덱스에 들어갔다 | Research complete: {0}. Added to your codex. |

**`Quest`** (전부 임시)

| Key | Comment | ko | en |
|---|---|---|---|
| `quest.forest_boar.title` (새) | 의뢰 이름 (임시) | 멧돼지 소탕 (임시) | Boar Hunt (temp) |
| `quest.forest_boar.desc` (새) | 의뢰 설명 (임시) | 1지역 멧돼지 무리가 길을 망가뜨리고 있어. 모두 쓰러뜨려 줘. | Boars in Region 1 are wrecking the road. Take them all down. |
| `quest.forest_wolf.title` (새) | 의뢰 이름 (임시) | 늑대 소탕 (임시) | Wolf Hunt (temp) |
| `quest.forest_wolf.desc` (새) | 의뢰 설명 (임시) | 숲의 늑대 무리를 모두 쓰러뜨려 줘. 1지역과 3지역에 있어. | Take down every wolf pack in the forest. They're in Regions 1 and 3. |
| `quest.forest_spider.title` (새) | 의뢰 이름 (임시) | 거미 소탕 (임시) | Spider Hunt (temp) |
| `quest.forest_spider.desc` (새) | 의뢰 설명 (임시) | 2지역의 거미를 모두 쓰러뜨려 줘. | Take down every spider in Region 2. |
| `quest.forest_bear.title` (새) | 의뢰 이름 (임시) | 곰 소탕 (임시) | Bear Hunt (temp) |
| `quest.forest_bear.desc` (새) | 의뢰 설명 (임시) | 2지역의 곰이 사람을 덮쳤어. 모두 쓰러뜨려 줘. | Bears in Region 2 have attacked people. Take them all down. |
| `quest.forest_mutant.title` (새) | 의뢰 이름 (임시) | 변이체 소탕 (임시) | Mutant Hunt (temp) |
| `quest.forest_mutant.desc` (새) | 의뢰 설명 (임시) | 3지역 차원문 근처의 변이체를 모두 쓰러뜨려 줘. | Take down every mutant near the portals in Region 3. |

**`Objective`**

| Key | Comment | ko | en |
|---|---|---|---|
| `objective.quest_hunt.title` (새) | 첫 의뢰가 아닌 의뢰의 소탕 목표 이름 | 의뢰 대상 소탕 | Hunt the Quest Targets |
| `objective.quest_hunt.desc` (새) | 목표 설명 (임시) | 게시판에서 받은 의뢰의 대상을 숲에서 모두 쓰러뜨린다. 무엇을 쓰러뜨릴지는 임무 일지의 의뢰 줄에 있다. | Defeat every target of the quest you took from the board. The quest line in your journal shows what to hunt. |
| `objective.report.title` (새) | 보고 목표 이름 | 길드 접수원에게 보고 | Report to the Guild Clerk |
| `objective.report.desc` (새) | 보고 목표 설명 (임시) | 숲에서 돌아왔으면 길드 접수원에게 의뢰 결과를 보고하자. 끝냈으면 보상을 받고, 기간이 지났으면 실패를 듣는다. | Back from the forest? Report the quest result to the guild clerk. A finished quest pays a reward; a late one fails. |
| `objective.forest_return.desc` | 목표 설명 | 의뢰 대상을 모두 쓰러뜨렸다. 정문에서 F로 돌아가 길드 접수원에게 보고하자. | All the targets are down. Return at the gate with F and report to the guild clerk. |

**`Field`**

| Key | Comment | ko | en |
|---|---|---|---|
| `field.meal` (새) | 토스트: 숲에서 하루가 지나 식량을 먹음. {0} 날짜, {1} 먹은 인분, {2} 남은 인분 | {0}일째: 식량 {1}인분을 먹었다 (남은 식량 {2}인분) | Day {0}: ate {1} rations ({2} left) |
| `field.starve` (새) | 토스트: 식량이 모자라 굶음. {0} 날짜, {1} 먹은 인분, {2} 인원 | {0}일째: 식량이 모자라 굶었다 ({1}/{2}인분) | Day {0}: not enough food, the party went hungry ({1}/{2} rations) |

**`Menu`**

| Key | Comment | ko | en |
|---|---|---|---|
| `menu.journal.quest_late` (새) | 임무 일지 의뢰 줄, 기간이 지남. {0} 의뢰 이름 | 의뢰: {0} (기간 지남 · 접수원에게 보고) | Quest: {0} (past the deadline · report to the clerk) |

**`Rune`** (연구 글, 임시. 부분마다 한두 문장)

| Key | Comment | ko | en |
|---|---|---|---|
| `rune.fire.research` (새) | 연구 글: 불 (임시) | 불 룬은 마나를 화염으로 바꾼다. 꼭짓점이 위로 가게 세모를 그리고 세 변을 빈틈없이 닫는다. 혼자 그리면 작은 불덩이가 생겨 던질 수 있다. 다른 룬과 한 그림으로 그리면 그 룬이 화염을 다룬다. | The fire rune turns mana into flame. Draw a triangle with its point up and close all three sides. Drawn alone, it makes a small fireball you can throw. Drawn as one picture with other runes, they shape the flame. |
| `rune.condense.research` (새) | 연구 글: 응축 (임시) | 응축 룬은 마나에 압력을 가한다. 원을 한 번에 끊지 않고 그려 시작과 끝을 맞춘다. 혼자서는 아무 일도 일어나지 않는다. 다른 룬을 원 안에 두면 그 힘이 한 점에 모인다. | The condense rune puts pressure on mana. Draw one unbroken circle so that its start meets its end. Alone, it does nothing at all. Place another rune inside the circle and its power gathers into a single point. |
| `rune.line.research` (새) | 연구 글: 직선 (임시) | 직선 룬은 마나를 한 방향으로 날린다. 위에서 아래로 곧게 한 획을 긋는다. 혼자서는 날릴 것이 없어 효과가 없다. 무언가를 만드는 룬과 이으면 그것을 앞으로 쏘아 보낸다. | The line rune sends mana in one direction. Draw a single straight stroke from top to bottom. Alone, there is nothing to send, so it does nothing. Joined to a rune that creates something, it shoots that thing forward. |
| `rune.block.research` (새) | 연구 글: 차단 (임시) | 차단 룬은 마나의 흐름을 막아 작동을 멈춰 둔다. 세 획을 이어 Z를 그린다. 혼자서는 멈춰 둘 것이 없다. 주문과 한 그림으로 그리면 그 주문을 두루마리에 담아 둘 수 있다. | The block rune stops the flow of mana and holds a working still. Draw a Z in three connected strokes. Alone, there is nothing to hold. Drawn as one picture with a spell, it lets you keep that spell on a scroll. |
| `rune.water.research` (새) | 연구 글: 물 (시험용) | (시험용) 물 룬은 마나를 물로 바꾼다. 물결을 끊지 않고 한 번에 이어 그려야 물이 한 덩이로 모인다. 물은 불보다 무겁고 느리다. 맞은 상대를 밀쳐 내니 거리를 벌릴 때 쓴다. | (Test) The water rune turns mana into water. Draw the wave in one unbroken line so the water gathers into a single mass. Water is heavier and slower than fire. It pushes back whatever it hits, so use it to make distance. |
| `rune.spread.research` (새) | 연구 글: 확산 (시험용) | (시험용) 확산 룬은 마나를 여러 갈래로 퍼뜨린다. 아래 꼭짓점에서 만나는 V를 그린다. 혼자서는 퍼뜨릴 것이 없다. 불과 한 그림으로 그리면 화염이 부채꼴로 갈라진다. | (Test) The spread rune splits mana into several paths. Draw a V whose two lines meet at the bottom. Alone, there is nothing to spread. Drawn as one picture with fire, the flame fans out. |
| `rune.wall.research` (새) | 연구 글: 벽 (시험용) | (시험용) 벽 룬은 마나를 옆으로 길게 세운다. 왼쪽에서 오른쪽으로 곧게 한 획을 긋는다. 혼자서는 세울 것이 없다. 불과 한 그림으로 그리면 조준한 곳에 불벽이 선다. | (Test) The wall rune raises mana in a long line to the side. Draw a single straight stroke from left to right. Alone, there is nothing to raise. Drawn as one picture with fire, a wall of flame rises where you aim. |

**`Spell`** (연구 글, 임시)

| Key | Comment | ko | en |
|---|---|---|---|
| `spell.flame_shot.research` (새) | 연구 글: 화염 투사 (임시) | 화염 투사는 불과 직선 두 룬으로 이룬다. 세모를 그리고 꼭짓점에서 아래로 곧게 선을 내려 화살표를 만든다. 불 룬이 화염을 만들고 직선 룬이 그것을 앞으로 보낸다. 두 부분이 이어져야 하니 선은 세모의 꼭짓점에서 시작한다. 날아간 화염은 처음 맞은 상대에게 부딪혀 터진다. 마법사가 가장 먼저 익히는 공격 주문이다. | Flame Shot is made of two runes, fire and line. Draw a triangle, then run a straight line down from its point to make an arrow. The fire rune makes the flame and the line rune sends it forward. The two parts must connect, so start the line at the triangle's point. The flame flies off and bursts on the first thing it hits. It is the first attack spell most mages learn. |
| `spell.fireball.research` (새) | 연구 글: 화염구 (임시) | 화염구는 세 룬을 한 그림에 겹쳐 그린다. 먼저 불 룬으로 마나를 화염으로 바꾼다. 바뀐 화염은 금방 흩어진다. 응축 룬의 원으로 둘러싸 한 점에 눌러 담는다. 응축한 화염에 직선 룬을 그어 날아갈 방향을 준다. 선이 원을 뚫고 나가야 한다. 세 부분이 한 그림으로 이어지면 화염구가 날아가 맞은 자리에서 터진다. 터진 불은 둘레의 적까지 태운다. | Fireball layers three runes into one drawing. First, the fire rune turns mana into flame. Fresh flame scatters quickly. Wrap it in the condense rune's circle to press it into a single point. Draw the line rune through the condensed flame to give it a direction. The line must break out of the circle. When the three parts join into one drawing, the fireball flies and bursts where it lands. The blast burns the enemies around it too. |
| `spell.water_shot.research` (새) | 연구 글: 물 투사 (시험용) | (시험용) 물 투사는 물과 직선 두 룬으로 이룬다. 물 룬이 물 덩이를 만들고 직선 룬이 그것을 앞으로 보낸다. 두 부분이 한 그림으로 이어져야 물이 흩어지지 않는다. 물은 불보다 느리지만 무겁다. 맞은 상대는 뒤로 밀려난다. 다가오는 적을 떼어 낼 때 쓴다. | (Test) Water Shot is made of two runes, water and line. The water rune forms a mass of water and the line rune sends it forward. The two parts must join into one drawing or the water scatters. Water is slower than fire but heavier. Whatever it hits is pushed back. Use it to keep approaching enemies away. |
| `spell.shield.research` (새) | 연구 글: 방호막 (시험용) | (시험용) 방호막은 응축과 벽 두 룬으로 이룬다. 원을 가로지르는 막대를 그린다. 응축 룬이 마나를 눌러 담고 벽 룬이 그것을 몸 앞에 세운다. 원과 막대가 한 그림으로 이어져야 막이 선다. 막이 서 있는 동안 받는 피해가 줄어든다. 한 번 펼치면 다시 펼칠 때까지 잠깐 기다려야 한다. | (Test) Shield is made of two runes, condense and wall. Draw a bar across a circle. The condense rune presses mana together and the wall rune raises it in front of you. The circle and the bar must join into one drawing for the barrier to stand. While it stands, you take less damage. Once raised, it needs a moment before you can raise it again. |

2. CSV: Hub·Codex·Quest·Objective·Field·Menu·Rune·Spell → `Assets/Localization/CSV/` 덮어씀 → `Tools > PaulowniaSky > Localization Kit > Import Tables from CSV` → `Check Missing Translations`·`Check Missing Glyphs`
3. 안 쓰게 되는 키 (지우지 않고 둠, CSV에서 빼도 테이블엔 남음): `hub.quest_done`, `hub.board.days`, `hub.board.taken`, `hub.board.done`, `field.quest_expired`, `codex.toast.registered`

---

## 주의사항

정한 것 (사용자, 2026-12-03):
- 날짜는 기지 안팎으로 이어서 흐름: 숲 10분 = 하루, 기지는 여관 방 침대에서 잘 때만 하루, 7일 = 1주. 한 주에 의뢰 여러 개
- 주가 바뀌면 새 영입 후보 + 게시판 새 의뢰. 숲에 있는 동안 바뀌면 돌아왔을 때 와 있고, 여러 주가 지나도 같음 (한 번)
- 방값은 7일치 선불, 지나면 다시 내야 방에 들어감
- 정산 = 길드 접수원에게 보고, 끝냈으면 금화 + '{주문 이름} 연구'. 기간은 보고한 날 기준
- 기간이 지난 뒤 보고하면 끝냈어도 실패: 보고 때 접수원에게 실패를 듣고 의뢰는 사라짐 (숲에서 바로 뜨던 실패 알림은 없앰)
- 게시판: 받은 의뢰가 기간 안이면 다른 의뢰의 받기로 바로 바꿈 (실패해도 벌칙이 없어서)
- 연구 공부: 연구 글을 문장 끝에서 공부 횟수만큼 비슷한 길이로 나눠 한 번에 한 부분, 읽고 따라 그리기(판정 통과)까지 해야 인정. 하루에 한 번이고 하루가 지나면 다시 (결정 111, 처음엔 정문 귀환마다 한 번). 의뢰를 나가서도 공부함. 횟수는 룬 수가 많을수록 늘어나고, 처음 임시 횟수의 2배. 다중 룬 마법은 그 룬을 다 알아야 (모르면 읽기만). 다 배우면 코덱스에 바로
- 마법은 무조건 공부해야 배움: 연구에서 본 마법도, 연구를 가진 적 없는 마법도 그려서는 등록 안 됨. 룬 주문도 같음 (결정 112)
- 의뢰 마감날은 게시판에 걸려 있든 받았든 고정. 다시 받아도 원래 마감날에 끝남 (결정 113)
- 이미 다 쓰러뜨린 몬스터의 의뢰는 게시판에 안 나옴 (결정 114)
- 식량은 숲에서 하루마다 인원만큼, 떨어지면 굶음. 경비병이 첫 출발 때만 식량을 보는 건 그대로

구현 임시 (모형으로 보였고, 사용자가 답한 건 위의 '보고하면 실패'와 '게시판 바꾸기' 둘. 나머지는 따로 답이 없어 모형대로 둠. 수치·글은 바꿀 수 있음):
- 공부 횟수 = (룬 수 + 1) × 2 (룬 주문 4번, 2룬 마법 6번, 3룬 마법 8번). 연구 글은 부분마다 한 문장 (주문·룬마다 연구 글 키 따로)
- 연구는 코덱스 넷째 탭 '연구'. 다음 부분 글은 그날 공부를 마쳤어도 읽힘 (인정은 따라 그리기 통과 때만). 따라 그리기에 실패해도 그날 다시 그림
- 보상: 금화는 의뢰마다 (첫 의뢰 60, 새 의뢰 50~120). 연구는 룬 주문 연구(모르는 룬)만, 어려운 의뢰(거미·곰·변이체)는 다중 룬 마법 연구를 먼저 (없으면 룬 주문 연구). 줄 게 없으면 금화만. 다중 룬 마법 연구는 룬을 다 몰라도 줌 (읽기만)
- 게시판: 첫 주는 첫 의뢰 하나, 그 뒤 주마다 2개 (새 의뢰 5종에서 무작위). 첫 의뢰는 첫 출발 전까지 계속 붙음 (방값을 내고 남은 금화 30으로는 긴 의뢰 식량을 못 사서 첫 출발이 막힐 수 있음). 의뢰는 한 번에 하나. 바꾸면 놓은 의뢰는 마감날 그대로 게시판으로 돌아감. 소탕을 끝낸 의뢰는 보고 전엔 바꾸기를 막음 (보상을 날리지 않게)
- 마감날이 지난 의뢰는 게시판에서 내려가고 다시 안 붙음. 첫 의뢰만 첫 출발 전까지 새 마감날로 다시 붙음 (안 그러면 첫 출발을 못 함). 첫 출발 뒤 첫 주에 첫 의뢰가 실패하면 그 주 게시판은 빔 → 다음 주
- 방값 70 (7일치 = 침대에서 7번 잠). 방값 기간이 끝나면 방 문·침대가 막히고 죽으면 정문에서 깸
- 굶주림 벌칙 없음 (토스트만). 죽어서 가는 중에는 하루가 지나도 안 먹음
- 역마차 도착 연출 없음: 정문으로 돌아올 때 경비병 한마디, 잠 깬 화면 한 줄
- 연구 아이템은 죽어도 안 떨굼 (물품 가방 없음)
- 마감날 = 게시판에 붙는 날부터 기간만큼 (기간 3일이면 그날·다음 날·그다음 날). 마감 전 의뢰는 주가 바뀌어도 걸려 있고, 새 주엔 게시판을 3장까지만 채움 (창에 들어가는 수)
- 공부로 안 배운 다중 룬 마법은 그려도 시전 안 됨 (실패). 등록만 막으면 공부할 까닭이 없어서 시전까지 막음 → 새 게임은 룬 주문만 가지고 시작

알려진 구멍 (이번 구현은 그대로 둠):
- 일반 의뢰가 아직 모르는 룬 주문 연구를 무작위로 줌 → 기획은 특수 의뢰에서만, 정해진 룬 주문 (결정 108·109). 특수 의뢰를 만들 때까지 그대로 둠

동작 메모:
- 따라 그리기를 통과하면 1초 동안 판정 글을 보인 뒤 읽기 장으로 감. 그리기 칸은 다음 프레임에 포인터를 시전 전 자리로 되돌리는데, 바로 끄면 못 되돌림 (결정 93)
- 기지에서는 잘 때만 시간이 흐름 → 숲에서 돌아와 자기 전에 보고하면 돌아온 날 기준. 자고 나서 기한이 지나 있으면 보고 때 실패
- 주 갱신은 기지에 들어올 때·잠 깰 때·게시판을 열 때 (디버그로 날짜를 바꾸면 게시판을 열 때 반영). 영입 후보도 이때 뽑혀서 영입 창을 처음 열 때 뽑던 것과 시점만 다름. 죽어서 돌아왔을 때는 새 주 알림이 없음 (날짜 표시로만)
- 숲 시계의 `Ticked`(매 프레임 판 시각) 알림은 받는 곳이 없어져서 없애고 `DayPassed`로 바꿈. 숲 디버그 '날짜'로 여러 날 건너뛰면 하루마다 먹음
- 따라 그리기 동안 코덱스 캡슐은 그 그림의 룬을 익힌 것으로 판정 (안 익힌 룬의 룬 주문 연구도 판정되게). 그동안 그 룬이 든 다른 그림도 판정될 수 있지만, 인정은 그 그림을 생략 없이 그렸을 때만 (`IsTrace`). 탭을 바꾸거나 일어나면 바로 풂
- 따라 그리기는 주문 연습 칸(`PracticePage`, 그리기 칸이 꺼지면 그리기를 끝냄)을 빌려 씀. 판정 소리·'주문 그리기' 튜토리얼은 연습과 같은 `PracticeJudged`. 그려서 등록하던 `TryRegister`는 없앰
- 연구 글이 없는 마법(화염 확산·화염 벽·두루마리 3종)은 보상 연구로 안 나옴. 디버그 판(룬·마법 다 앎)은 보상 연구가 안 나오고 금화만
- 화면 글은 아직 '용병' (모험가 이름 바꾸기는 범위 밖)
- 잠 연출은 실제 시간이고 그동안 Esc를 먹음 (일시정지 메뉴 안 엶). 잠 연출 중 상태를 나가면 알림 없이 멈춤
- 디버그 패널 토글은 켠 채 기억돼 화면마다 다시 켬: '첫 의뢰 받음'을 켜 두면 보고 뒤 다시 들어올 때 첫 의뢰를 또 받음, '여관 방 잡음'을 켜 두면 방값 끝을 확인할 수 없음, '오늘 공부 가능'을 켜 두면 화면마다 오늘 공부가 다시 됨 → 확인 항목에 따라 끔
- `QuestEntry.CompletedIds` → `CompletedCount`, `PartyEntry.CandidatesDrawn` → `CandidatesWeek`, `InnEntry.HasRoom` → `PaidUntilDay` (저장이 아직 없어서 옮길 데이터 없음)
- 기획 노트: 구현 뒤(2026-12-03) 노드 노트의 상태·지금 구현·다름과 결정 기록(106 보고 때 실패, 107 게시판 바꾸기)을 갱신함.

---

## 고친 것 (2026-12-03, 구현 뒤 사용자 답)

| 전 | 지금 | 코드 |
|---|---|---|
| 정문으로 돌아올 때마다 공부 한 번 | 하루에 한 번, 하루가 지나면 다시. 횟수 2배 | `ResearchEntry.StudiedDay`(마지막 공부한 날)를 오늘과 비교. `ResearchService`가 오늘 날짜 함수를 받음 (숲에서도 그대로 씀) |
| 그려 맞히면 다중 룬 마법 등록 | 공부해야만 배움, 안 배운 마법은 그려도 시전 안 됨 | `CodexService.TryRegister`·`Registered` 없앰, `IsStudied`를 판정 비교 그림에 넘김 (`BuildCandidates`의 `studied`) |
| 기한은 첫 출발부터, 다시 받으면 새로 | 마감날은 게시판에 붙을 때 고정 | 새 `QuestPostEntry`(의뢰 + 마감날). 게시판·받은 의뢰가 같은 것을 주고받음. 판 시각 초 대신 날짜로 셈 |
| 다 쓰러뜨린 몬스터 의뢰도 붙음 | 안 붙음, 붙어 있던 것도 내려감 | 숲을 나갈 때 `ForestEnemyService.WipedOut` → `FieldQuestService.SetWiped` → `QuestEntry.Wiped`. 다음에 숲이 리셋될 차례면 비움 |

- 글: 시트·CSV에 `hub.board.info`, `codex.tab.practice.tip`, `codex.tab.research.tip`, `codex.research.no_study`, `codex.research.passed` 고침, `cast.why.unstudied`(취소 이유: 아직 공부로 배우지 않은 마법이다: {0}) 더함. Import도 끝냄 (2026-12-04, `hub.board.reward_none`도 같이)
- 디버그 패널: '기간 지나게'·'기간 5초 남기기' → '마감 지나게', '공부 기회 있음' → '오늘 공부 가능', 새 값 줄 '숲에 안 남은 몬스터' (전초기지)
- 확인 (에디터 없이): 컴파일 에러·경고 0, 그림 인식 테스트 39개 통과 (새 테스트 `UnstudiedSpellIsCanceled` 포함), 의뢰·공부 규칙을 실제 코드로 3000판 × 60일 돌려 어긋남 없음, 연구 글 11개(ko·en)가 4·6·8부분으로 빈 부분 없이 나뉨. 화면은 안 봄

---

## 손에 든 코덱스·지팡이 (2026-12-04, 사용자 답)

정한 것:
- 여관 방이 아니면 왼손에 코덱스, 오른손에 지팡이를 듦 (결정 115)
- 코덱스는 왼손에서 펼쳐져 화면에 보임. 화면을 다 가리지 않고, 화면 위 창이 아니라 손에 든 물건 (데드스페이스 같은 다이제틱 UI, 결정 116)
- 의뢰를 나가서는 코덱스를 꺼내 공부함 (결정 117). 고른 모형: C로 '연구' 탭을 펼침, 시간은 계속 흐름, 따라 그리기 → F 꾹

구현 임시:
- 여관 방에서는 두 손이 비고 코덱스는 책상 위. 전초기지 광장·여관 1층·길드에서도 C로 펼침
- 펼친 동안 걷기는 되고 시점·상호작용·새 시전은 막힘. 그리는 중엔 걷기도 막힘. 시전·조준·갈무리 중엔 C가 안 먹음
- 싸우는 중에도 펼칠 수 있고 맞아도 안 덮임. 죽으면 바로 덮임
- 가진 연구가 있으면 '연구' 탭, 없으면 '룬 주문' 탭부터. C·Esc·닫기로 덮음 (그리는 중엔 그리기 취소)
- 지팡이는 들고만 있음 (시전과 이어지는 것 없음). 손·지팡이·책 두께는 회색 도형 (임시)

| 어디 | 무엇 |
|---|---|
| `Player/HandsController.cs` (새) | 두 손 캡슐 (`Player.prefab`의 `Head/Hands`). C 입력, 왼손을 올리고 내림, 커서·시점·상호작용 잠금, `ReadingChanged`·`PracticeJudged`로 알림. 켜고 끄기·손 비우기(`SetHeld`)는 상태가 함 |
| `Player.prefab` | `Head/Hands/Held` 아래 왼손(코덱스)·펼친 자리·오른손(지팡이). 카메라 자리를 기준으로 0.7배로 줄임 (몸통 반지름 안에 들어와 벽에 안 묻힘, 화면 모습은 같음) |
| `CodexController` | `Unfold`(표지를 안 누르고 바로 펼침). 목록 항목의 키보드 선택 이동을 끔 (WASD로 걸을 때 안 바뀌게) |
| `FieldCastController` | `Blocked` (새 시전만 막음, 마나 회복·방호막은 그대로) |
| `HubState`·`FieldState` | 손을 잇고, 펼친 동안 기지는 화면 글자·숲은 조준점을 숨김. 숲에도 연구 캡슐을 만듦. 기지는 여관 방(`HubView.Room`) 안이면 손을 비움 |
| `Codex.prefab` (새) | 책상 코덱스를 프리팹으로 만들어 책상과 왼손이 같이 씀. 지점·앉기 연출은 씬의 `RoomInterior/CodexPoint`로 뗌. 연구 장 글씨를 키움 (18~20 → 20~26) |
| `InputSystem_Actions` | `Player/Codex` (C) |
| `Tutorials/Codex.asset` (새) | 숲에서 조금 걸으면 "C로 코덱스 펼치기", 펼치면 배움 |
| 글 | `tutorial.codex.*` 3개 더함, `hub.clerk.report_success`의 '방 책상에서' → '코덱스를 펼쳐서' |

확인한 것: 컴파일 에러·경고 0, EditMode 테스트 56개 통과, 씬 연결, 편집 화면 캡처(들고 있을 때·펼쳤을 때·따라 그리기·전초기지·책상). Play는 안 해 봄.

---

## 진행 추적

plan 작성 때 확인 (2026-12-03): 위 C# 전부를 `Assets/Scripts` 복사본(scratchpad)에 넣어 `Mage.csproj` 참조·정의로 csc 컴파일 → 에러·경고 0. 연구 글 나누기는 화염구(ko 4부분 46·42·45·58자) 등 예시로 확인. 씬·프리팹·에디터 콘솔은 확인 안 함.

- [x] 묶음 Logic — ClockEntry·ClockService(+Debug)·FieldClockController, InnEntry·InnService(+Debug)·SleepSequence, ExpeditionEntry·ExpeditionService, QuestSO·QuestEntry·QuestService(+Debug)·QuestBoardSpec·FieldQuestService(+Debug), JournalSpec·JournalUIBinder, PartyEntry·RecruitService·FieldPartyService, SpellSO·RuneSO, ResearchItemEntry·ResearchEntry·ResearchTextCalculator·ResearchService(+Debug), CodexService(+Debug)·CodexView·CodexController(+Research), DeskService, QuestCardView·QuestBoardView·QuestBoardController·UIManager, HubView·FieldView, RunEntry·GameManager·DataManager, HubState(+Debug)·FieldState(+Debug). 컴파일 에러·경고 0
- [x] 묶음 Prefab — QuestCard.prefab
- [x] 묶음 Data — 목표 SO 2 (QuestHunt·Report), 의뢰 SO 5 + Forest01 칸 3, 룬 7·마법 4 연구 글 키
- [x] 묶음 Editor-Scene — Outpost(침대 지점, DateText, Sleep, ResearchTab·ResearchPage, HubView·CodexView 칸), Forest(저장), Boot(QuestBoard 칸, DataManager 의뢰 6), 저장 뒤 다시 열어 확인
- [x] 묶음 Localization — 시트 Hub·Codex·Quest·Objective·Field·Menu·Rune·Spell, CSV 8개, Import, 빠진 번역 ko·en 0, 빠진 글자 없음
- [x] 묶음 Compile — 콘솔 에러·경고 0
- [x] 묶음 고침 — 위 '고친 것' (코드·시트·CSV)
- [x] 묶음 Import — Import Tables from CSV (17개), 빠진 번역 ko·en 0, 빠진 글자 없음 (2026-12-04)
- [x] 묶음 숲에서 공부 — 손에 든 코덱스·지팡이 (아래 절. 컴파일·테스트·편집 화면까지, Play는 안 해 봄)
- [ ] 묶음 Verify — 사용자 확인 (아래 확인 목록)

구현 중 plan과 다르게 한 것 (2026-12-03):
- `HubView`는 Hub 오브젝트가 아니라 `Canvas`에 있음 → 거기에 연결
- 새 키는 Import 뒤에야 id가 생겨서, 에셋·프리팹·씬 43칸을 키 이름으로 먼저 잇고 Import 뒤 기존처럼 id로 바꿈 (이름으로 남은 칸 0)
- `QuestCard` 버튼 글자 크기 20 (plan에 없음. 140 폭에 'Report first'가 들어가게)
- 코덱스 `ResearchPage`: `Part`는 회색이 크림색 장에서 안 읽혀 코덱스의 옅은 글 색(7A6B54). `Title`은 연습 장 제목, `TraceButton`은 일어나기 버튼을 복제해 같은 모양
- `Boot` 게시판 창: 칸 제목 크기 26. `HeldList`·`List`는 부모 `Panel`이 이미 배치 그룹이라 ContentSizeFitter 없이 LayoutElement 폭 600만. 창은 내용에 맞춰 늘어나고 카드 4장일 때 높이 ko 925·en 927 (1080 안)
- 보상 연구 (`ResearchService.GiveReward`): plan 코드는 쉬운 의뢰도 줄 룬 주문 연구가 없으면 다중 룬 마법 연구를 줬음 → 기획(더 높은 난이도의 의뢰에서만)에 맞게 금화만 줌 (사용자 승인)
- 게시판 카드의 보상 줄: 줄 연구가 안 남은 의뢰는 '연구 없음' (새 키 `hub.board.reward_none`, 사용자 승인). `QuestBoardSpec`에 `RuneLeft`·`MagicLeft`, `ResearchService`에 `CanGiveRune`·`CanGiveMagic`을 더하고 `HubState.BoardNow`가 넘김. 시트·CSV·Import 끝

---

## 확인 목록 (사용자, 에디터 Play)

상황 만들기는 디버그 패널 (`Tools > Mage > 디버그 패널`, Play 중). [ ] 안은 패널 조작, '…'은 패널 값 줄. 디버그 토글 '첫 의뢰 받음'·'여관 방 잡음'·'오늘 공부 가능'은 항목에 맞게 켜고 끔.

1. 날짜
   1-1. 새 게임 → 첫 도착 뒤 기지 왼쪽 위 "1일째 · 1주째"
   1-2. 방을 잡고 여관 방 침대를 봄 → "[F] 침대"
   1-3. F → 침대 대화 "잘까? … (방값 남은 날 7일)", 선택지 자기·그만
   1-4. 자기 → 검은 화면에 "2일째 아침", "1주째" → 걷히면 침대 옆, 왼쪽 위 "2일째 · 1주째"
   1-5. 잠 연출 중 Esc → 일시정지 메뉴가 안 열림
   1-6. 숲에서 [다음 날 직전으로] → 3초 뒤 숲 왼쪽 위 날짜 +1, 정문으로 돌아오면 기지 날짜도 같음
2. 주 바뀜
   2-1. [첫 출발함] 켬 → [이번 주 마지막 날로] → 침대에서 자기 → "8일째 아침", "2주째", "역마차가 새 용병과 의뢰를 싣고 왔다"
   2-2. 그 뒤 접수원 → 용병 구하기 → 후보 4명이 1주째와 다름
   2-3. 게시판 → '이번 주 의뢰'에 첫 의뢰가 아닌 의뢰 2개, 카드마다 "원정 N일 · 마감 N일째 · 보상: 금화 N · …연구 1개"
   2-4. [첫 출발함]을 끈 새 판에서 8일째까지 잠 → 게시판에 첫 의뢰가 그대로 있고 새 의뢰 2개가 더 붙음
   2-5. 숲에서 [날짜] 20 → 정문으로 돌아옴 → 경비병 "…그사이 역마차가 새 사람들을 태우고 왔어", 기지 왼쪽 위 "20일째 · 3주째"
   2-6. 2-5 뒤 다시 숲에 나갔다 옴 → 게시판·후보가 그대로 (한 번만 바뀜)
   2-7. 주가 안 바뀐 채 정문으로 돌아옴 → 경비병 "무사히 돌아왔군"
3. 방값
   3-1. 여관 주인 → 선택지 "방 잡기 (금화 70 · 7일)" → 고르면 금화 -70, 선택지에서 방 잡기가 사라짐
   3-2. [방값 남은 날] 1 → 침대에서 자기 → 잠 깬 화면에 "방값 기간이 끝났다. 여관 주인에게 다시 내야 한다"
   3-3. 3-2 뒤 침대 F → "방값 기간이 끝났다. 여관 주인에게 다시 내야 여기서 잘 수 있다", 알았어
   3-4. 3-2 뒤 방 밖으로 나가 방 문 F → "방을 먼저 잡아야 해"
   3-5. 3-2 뒤 여관 주인 → "방 잡기 (금화 70 · 7일)"가 다시 보임, 목표가 '여관에서 방 잡기'
   3-6. [방값 남은 날] 0 → 숲에서 [죽기] → 정문 안쪽에서 깸 "정문 앞에서 정신을 차렸다"
4. 식량
   4-1. 식량 9인분으로 출발 → 숲에 들어가도 식량이 그대로 (숲 [식량 (인분)] 9)
   4-2. [다음 날 직전으로] → 3초 뒤 "N일째: 식량 3인분을 먹었다 (남은 식량 6인분)"
   4-3. [식량 (인분)] 1 → [다음 날 직전으로] → "N일째: 식량이 모자라 굶었다 (1/3인분)", 식량 0
   4-4. 용병 하나를 잃은 뒤 다음 날 → 2인분을 먹음
   4-5. 첫 출발 전 식량이 모자라면 경비병이 막음 (지금 그대로)
5. 정산
   5-1. 첫 의뢰 소탕 → 정문으로 귀환 → "의뢰를 끝냈어" 토스트가 안 뜨고 경비병 자막 뒤 "임무 일지 갱신: 길드 접수원에게 보고"
   5-2. 접수원 → 선택지 의뢰 보고·용병 구하기·그만
   5-3. 의뢰 보고 → "1지역 정리 (임시), 수고했어. 보상이야: 금화 60, ○ 연구. 연구는 코덱스를 펼쳐서 공부하면 돼" → 금화 +60
   5-4. 5-3 뒤 게시판 → '받은 의뢰 없음', 목표가 보고에서 바뀜
   5-5. 소탕 전에 보고 → "아직 소탕이 안 끝났네. 기간은 N일 남았어", 의뢰 남음
   5-6. 숲에서 [마감 지나게] → 아무 토스트 없음, J 임무 일지 "의뢰: … (기간 지남 · 접수원에게 보고)"
   5-7. 5-6 뒤 돌아와 보고 → "…, 기간이 지났네. 이번 의뢰는 실패야", 의뢰 사라짐, 금화 그대로
   5-8. 소탕을 끝낸 채 [마감 지나게] → 보고 → 실패 (보상 없음)
   5-9. 소탕을 끝낸 채 숲에서 [죽기] → 여관에서 깸 → 보고하면 성공
   5-10. 받은 의뢰가 없으면 접수원 선택지에 의뢰 보고가 없음
6. 게시판
   6-1. 받은 의뢰 없음 → '받은 의뢰 없음', 이번 주 카드마다 받기
   6-2. 받기 → "의뢰를 받았어: …"(또는 목표 갱신), 맨 위 '받은 의뢰' 칸에 그 카드 + "남은 기간 N일", 다른 카드는 바꾸기
   6-3. 바꾸기 → "의뢰를 바꿨어: …", 놓은 의뢰가 '이번 주 의뢰'로 돌아감
   6-4. [마감 지나게] → 게시판 → 받은 의뢰 "기간 지남 · 접수원에게 보고", 다른 카드 '보고 먼저' (못 누름)
   6-5. [소탕 끝냄] → 게시판 → 받은 의뢰 "소탕 끝냄 · 접수원에게 보고", 다른 카드 '보고 먼저'
   6-6. 첫 주에 첫 의뢰를 받음 → '이번 주에 붙은 의뢰가 더 없다'
   6-7. 첫 의뢰가 아닌 의뢰를 받고 출발 → 숲 목표 "의뢰 대상 소탕", 그 몬스터를 다 쓰러뜨리면 "목표 달성: …. 정문으로 돌아가자"
   6-8. 카드의 "마감 N일째"를 적어 두고 받기 → 다른 의뢰로 바꾸기 → 며칠 자고 처음 의뢰로 다시 바꾸기 → 마감이 처음 적은 날 그대로
   6-9. 마감날이 지날 때까지 안 받고 잠 → 그 의뢰가 게시판에서 사라짐
   6-10. 첫 출발 전에 첫 의뢰 마감날(3일째)을 넘겨 잠 → 첫 의뢰가 새 마감날로 다시 붙어 있음
   6-11. 받은 의뢰 없이 숲에서 [리셋 한 마리 전까지] → 정문으로 돌아옴 → 패널 '숲에 안 남은 몬스터'에 Goblin·Boar·Spider·Bear(순서는 다를 수 있음) → 2주째부터 [게시판 다시 붙이기]를 여러 번 → 늑대·변이체 의뢰만 나옴
7. 연구 공부 (에디터에서 바로 Play한 판은 룬·마법을 다 앎 → 먼저 '룬 전부 익힘'·'다중 룬 마법 전부 등록' 토글을 끄고 [익힌 룬 수 (앞에서부터)] 2, [다중 룬 마법 등록 지우기])
   7-1. [룬 주문 연구 넣기] → 책상 → 코덱스 펼침 → 탭 넷째 '연구' → 왼쪽 "○ 연구 · 0/4"
   7-2. 그 연구를 누름 → 오른쪽 "○ 연구", "1번째 부분 · 4개 중", 연구 글 첫 문장
   7-3. [오늘 공부 가능] 끔 → 상태 줄 "오늘은 공부를 마쳤다. 하루가 지나면 다시 할 수 있다", 따라 그리기 버튼 없음
   7-4. 침대에서 자고 남 → 책상 연구 탭 → "다 읽었으면 따라 그리기를 통과해야…", 따라 그리기 버튼
   7-5. 따라 그리기 → 오른쪽이 그리기 칸 + 그 룬 그림이 흐리게, 제목 "○ 연구 · 따라 그리기"
   7-6. F 꾹 → 다른 그림을 그리고 F 뗌 → 판정 글만, 그리기 칸 그대로 (그날 다시 그릴 수 있음)
   7-7. 흐린 그림대로 그리고 F 뗌 → 1초쯤 판정 글이 보이다가 읽기 장 "1번째 부분을 익혔다 (1/4). 다음 공부는 하루가 지난 뒤에", 목록 "1/4", 따라 그리기 버튼 없음
   7-8. 7-7에서 포인터 → 화면 가운데로 튀지 않고 시전 전 자리에 있음
   7-9. 7-7 뒤 같은 날 정문을 나갔다 바로 돌아옴 → 연구 탭에 따라 그리기 버튼 없음
   7-10. 공부하지 않고 이틀 자고 남 → 한 번 인정받으면 버튼이 사라짐 (안 쌓임)
   7-11. 마지막 부분 통과 → "연구를 다 배웠다: ○ 연구. 코덱스에 들어갔다", 목록에서 빠짐, 룬 주문 탭과 주문 연습 목록에 그 룬
   7-12. 가진 연구가 없음 ([연구 다 버리기]) → 왼쪽 "가진 연구가 없다. 의뢰를 끝내고…", 오른쪽 비어 있음
   7-13. [익힌 룬 수] 2 → [다중 룬 마법 연구 넣기] → 그 연구를 누름 → "… 룬을 알아야 배울 수 있다. 지금은 읽기만…", 따라 그리기 버튼 없음
   7-14. [익힌 룬 수] 7, [오늘 공부 가능] 켬 → 7-13 연구에 따라 그리기 버튼, 다 배우면 다중 룬 마법 탭에 그 마법
   7-15. 화염구 연구 → 부분 8개, 한 번에 한 문장 (영어로 바꿔도 8개)
   7-16. 따라 그리던 중 주문 연습 탭을 누름 → 안 익힌 룬 그림이 '미습득'으로 취소됨
   7-17. 룬은 다 알고 [다중 룬 마법 등록 지우기] → 주문 연습에서 화염구를 그대로 그림 → "실패: 아직 공부로 배우지 않은 마법이다: 화염구", 다중 룬 마법 탭은 빈 채
   7-18. 7-17 상태로 숲에서 화염구를 그림 → 시전 안 되고 실패 (실패 소리·벌칙), 불 룬 주문은 그대로 나감
8. 보상 연구 (7의 준비를 한 판이나 새 게임에서)
   8-1. 첫 의뢰 보고 → 모르는 룬의 '○ 연구'
   8-2. 거미·곰·변이체 의뢰 보고 → 다중 룬 마법 연구 (등록 안 한 화염 투사·화염구·물 투사·방호막 중)
   8-3. [룬 전부 익힘]·[다중 룬 마법 전부 등록] 켠 뒤 보고 → "…수고했어. 보상이야: 금화 N" (연구 없음)
   8-4. [룬 전부 익힘]만 켜고 [다중 룬 마법 전부 등록]은 끈 뒤 [다중 룬 마법 등록 지우기] → 첫 의뢰·멧돼지·늑대 의뢰를 보고 → 금화만 (다중 룬 마법 연구를 안 줌)
   8-5. 8-4 상태에서 게시판 → 첫 의뢰·멧돼지·늑대 카드 보상 끝이 '연구 없음'
   8-6. [룬 전부 익힘]·[다중 룬 마법 전부 등록] 켠 뒤 게시판 → 모든 카드 보상 끝이 '연구 없음'
9. 손에 든 코덱스·지팡이
   9-1. 전초기지 광장 → 왼쪽 아래 왼손에 덮인 코덱스 (표지 마법진과 "○'s Codex"), 오른쪽에 지팡이
   9-2. 여관 1층·길드 → 그대로 들고 있음
   9-3. 여관 방에 들어감 → 두 손이 사라지고 코덱스는 책상 위. 방에서 나옴 → 다시 듦
   9-4. 방 안에서 C → 아무 일 없음
   9-5. 광장에서 C → 왼손이 올라오며 책이 펼쳐짐, 책 위쪽과 양옆으로 앞이 보임, 커서가 나옴
   9-6. 펼친 채 W·A·S·D → 걸어짐, 마우스를 움직여도 시점은 안 돌아감, 책의 선택은 안 바뀜
   9-7. C → 책이 덮이며 왼손이 내려가고 커서가 사라짐. 닫기 버튼도 같음
   9-8. 펼친 채 Esc → 책만 덮이고 일시정지 메뉴는 안 열림
   9-9. 전초기지에서 [룬 주문 연구 넣기] → 숲으로 나가 C → '연구' 탭으로 바로 펼쳐짐, 체력·마나 막대와 지팡이가 보임
   9-10. [연구 다 버리기] → C → '룬 주문' 탭으로 펼쳐짐
   9-11. 숲에서 연구 → 따라 그리기 → F 꾹 → 그리는 동안 안 걸어짐
   9-12. 9-11에서 흐린 그림대로 그리고 F 뗌 → 1초쯤 뒤 "1번째 부분을 익혔다 (1/4). 다음 공부는 하루가 지난 뒤에"
   9-13. 9-12 뒤 여관 방 책상 → 같은 연구가 "1/4", 같은 날이면 따라 그리기 버튼 없음
   9-14. 숲에서 책을 펼친 채 적에게 맞음 → 체력이 줄고 책은 펼쳐진 채
   9-15. 숲에서 책을 펼친 채 읽기 장에서 F 꾹 → 양피지가 안 나옴
   9-16. 숲에서 F 꾹으로 그리는 중·조준 중 C → 안 펼쳐짐
   9-17. 숲에서 책을 펼친 채 [죽기] → 책이 바로 덮임, 여관 방에서 깨면 손이 비어 있음
   9-18. 숲에 처음 들어가 조금 걸음 → 화면 위 "C로 코덱스 펼치기" (지도 안내를 먼저 배운 뒤) → C로 펼치면 사라짐
   9-19. 책상 코덱스 → 예전처럼 앉아서 표지를 눌러 펼침, 버튼은 '일어나기' (손에 든 코덱스는 '닫기')
   9-20. 벽에 붙어 걸음 → 코덱스·지팡이가 벽에 안 묻힘

---

## 커밋 메시지

커밋 둘로 나눔.

```
Add — 한 바퀴 잇기: 날짜로 흐르는 주(여관 침대에서 자면 하루·7일 = 1주), 주마다 새 후보·새 의뢰, 방값 7일치, 접수원 보고 정산(금화 + 연구), 책상 연구 공부, 숲에서 하루마다 식량

- Field/Clock·Hub/Inn: ClockService 새로 (숲 10분 = 하루 + 여관 잠), 방값 7일치, 침대 잠 연출(SleepSequence)
- Quest: 주마다 게시판을 새로 붙이고 기간 안이면 바로 바꿈 (QuestPostEntry·QuestBoardSpec·QuestCard). 숲에서 바로 끝나던 의뢰를 길드 접수원 보고로 정산. 마감날은 붙을 때 고정, 숲에 안 남은 몬스터의 의뢰는 안 붙임
- Spell/Research 새 캡슐: 보상 연구, 하루에 한 부분씩 공부. 코덱스 '연구' 탭에서 읽고 따라 그림. 다중 룬 마법은 공부해야만 배움 (그려서 등록하던 것은 없앰)
- ExpeditionService·RecruitService: 식량은 숲에서 하루마다 인원만큼, 영입 후보는 주마다 새로
- 데이터: 의뢰 5개·목표 2개, 룬 7개·마법 4개의 연구 글. 다국어: 시트 → CSV → Import
- 디버그 패널: 시계·여관·의뢰·연구 조작
- plan-weekly-loop

Why: 첫 프로토타입(생성 → 숲 첫 의뢰) 뒤 로드맵 '기지와 주간 루프'의 남은 한 바퀴(정산 → 정비 → 다음 주)를 이음 (결정 97~107·111~114). 시계는 숲 10분 = 하루에 기지 잠(ClockService)을 더해 7일 = 1주로 흐르고, 기지에 들어올 때·잠 깰 때 주가 바뀌었으면 영입 후보·게시판을 새로 받음. 의뢰는 숲에서 안 끝나고 길드 접수원 보고로 정산(보고한 날 기준, 늦으면 실패)해 금화와 '{주문 이름} 연구'를 받고, 연구는 새 연구 캡슐(ResearchService)이 들고 코덱스 '연구' 탭에서 하루에 한 부분씩 읽고 따라 그려 익힘. 다중 룬 마법은 공부해야만 배우고(그려서 등록 없앰), 의뢰 마감날은 게시판에 붙을 때 고정하고, 숲에 안 남은 몬스터의 의뢰는 안 붙임. 방값은 7일치, 식량은 숲에서 하루마다 먹음.
Alternatives: 기간이 지난 의뢰를 지나는 순간 실패로(사용자가 보고 때 실패를 고름), 받은 의뢰가 있으면 다른 의뢰 막기(사용자가 바로 바꾸기를 고름), 잠 깬 알림을 토스트 하나로(새 주·방값 끝이 같은 날 겹치면 덮여서 잠 깬 화면에 줄로), 연구를 책상 위에 따로 놓인 묶음으로(새 화면이 늘어서 코덱스 탭으로), 공부를 정문 귀환마다 한 번으로(나갔다 바로 돌아와도 채워져서 하루 한 번으로)
```

```
Add — 손에 든 코덱스·지팡이: 여관 방 밖에서는 왼손에 코덱스, 오른손에 지팡이. C로 왼손의 코덱스를 펼쳐 숲에서도 연구 공부

- Player/HandsController 새 캡슐 (Player 프리팹 Head/Hands): C로 왼손의 코덱스를 펼치고 덮음. 펼친 동안 걷기만 되고 시점·상호작용·새 시전은 막힘
- Codex.prefab: 책상 코덱스를 프리팹으로 만들어 책상과 왼손이 같이 씀. 지점·앉기 연출은 전초기지 씬의 CodexPoint로 뗌
- HubState·FieldState: 손을 잇고 여관 방 안에서는 손을 비움. 숲에도 연구 캡슐을 만듦. FieldCastController.Blocked(새 시전만 막음)
- 입력: Player/Codex (C). 튜토리얼: 숲에서 'C로 코덱스 펼치기'
- 다국어: Tutorial·Hub 시트 → CSV → Import
- plan-weekly-loop: 손에 든 코덱스·지팡이 절, 확인 목록 9

Why: 의뢰를 나가서도 공부하게 (결정 111·115~117). 화면을 다 가리는 창 대신 왼손에서 펼쳐지는 물건으로 (데드스페이스 같은 다이제틱 UI). 든 물건은 카메라 자리를 기준으로 0.7배로 줄여 몸통 반지름 안에 들어오게 함 (벽에 안 묻힘, 화면 모습은 같음).
Alternatives: 숲 공부를 화면 가운데 창으로(사용자가 손에 든 코덱스를 고름)
```
