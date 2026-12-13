# Plan: 마법진 그리기 — 룬 34개(6카테고리·1~4단계·룬 결합), 주문 = 룬 목록, 세 층 마법진(가운데 핵심·확장 띠·장식), 칸마다 바로 판정(80%면 켜짐·틀을 넘으면 그 칸을 지움), 코덱스 주문 연습 패드(연습·마법 발동), 숲 시전은 손에 든 코덱스로

범위: 기획 룬·마법진 노트 (룬 34개·룬 결합·세 층 마법진·룬 차례·띠 차례·룬 그림, 결정 118~166) + 메모라이즈·시전 결정 중 그리기 부분 (칸마다 80% 바로 판정·벌칙 없음·틀을 넘은 선은 그 룬 실패·F 꾹 없앰·처음 화면 '주문을 선택하세요'·우클릭 취소 갈무리·재사용 대기 없음, 결정 186~208 일부) + 시작 룬 (1단계 룬 다 + 2단계 14개 중 3개, 결정 179 일부) + 사용자 답 '기획 예시만 남김' (시험 마법은 화염 투사·화염구·방호막을 룬 목록으로 다시 짓고 마나 탄을 더함, 나머지 시험 마법·두루마리·시험 룬은 지움). 범위 밖: 단축키 11칸·메모라이즈·양피지 HUD·조준 = 대상 룬·마나를 쓰는 때(완성 뒤 취소)·마나 저절로 안 참·시전 중 다른 단축키 막기 (plan-memorize-cast), 남의 코덱스 공부·계열 코덱스·마나 회복 주문 (plan-codex-study), 주문 목록 기획, 룬 아이콘.

## 현행 분석 (`5d3508c`)

- 룬: `RuneSO` 7개 (불·응축·직선·차단, 시험용 물·확산·벽). 그림은 `_strokes` (`StrokeEntry` 점 목록), 카테고리·단계·결합 없음. 설명 키는 넷만 따로, 시험용 셋은 `rune.test.desc`를 같이 씀. 혼자 던지기(`_solo*`)는 불(탄, 마나 3·위력 9)·물(물탄, 마나 4·위력 5·범위 2)
- 주문: `SpellSO` 9개 (화염 투사·화염구·방호막, 시험용 물 투사·화염 확산·화염 벽, 두루마리 셋). 그림은 `_parts` (`SpellPartEntry` = 룬 + 획)를 `SpellShapeEntry`로 묶음. 방호막만 `_cooldown` 9초
- 판정: `SpellRecognitionCalculator`가 그린 그림 전체를 후보 그림(익힌 룬·등록한 마법·생략 수, `CodexService.RebuildCandidates`)과 비교 → `SpellJudgeSpec` (시전·취소·실패, 일치율·부분 일치율·남는 선). 글은 `SpellJudgeTextCalculator` (`Cast` 테이블 `cast.result.*`·`cast.why.*`·`cast.part(s)`·`cast.extra`·`cast.nearest`)
- 그리기 칸 (`SpellDrawController`): F 꾹(0.35초, `InteractDetector.HoldSeconds`)으로 시작, 누른 채 좌클릭으로 긋고 F를 떼거나 Space(`Player/Cast`)면 판정, 우클릭 취소(그림이 마법이면 룬 수 × 1초 갈무리), Esc 취소. 커서를 잠그고 마우스 이동량으로 펜을 움직임, 누른 자리에서 시작해 끝나면 포인터를 되돌림. 칸 아래 `Result`(판정)·`Detail`(부분 일치율) 두 줄
- 숲 시전 (`FieldCastController`): HUD 그리기 칸으로 직접 그림 (F 꾹 → 판정 → 3초 조준 → 발사, 방호막은 바로). 실패면 체력·마나·스태미나 벌칙 (`CastFailed` → `FieldState.OnCastFailed`), 방호막 재사용 대기, 손 코덱스를 펼치면 새 시전을 막음 (`Blocked`)
- 코덱스 (`CodexController`): 주문 연습 탭은 처음에 '자유 그리기', 항목을 고르면 그 그림을 흐리게 깔고 같은 판정 → `PracticeJudged`. 장·메뉴 주문 도감(`SpellCodexUIBinder`)은 주문 그림(`Shape`)을 칸에 맞춰 그림. 표지 마법진 둘레는 룬 목록 순서대로 룬 그림
- 연구 따라 그리기: `CodexService.SetTrace`로 그 그림의 룬을 익힌 것으로 치고, 생략 없이 그 그림으로 판정되면 인정 (`IsTrace`)
- 캐릭터 생성: 룬 7개 카드 중 4개 (`StartRuneCount = 4`, 카드 가로 한 줄 `HorizontalLayoutGroup`)
- 입력: `Player/Cast` (Space)는 그리기 칸 바로 판정에만 씀 (Space는 `Player/Jump`에도 묶여 있음)
- 테스트: `SpellRecognitionCalculatorTests` (옛 그림 판정)

---

## C# 변경

### `Assets/Scripts/Spell/RuneSO.cs` (전체 교체)

카테고리·단계·룬 그림 차례(`_order`)·장식 띠 자리(`_band`)·룬 그림 경로 글자(`_glyph`, SVG path의 M·L·Z, -1~1 칸, y 아래가 +)·결합 재료(`_materials`). 그림 획(`StrokeEntry`)은 없애고 경로 글자를 읽어 둠 (`Strokes`).

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;

namespace Mage
{
    /// <summary>룬 카테고리. 마법진 핵심·확장 띠 차례도 이 순서 (원소 → 대상 → 형태 → 물리 → 연산 → 시간)</summary>
    public enum RuneCategory
    {
        /// <summary>원소: 무엇을 (주어)</summary>
        Element,

        /// <summary>대상: 어디서 일어나나</summary>
        Target,

        /// <summary>형태: 어떤 모양으로</summary>
        Shape,

        /// <summary>물리: 어떤 성질을</summary>
        Physics,

        /// <summary>연산: 어떻게 바꾸나 (동사)</summary>
        Operation,

        /// <summary>시간: 언제</summary>
        Time,
    }

    /// <summary>룬 하나 (룬 주문. 다중 룬 마법의 재료). 캐릭터 생성에서 1단계 룬은 다 익히고 2단계 룬은 골라 익힘. 그림은 룬 그림 경로 글자(그림 있는 룬) 또는 룬 결합 재료(결합 룬은 자기 그림 없이 재료를 그림). 마법진 자리는 MagicCircleLayoutCalculator</summary>
    [CreateAssetMenu(fileName = "Rune", menuName = "Mage/Rune")]
    public sealed class RuneSO : ScriptableObject
    {
        /// <summary>바뀌지 않는 id (mana, fire, velocity …)</summary>
        [SerializeField] string _id;

        /// <summary>룬 이름 (Rune 테이블 rune.{id}.name)</summary>
        [SerializeField] LocalizedString _name;

        /// <summary>룬 설명 (Rune 테이블 rune.{id}.desc)</summary>
        [SerializeField] LocalizedString _description;

        /// <summary>연구 글 (Rune 테이블 rune.{id}.research. '{룬 이름} 연구'를 공부할 때 문장 끝에서 나눠 읽음. 비면 보상 연구로 안 나옴)</summary>
        [SerializeField] LocalizedString _research;

        /// <summary>카드에 보일 그림 (룬 그림 모양). 비면 안 보임</summary>
        [SerializeField] Sprite _icon;

        /// <summary>카테고리</summary>
        [SerializeField] RuneCategory _category;

        /// <summary>단계 (1~4. 배우는 차례가 아님. 마법진에서 같은 카테고리 안 차례)</summary>
        [SerializeField, Range(1, 4)] int _tier = 1;

        /// <summary>룬 그림 차례 (룬 표 차례, 0부터. 마법진에서 같은 카테고리·단계 안 차례)</summary>
        [SerializeField, Min(0)] int _order;

        /// <summary>장식 띠 자리 (맨 위에서 시계 방향, 0~22. 띠에 없는 결합 룬은 -1)</summary>
        [SerializeField, Range(-1, MagicCircleLayoutCalculator.BandCount - 1)] int _band = -1;

        /// <summary>룬 그림 경로 (SVG path 글자 M·L·Z, 절대 좌표, y 아래가 +, 대략 -1~1). 결합 룬은 비움</summary>
        [SerializeField] string _glyph;

        /// <summary>룬 결합 재료 (결합 룬만. 마법진에 재료 차례대로 그림). 그림 있는 룬은 비움</summary>
        [SerializeField] List<RuneSO> _materials = new();

        /// <summary>이 룬 하나만 그렸을 때 현장 효과. 불·물처럼 만드는 룬만 정하고, 나머지는 None (혼자서는 효과 없음)</summary>
        [SerializeField] SpellFieldEffect _soloEffect;

        /// <summary>혼자 던질 때 마나 (임시)</summary>
        [SerializeField, Min(0)] int _soloManaCost;

        /// <summary>혼자 던질 때 위력 (뜻은 SpellFieldEffect, 임시)</summary>
        [SerializeField, Min(0f)] float _soloPower;

        /// <summary>혼자 던질 때 범위 (뜻은 SpellFieldEffect, 임시)</summary>
        [SerializeField, Min(0f)] float _soloArea;

        /// <summary>룬 주문 성공 사운드 (시전이 받아들여진 순간 2D로 남. 비면 무음)</summary>
        [SerializeField] SoundDataSO _successSound;

        /// <summary>룬 주문 효과 프리팹 (투사체에 입힘. 비면 임시 도형)</summary>
        [SerializeField] GameObject _effectPrefab;

        /// <summary>룬 그림 획 (y 위가 +. 처음 쓸 때 경로 글자에서 만듦, 인스펙터에서 고치면 비움)</summary>
        [NonSerialized] Vector2[][] _strokes;

        /// <summary>바뀌지 않는 id</summary>
        public string Id => _id;

        /// <summary>룬 이름</summary>
        public LocalizedString Name => _name;

        /// <summary>룬 설명</summary>
        public LocalizedString Description => _description;

        /// <summary>연구 글 (비었으면 IsEmpty)</summary>
        public LocalizedString Research => _research;

        /// <summary>카드에 보일 그림. 비면 null</summary>
        public Sprite Icon => _icon;

        /// <summary>카테고리</summary>
        public RuneCategory Category => _category;

        /// <summary>단계 (1~4)</summary>
        public int Tier => _tier;

        /// <summary>룬 그림 차례</summary>
        public int Order => _order;

        /// <summary>장식 띠 자리 (없으면 -1)</summary>
        public int Band => _band;

        /// <summary>룬 결합 재료 (그림 있는 룬은 빔)</summary>
        public IReadOnlyList<RuneSO> Materials => _materials;

        /// <summary>룬 그림 획 (y 위가 +, 대략 -1~1. 결합 룬은 빔)</summary>
        public IReadOnlyList<Vector2[]> Strokes => _strokes ??= MagicCircleLayoutCalculator.ParseGlyph(_glyph);

        /// <summary>이 룬 하나만 그렸을 때 현장 효과 (None = 혼자서는 효과 없음)</summary>
        public SpellFieldEffect SoloEffect => _soloEffect;

        /// <summary>혼자 던질 때 마나</summary>
        public int SoloManaCost => _soloManaCost;

        /// <summary>혼자 던질 때 위력</summary>
        public float SoloPower => _soloPower;

        /// <summary>혼자 던질 때 범위</summary>
        public float SoloArea => _soloArea;

        /// <summary>룬 주문 성공 사운드 (없으면 null)</summary>
        public SoundDataSO SuccessSound => _successSound;

        /// <summary>룬 주문 효과 프리팹 (없으면 null)</summary>
        public GameObject EffectPrefab => _effectPrefab;

        #region OnValidate - 인스펙터에서 고치면 만들어 둔 획을 비움
        void OnValidate() => _strokes = null;
        #endregion
    }
}
```

### `Assets/Scripts/Spell/SpellSO.cs` (전체 교체)

주문 = 룬 목록 (`_runes`, 차례 상관없음. 배치는 마법진 계산이 정함). `_parts`·그림·`_cooldown` 없앰.

```csharp
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;

namespace Mage
{
    /// <summary>주문 종류</summary>
    public enum SpellKind
    {
        /// <summary>현장에서 그려서 쓰는 전투 주문</summary>
        Combat,

        /// <summary>두루마리 (주문 그림 + 차단)</summary>
        Scroll,
    }

    /// <summary>현장에서 주문이 내는 효과 (프로토타입 field-spells.html). 위력·범위·시간 값의 뜻이 효과마다 다름</summary>
    public enum SpellFieldEffect
    {
        /// <summary>현장 효과 없음 (두루마리, 혼자서는 효과가 없는 룬)</summary>
        None,

        /// <summary>화염탄 한 발. 위력 = 피해</summary>
        Bolt,

        /// <summary>화염탄 + 폭발. 위력 = 피해, 범위 = 폭발 반지름 (m, 맞은 적 둘레는 절반 피해)</summary>
        Ball,

        /// <summary>물탄. 위력 = 피해, 범위 = 맞은 적을 밀쳐내는 거리 (m)</summary>
        Water,

        /// <summary>앞쪽 부채꼴 세 발. 위력 = 한 발 피해, 범위 = 가운데 발과 양쪽 발 사이 각도 (도)</summary>
        Fan,

        /// <summary>조준점 불벽. 위력 = 초당 피해, 범위 = 벽 길이 (m), 시간 = 지속 (초)</summary>
        Wall,

        /// <summary>방호막 (조준 없이 바로). 위력 = 받는 피해 배율, 시간 = 지속 (초)</summary>
        Shield,
    }

    /// <summary>주문 하나 (도감에 실린 다중 룬 마법). 룬 목록으로 정하고, 그림은 그 룬을 마법진 규칙(MagicCircleLayoutCalculator)대로 놓은 것</summary>
    [CreateAssetMenu(fileName = "Spell", menuName = "Mage/Spell")]
    public sealed class SpellSO : ScriptableObject
    {
        /// <summary>바뀌지 않는 id (flame_shot, fireball …)</summary>
        [SerializeField] string _id;

        /// <summary>주문 이름 (Spell 테이블 spell.{id}.name)</summary>
        [SerializeField] LocalizedString _name;

        /// <summary>주문 설명 (Spell 테이블 spell.{id}.desc)</summary>
        [SerializeField] LocalizedString _description;

        /// <summary>연구 글 (Spell 테이블 spell.{id}.research. '{주문 이름} 연구'를 공부할 때 문장 끝에서 나눠 읽음. 비면 보상 연구로 안 나옴)</summary>
        [SerializeField] LocalizedString _research;

        /// <summary>전투 주문인지 두루마리인지</summary>
        [SerializeField] SpellKind _kind;

        /// <summary>주문을 이루는 룬 (순서는 상관없음. 마법진에선 카테고리·단계 차례로 놓임)</summary>
        [SerializeField] List<RuneSO> _runes = new();

        /// <summary>현장 효과 (두루마리·현장 값이 없는 주문은 None)</summary>
        [SerializeField] SpellFieldEffect _fieldEffect;

        /// <summary>현장 마나 (임시)</summary>
        [SerializeField, Min(0)] int _manaCost;

        /// <summary>현장 위력 (뜻은 SpellFieldEffect)</summary>
        [SerializeField, Min(0f)] float _power;

        /// <summary>현장 범위 (뜻은 SpellFieldEffect)</summary>
        [SerializeField, Min(0f)] float _area;

        /// <summary>현장 지속 시간 (초. 벽·방호막)</summary>
        [SerializeField, Min(0f)] float _duration;

        /// <summary>성공 사운드 (시전이 받아들여진 순간 2D로 남. 비면 무음)</summary>
        [SerializeField] SoundDataSO _successSound;

        /// <summary>효과 프리팹 (투사체·불벽·방호막에 입힘. 비면 임시 도형)</summary>
        [SerializeField] GameObject _effectPrefab;

        /// <summary>바뀌지 않는 id</summary>
        public string Id => _id;

        /// <summary>주문 이름</summary>
        public LocalizedString Name => _name;

        /// <summary>주문 설명</summary>
        public LocalizedString Description => _description;

        /// <summary>연구 글 (비었으면 IsEmpty)</summary>
        public LocalizedString Research => _research;

        /// <summary>전투 주문인지 두루마리인지</summary>
        public SpellKind Kind => _kind;

        /// <summary>주문을 이루는 룬</summary>
        public IReadOnlyList<RuneSO> Runes => _runes;

        /// <summary>현장 효과</summary>
        public SpellFieldEffect FieldEffect => _fieldEffect;

        /// <summary>현장 마나</summary>
        public int ManaCost => _manaCost;

        /// <summary>현장 위력</summary>
        public float Power => _power;

        /// <summary>현장 범위</summary>
        public float Area => _area;

        /// <summary>현장 지속 시간 (초)</summary>
        public float Duration => _duration;

        /// <summary>성공 사운드 (없으면 null)</summary>
        public SoundDataSO SuccessSound => _successSound;

        /// <summary>효과 프리팹 (없으면 null)</summary>
        public GameObject EffectPrefab => _effectPrefab;
    }
}
```

### `Assets/Scripts/Spell/MagicCircleSlotSpec.cs` (새 파일)

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>마법진 칸 하나 (룬 그림 하나를 그리는 자리. 결합 룬은 재료마다 한 칸): 그릴 룬, 자리·배율, 넘으면 안 되는 틀(원판 또는 고리), 마법진 단위로 옮긴 룬 그림 획</summary>
    public readonly struct MagicCircleSlotSpec
    {
        /// <summary>이 칸에 그릴 룬 (결합 룬이면 그 재료 룬)</summary>
        public RuneSO Rune { get; }

        /// <summary>칸 가운데 (마법진 단위, y 위가 +)</summary>
        public Vector2 Center { get; }

        /// <summary>룬 그림 배율 (룬 그림 좌표 1 = 마법진 단위 이만큼)</summary>
        public float Scale { get; }

        /// <summary>틀 가운데 (마법진 단위)</summary>
        public Vector2 FrameCenter { get; }

        /// <summary>틀 안쪽 반지름 (0이면 원판, 아니면 고리)</summary>
        public float FrameInner { get; }

        /// <summary>틀 바깥 반지름</summary>
        public float FrameOuter { get; }

        /// <summary>따라 그릴 룬 그림 획 (마법진 단위, 빈 획 없음)</summary>
        public IReadOnlyList<Vector2[]> Template { get; }

        #region MagicCircleSlotSpec - 값을 받아 만듦
        /// <param name="rune">그릴 룬</param>
        /// <param name="center">칸 가운데</param>
        /// <param name="scale">룬 그림 배율</param>
        /// <param name="frameCenter">틀 가운데</param>
        /// <param name="frameInner">틀 안쪽 반지름</param>
        /// <param name="frameOuter">틀 바깥 반지름</param>
        /// <param name="template">따라 그릴 룬 그림 획</param>
        public MagicCircleSlotSpec(RuneSO rune, Vector2 center, float scale, Vector2 frameCenter, float frameInner, float frameOuter, IReadOnlyList<Vector2[]> template)
        {
            Rune = rune;
            Center = center;
            Scale = scale;
            FrameCenter = frameCenter;
            FrameInner = frameInner;
            FrameOuter = frameOuter;
            Template = template ?? Array.Empty<Vector2[]>();
        }
        #endregion

        #region IsInside - 점이 틀 안인지 (여유만큼 넓혀 봄)
        /// <param name="point">볼 점 (마법진 단위)</param>
        /// <param name="slack">틀 여유 (마법진 단위)</param>
        public bool IsInside(Vector2 point, float slack)
        {
            // 틀 가운데에서 떨어진 거리
            float distance = Vector2.Distance(point, FrameCenter);
            return distance <= FrameOuter + slack && distance >= FrameInner - slack;
        }
        #endregion
    }
}
```

### `Assets/Scripts/Spell/MagicCircleSpec.cs` (새 파일)

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>주문 하나의 마법진 배치 (MagicCircleLayoutCalculator.Build가 만듦): 룬 그림을 그릴 칸들(핵심 먼저, 확장 띠는 시계 방향 차례)과 미리 그려진 바탕 획(가운데 겹원·안쪽 원·겹줄 살·홑줄·점·재료 원). 장식은 주문과 상관없어 따로 (Decoration)</summary>
    public readonly struct MagicCircleSpec
    {
        /// <summary>칸 (없으면 null)</summary>
        readonly MagicCircleSlotSpec[] _slots;

        /// <summary>바탕 획 (없으면 null)</summary>
        readonly Vector2[][] _frame;

        /// <summary>룬 그림을 그릴 칸 (핵심 먼저. 빈 배치면 빔)</summary>
        public IReadOnlyList<MagicCircleSlotSpec> Slots => _slots ?? Array.Empty<MagicCircleSlotSpec>();

        /// <summary>바탕 획 (마법진 단위. 빈 배치면 빔)</summary>
        public IReadOnlyList<Vector2[]> Frame => _frame ?? Array.Empty<Vector2[]>();

        #region MagicCircleSpec - 칸·바탕 획을 받아 만듦
        /// <param name="slots">칸</param>
        /// <param name="frame">바탕 획</param>
        public MagicCircleSpec(MagicCircleSlotSpec[] slots, Vector2[][] frame)
        {
            _slots = slots;
            _frame = frame;
        }
        #endregion
    }
}
```

### `Assets/Scripts/Spell/MagicCircleLayoutCalculator.cs` (새 파일)

마법진 단위: 가운데 (0, 0), 맨 바깥 반지름 198, y 위가 +, 각도는 맨 위에서 시계 방향. 크기 값은 모형 값 (기획 '배치 세부값' 미정).

| 층 | 반지름 | 내용 |
|---|---|---|
| 가운데 핵심 | 겹원 43·47.5 (룬 하나면 × 1.55) | 맨 앞 룬. 낱개는 자리 30 (그림 × 0.8), 결합은 재료 원 18.5 (둘이면 좌우, 셋이면 세모) |
| 확장 띠 | 안쪽 원 65, 띠 102 | 나머지 룬을 카테고리 무리로, 첫 무리 가운데가 맨 위, 무리 안 간격 22·무리 사이 똑같이. 카테고리 첫 룬 쪽 겹줄 살, 이웃 사이 홑줄, 무리 사이 점. 자리 20 (그림 × 0.78), 결합 재료는 맞붙은 원 한 줄 |
| 장식 | 142·146·180, 톱니 184~194, 198 | 띠 룬 23개(띠 자리 0~22, 163에 배율 10)·사이 마름모, 톱니 72개, 보석 8개. 모든 마법진이 같음 |

룬 차례: 카테고리(원소 → 대상 → 형태 → 물리 → 연산 → 시간) → 단계 → 룬 그림 차례. 원소가 둘 이상이면 같은 카테고리 안을 거꾸로 (높은 단계 먼저). 칸 틀: 낱개 핵심 = 가운데 겹원 안, 낱개 확장 = 안쪽 원 65 ~ 장식 안쪽 원 142, 결합 재료 = 자기 원.

```csharp
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Mage
{
    /// <summary>마법진 배치 (static pure function, 기획 마법진 노트의 그림 규칙): 주문 룬을 세 층으로 놓음 — 가운데 핵심(맨 앞 룬), 확장 띠(나머지를 카테고리 무리로 맨 위에서 시계 방향), 장식(띠 룬 23개·톱니·보석, 모든 마법진이 같음). 룬 차례는 카테고리(원소 → 대상 → 형태 → 물리 → 연산 → 시간) → 단계 → 룬 그림 차례, 원소가 둘 이상이면 같은 카테고리 안을 거꾸로 (높은 단계 먼저). 결합 룬은 재료를 맞붙은 원에 그림 (핵심이면 좌우·세모, 띠면 한 줄). 좌표는 마법진 단위 (가운데 0,0, 맨 바깥 반지름 198, y 위가 +, 각도는 맨 위에서 시계 방향 라디안). 크기 값은 모형 값 (기획 '배치 세부값' 미정). 룬 그림 경로 글자도 여기서 읽음</summary>
    public static class MagicCircleLayoutCalculator
    {
        /// <summary>맨 바깥 원 반지름 (그리기 칸·장 그림은 이 원을 칸 짧은 변에 맞춤)</summary>
        public const float Radius = 198f;

        /// <summary>장식 띠 룬 자리 수 (그림 있는 룬 23개)</summary>
        public const int BandCount = 23;

        /// <summary>가운데 겹원 안쪽 반지름 (낱개 핵심 룬의 틀)</summary>
        const float CoreRing = 43f;

        /// <summary>가운데 겹원 바깥 반지름</summary>
        const float CoreRingOuter = 47.5f;

        /// <summary>안쪽 원 반지름 (낱개 확장 룬 틀의 안쪽)</summary>
        const float InnerRing = 65f;

        /// <summary>확장 띠 반지름 (확장 룬 가운데)</summary>
        const float BandRadius = 102f;

        /// <summary>확장 룬 자리 반지름</summary>
        const float BandSeat = 20f;

        /// <summary>같은 카테고리 무리 안 룬 사이 길이</summary>
        const float GroupGap = 22f;

        /// <summary>낱개 핵심 룬 자리 반지름</summary>
        const float CoreSeat = 30f;

        /// <summary>결합 핵심 룬 재료 원 반지름</summary>
        const float CoreMember = 18.5f;

        /// <summary>룬이 하나뿐인 주문(룬 주문)의 가운데 배율</summary>
        const float SoloScale = 1.55f;

        /// <summary>홑줄 끝과 낱개 룬 가운데 사이</summary>
        const float LineEnd = 18.5f;

        /// <summary>홑줄 끝과 결합 룬 끝 사이</summary>
        const float LinePad = 4f;

        /// <summary>겹줄 살이 가운데 겹원 바깥에서 떨어진 거리</summary>
        const float SpokeStart = 3f;

        /// <summary>겹줄 살 두 줄 사이의 반</summary>
        const float SpokeHalf = 2.6f;

        /// <summary>무리 사이 점·보석 가운데 점 반지름</summary>
        const float DotRadius = 1.5f;

        /// <summary>낱개 핵심 룬 그림 배율 (자리 반지름 대비)</summary>
        const float CoreGlyph = 0.8f;

        /// <summary>나머지 룬 그림 배율 (자리 반지름 대비)</summary>
        const float SeatGlyph = 0.78f;

        /// <summary>장식 안쪽 원 반지름 (낱개 확장 룬 틀의 바깥)</summary>
        const float DecorInner = 142f;

        /// <summary>띠 안 원 반지름</summary>
        const float BandInner = 146f;

        /// <summary>띠 바깥 원 반지름</summary>
        const float BandOuter = 180f;

        /// <summary>띠 룬 가운데 반지름</summary>
        const float BandGlyphRadius = 163f;

        /// <summary>띠 룬 그림 배율</summary>
        const float BandGlyphScale = 10f;

        /// <summary>톱니 안쪽 반지름</summary>
        const float TeethInner = 184f;

        /// <summary>톱니 바깥 반지름</summary>
        const float TeethOuter = 194f;

        /// <summary>톱니 수</summary>
        const int TeethCount = 72;

        /// <summary>보석 반지름</summary>
        const float GemRadius = 5.5f;

        /// <summary>보석 수 (위에서 45도마다)</summary>
        const int GemCount = 8;

        /// <summary>결합 룬 재료를 풀어 볼 최대 깊이 (재료가 자기를 가리켜도 멈춤)</summary>
        const int MaxDepth = 4;

        /// <summary>띠 룬 사이 작은 마름모 (세로가 바깥을 향함)</summary>
        static readonly Vector2[] Diamond = { new(0f, 3f), new(2.2f, 0f), new(0f, -3f), new(-2.2f, 0f), new(0f, 3f) };

        /// <summary>룬 자리 하나 (배치하는 동안만 씀)</summary>
        sealed class Seat
        {
            /// <summary>주문 룬</summary>
            public RuneSO Rune;

            /// <summary>그리는 룬 (결합 룬이면 재료, 아니면 자기 하나)</summary>
            public List<RuneSO> Parts;

            /// <summary>핵심 자리인지</summary>
            public bool Core;

            /// <summary>재료 원 반지름 (낱개면 자리 반지름)</summary>
            public float SeatRadius;

            /// <summary>확장 띠를 따라 차지하는 길이의 반</summary>
            public float Extent;

            /// <summary>확장 띠 각도 (라디안, 맨 위에서 시계 방향)</summary>
            public float Angle;

            /// <summary>자리 가운데 (핵심은 0,0)</summary>
            public Vector2 Center;
        }

        #region Build - 주문 룬을 핵심·확장 띠에 놓고 칸·바탕 획을 만듦 (빈 칸은 건너뜀, 룬이 없으면 빈 배치)
        /// <param name="runes">주문 룬 (차례 상관없음)</param>
        public static MagicCircleSpec Build(IReadOnlyList<RuneSO> runes)
        {
            // 놓을 룬 (빈 칸 뺌)
            var sorted = new List<RuneSO>();
            if (runes != null)
                foreach (RuneSO rune in runes)
                    if (rune != null) sorted.Add(rune);
            if (sorted.Count == 0) return default;
            // 원소 룬 수
            int elements = 0;
            foreach (RuneSO rune in sorted)
                if (rune.Category == RuneCategory.Element) elements++;
            // 같은 카테고리 안 차례를 거꾸로 할지 (원소가 둘 이상)
            bool reverse = elements > 1;
            sorted.Sort((a, b) => Compare(a, b, reverse));
            // 가운데 배율 (룬이 하나뿐이면 크게)
            float coreScale = sorted.Count > 1 ? 1f : SoloScale;
            // 핵심 자리
            Seat core = MakeSeat(sorted[0], true, coreScale);
            // 확장 룬 자리 (차례대로)
            var band = new List<Seat>();
            for (int i = 1; i < sorted.Count; i++) band.Add(MakeSeat(sorted[i], false, 1f));
            // 카테고리 무리
            List<List<Seat>> groups = GroupsOf(band);
            // 무리 사이 점 각도
            List<float> dots = Lay(groups);
            // 칸, 바탕 획
            var slots = new List<MagicCircleSlotSpec>();
            var frame = new List<Vector2[]>();
            AddBase(groups, dots, coreScale, frame);
            AddSlots(core, coreScale, slots, frame);
            foreach (Seat seat in band) AddSlots(seat, coreScale, slots, frame);
            return new MagicCircleSpec(slots.ToArray(), frame.ToArray());
        }
        #endregion

        #region Decoration - 장식 획 (모든 마법진이 같음): 장식 안쪽 원·띠 안팎 원, 띠 룬 23개(윗변이 바깥, 그림 없는 자리는 비움)와 사이 마름모, 톱니 테두리와 안팎 원, 맨 바깥 원, 보석 8개
        /// <param name="runes">룬 전부 (띠 자리가 있는 그림 룬만 씀, 빈 칸은 건너뜀)</param>
        public static List<Vector2[]> Decoration(IReadOnlyList<RuneSO> runes)
        {
            // 장식 획
            var strokes = new List<Vector2[]> { Circle(Vector2.zero, DecorInner), Circle(Vector2.zero, BandInner), Circle(Vector2.zero, BandOuter) };
            // 띠 자리마다 룬 (없으면 null)
            var seats = new RuneSO[BandCount];
            if (runes != null)
                foreach (RuneSO rune in runes)
                    if (rune != null && rune.Band >= 0 && rune.Band < BandCount && rune.Strokes.Count > 0) seats[rune.Band] = rune;
            // 띠 자리 사이 각
            float step = 2f * Mathf.PI / BandCount;
            for (int i = 0; i < BandCount; i++)
            {
                // 이 자리 각, 다음 자리와 사이 각
                float a = i * step, b = a + step * 0.5f;
                if (seats[i] != null)
                    foreach (Vector2[] glyph in seats[i].Strokes) strokes.Add(Turn(glyph, BandGlyphScale, a, Polar(BandGlyphRadius, a)));
                strokes.Add(Turn(Diamond, 1f, b, Polar(BandGlyphRadius, b)));
            }
            strokes.Add(Circle(Vector2.zero, TeethInner));
            // 톱니 (안팎을 번갈아, 처음 점으로 닫음)
            var teeth = new Vector2[2 * TeethCount + 1];
            for (int i = 0; i < 2 * TeethCount; i++) teeth[i] = Polar(i % 2 == 0 ? TeethInner : TeethOuter, i * Mathf.PI / TeethCount);
            teeth[2 * TeethCount] = teeth[0];
            strokes.Add(teeth);
            strokes.Add(Circle(Vector2.zero, TeethOuter));
            strokes.Add(Circle(Vector2.zero, Radius));
            for (int k = 0; k < GemCount; k++)
            {
                // 보석 가운데
                Vector2 gem = Polar((TeethInner + TeethOuter) * 0.5f, k * 2f * Mathf.PI / GemCount);
                strokes.Add(Circle(gem, GemRadius));
                strokes.Add(Circle(gem, DotRadius));
            }
            return strokes;
        }
        #endregion

        #region Complete - 완성된 마법진 획: 장식 + 바탕 + 모든 칸의 룬 그림 (코덱스 장·메뉴 주문 도감 그림)
        /// <param name="spec">주문 배치</param>
        /// <param name="decoration">장식 획 (없으면 null)</param>
        public static List<Vector2[]> Complete(MagicCircleSpec spec, IReadOnlyList<Vector2[]> decoration)
        {
            // 완성 획
            var strokes = new List<Vector2[]>();
            if (decoration != null) strokes.AddRange(decoration);
            strokes.AddRange(spec.Frame);
            foreach (MagicCircleSlotSpec slot in spec.Slots) strokes.AddRange(slot.Template);
            return strokes;
        }
        #endregion

        #region ParseGlyph - 룬 그림 경로 글자(SVG path의 M·L·Z, 절대 좌표, y 아래가 +)를 획으로 (y를 뒤집어 위가 +. 점 2개 미만 획은 뺌, 모르는 글자를 만나면 거기서 멈춤)
        /// <param name="path">경로 글자 (비면 획 없음)</param>
        public static Vector2[][] ParseGlyph(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return Array.Empty<Vector2[]>();
            // 만든 획
            var strokes = new List<Vector2[]>();
            // 그리는 중인 획
            var current = new List<Vector2>();
            // 지금 획 첫 점 (Z로 닫을 때)
            Vector2 start = Vector2.zero;
            // 지금 명령 (M 다음 좌표는 L로 봄)
            char command = 'M';
            // 읽는 자리
            int index = 0;
            while (index < path.Length)
            {
                // 지금 글자
                char c = path[index];
                if (c == 'M' || c == 'L')
                {
                    command = c;
                    index++;
                    continue;
                }
                if (c == 'Z' || c == 'z')
                {
                    if (current.Count > 0) current.Add(start);
                    EndStroke(current, strokes);
                    command = 'M';
                    index++;
                    continue;
                }
                if (c == ',' || char.IsWhiteSpace(c))
                {
                    index++;
                    continue;
                }
                if (!ReadNumber(path, ref index, out float x)) break;
                while (index < path.Length && (path[index] == ',' || char.IsWhiteSpace(path[index]))) index++;
                if (!ReadNumber(path, ref index, out float y)) break;
                // 읽은 점 (위가 +)
                var point = new Vector2(x, -y);
                if (command == 'M')
                {
                    EndStroke(current, strokes);
                    start = point;
                    command = 'L';
                }
                current.Add(point);
            }
            EndStroke(current, strokes);
            return strokes.ToArray();
        }
        #endregion

        #region Polar - 반지름·각도(맨 위에서 시계 방향 라디안)의 점
        /// <param name="radius">반지름</param>
        /// <param name="angle">각도 (라디안)</param>
        public static Vector2 Polar(float radius, float angle) => new(radius * Mathf.Sin(angle), radius * Mathf.Cos(angle));
        #endregion

        #region Compare - 룬 차례: 카테고리 → 단계 → 룬 그림 차례 (거꾸로면 같은 카테고리 안만 거꾸로)
        /// <param name="a">룬</param>
        /// <param name="b">룬</param>
        /// <param name="reverse">같은 카테고리 안을 거꾸로 할지</param>
        static int Compare(RuneSO a, RuneSO b, bool reverse)
        {
            // 카테고리 차례
            int category = a.Category.CompareTo(b.Category);
            if (category != 0) return category;
            // 같은 카테고리 안 차례 (단계 → 룬 그림 차례)
            int inside = a.Tier != b.Tier ? a.Tier.CompareTo(b.Tier) : a.Order.CompareTo(b.Order);
            return reverse ? -inside : inside;
        }
        #endregion

        #region MakeSeat - 룬 자리 하나: 그리는 룬(결합 룬은 재료를 끝까지 풀어서), 재료 원 반지름, 확장 띠에서 차지하는 길이의 반
        /// <param name="rune">주문 룬</param>
        /// <param name="core">핵심 자리인지</param>
        /// <param name="coreScale">가운데 배율</param>
        static Seat MakeSeat(RuneSO rune, bool core, float coreScale)
        {
            // 그리는 룬
            var parts = new List<RuneSO>();
            Flatten(rune, parts, 0);
            // 재료 수, 재료 원 반지름
            int m = parts.Count;
            float r = core ? (m == 1 ? CoreSeat : CoreMember) * coreScale : BandSeat;
            return new Seat
            {
                Rune = rune,
                Parts = parts,
                Core = core,
                SeatRadius = r,
                Extent = core ? r : m * BandRadius * Mathf.Asin(r / BandRadius),
            };
        }
        #endregion

        #region Flatten - 결합 룬을 그리는 룬으로 풂 (에테르 = 빛 + 마나 → 불·전기·마나). 재료가 없거나 너무 깊으면 자기
        /// <param name="rune">풀 룬</param>
        /// <param name="parts">그리는 룬을 넣을 목록</param>
        /// <param name="depth">지금 깊이</param>
        static void Flatten(RuneSO rune, List<RuneSO> parts, int depth)
        {
            if (rune.Materials.Count == 0 || depth >= MaxDepth)
            {
                parts.Add(rune);
                return;
            }
            // 풀기 전 수 (재료가 다 비었으면 자기를 넣으려고)
            int before = parts.Count;
            foreach (RuneSO material in rune.Materials)
                if (material != null) Flatten(material, parts, depth + 1);
            if (parts.Count == before) parts.Add(rune);
        }
        #endregion

        #region GroupsOf - 확장 룬을 차례대로 이어진 같은 카테고리끼리 무리로
        /// <param name="band">확장 룬 자리 (차례대로)</param>
        static List<List<Seat>> GroupsOf(List<Seat> band)
        {
            // 무리
            var groups = new List<List<Seat>>();
            for (int i = 0; i < band.Count; i++)
            {
                if (i > 0 && band[i - 1].Rune.Category == band[i].Rune.Category) groups[groups.Count - 1].Add(band[i]);
                else groups.Add(new List<Seat> { band[i] });
            }
            return groups;
        }
        #endregion

        #region Lay - 확장 띠 배치: 첫 무리 가운데를 맨 위에 두고 시계 방향으로, 무리 안은 GroupGap 간격, 무리 사이는 똑같이. 무리 사이 점 각도를 돌려줌
        /// <param name="groups">카테고리 무리 (자리 각도·가운데를 채움)</param>
        static List<float> Lay(List<List<Seat>> groups)
        {
            // 무리 사이 점 각도
            var dots = new List<float>();
            // 무리 수
            int m = groups.Count;
            if (m == 0) return dots;
            // 무리 안 이웃 사이 각, 무리 폭(각), 폭 합
            var steps = new float[m][];
            var widths = new float[m];
            float total = 0f;
            for (int j = 0; j < m; j++)
            {
                // 이 무리
                List<Seat> group = groups[j];
                steps[j] = new float[group.Count - 1];
                for (int i = 1; i < group.Count; i++)
                {
                    steps[j][i - 1] = (group[i - 1].Extent + group[i].Extent + GroupGap) / BandRadius;
                    widths[j] += steps[j][i - 1];
                }
                total += widths[j];
            }
            // 무리 사이 각 (똑같이)
            float gap = (2f * Mathf.PI - total) / m;
            // 지금 각 (첫 무리 가운데가 맨 위)
            float a = -widths[0] * 0.5f;
            for (int j = 0; j < m; j++)
            {
                // 이 무리
                List<Seat> group = groups[j];
                for (int i = 0; i < group.Count; i++)
                {
                    if (i > 0) a += steps[j][i - 1];
                    group[i].Angle = a;
                    group[i].Center = Polar(BandRadius, a);
                }
                // 이 무리 끝 자리, 다음 무리 첫 자리
                Seat last = group[group.Count - 1], next = groups[(j + 1) % m][0];
                dots.Add(a + (gap + (last.Extent - next.Extent) / BandRadius) * 0.5f);
                a += gap;
            }
            return dots;
        }
        #endregion

        #region AddBase - 미리 그려진 바탕: 가운데 겹원, (확장 룬이 있으면) 안쪽 원·카테고리 첫 룬 쪽 겹줄 살·같은 카테고리 이웃 사이 홑줄·무리 사이 점
        /// <param name="groups">카테고리 무리 (배치 끝)</param>
        /// <param name="dots">무리 사이 점 각도</param>
        /// <param name="coreScale">가운데 배율</param>
        /// <param name="frame">바탕 획을 넣을 목록</param>
        static void AddBase(List<List<Seat>> groups, List<float> dots, float coreScale, List<Vector2[]> frame)
        {
            frame.Add(Circle(Vector2.zero, CoreRing * coreScale));
            frame.Add(Circle(Vector2.zero, CoreRingOuter * coreScale));
            if (groups.Count == 0) return;
            frame.Add(Circle(Vector2.zero, InnerRing));
            foreach (List<Seat> group in groups)
            {
                // 카테고리 첫 룬 각도
                float a = group[0].Angle;
                // 살과 수직인 반 간격
                Vector2 side = new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * SpokeHalf;
                // 살 안쪽·바깥 끝
                Vector2 from = Polar(CoreRingOuter + SpokeStart, a), to = Polar(InnerRing, a);
                frame.Add(new[] { from + side, to + side });
                frame.Add(new[] { from - side, to - side });
                for (int i = 1; i < group.Count; i++)
                    frame.Add(Arc(BandRadius, group[i - 1].Angle + LineGap(group[i - 1]) / BandRadius, group[i].Angle - LineGap(group[i]) / BandRadius));
            }
            foreach (float a in dots) frame.Add(Circle(Polar(BandRadius, a), DotRadius));
        }
        #endregion

        #region AddSlots - 룬 자리의 칸 (재료마다 하나): 가운데·배율·틀·룬 그림. 결합 룬은 재료 원도 바탕에 그림
        /// <param name="seat">룬 자리 (배치 끝)</param>
        /// <param name="coreScale">가운데 배율</param>
        /// <param name="slots">칸을 넣을 목록</param>
        /// <param name="frame">바탕 획을 넣을 목록</param>
        static void AddSlots(Seat seat, float coreScale, List<MagicCircleSlotSpec> slots, List<Vector2[]> frame)
        {
            // 재료 수, 재료 원 반지름
            int m = seat.Parts.Count;
            float r = seat.SeatRadius;
            // 룬 그림 배율
            float scale = r * (seat.Core && m == 1 ? CoreGlyph : SeatGlyph);
            for (int j = 0; j < m; j++)
            {
                // 이 칸 가운데
                Vector2 center = MemberCenter(seat, j);
                // 틀: 낱개 핵심 = 가운데 겹원 안, 낱개 확장 = 안쪽 원과 장식 안쪽 원 사이, 결합 재료 = 자기 원
                Vector2 frameCenter = m == 1 ? Vector2.zero : center;
                float inner = m == 1 && !seat.Core ? InnerRing : 0f;
                float outer = m > 1 ? r : seat.Core ? CoreRing * coreScale : DecorInner;
                slots.Add(new MagicCircleSlotSpec(seat.Parts[j], center, scale, frameCenter, inner, outer, Place(seat.Parts[j].Strokes, center, scale)));
                if (m > 1) frame.Add(Circle(center, r));
            }
        }
        #endregion

        #region MemberCenter - 재료 원 가운데: 낱개는 자리 가운데, 핵심은 둘이면 좌우·셋이면 세모(앞 둘이 밑변), 띠는 재료 차례대로 시계 방향 한 줄 (넷 이상 핵심은 둘레에 고르게)
        /// <param name="seat">룬 자리</param>
        /// <param name="j">재료 번호</param>
        static Vector2 MemberCenter(Seat seat, int j)
        {
            // 재료 수, 재료 원 반지름
            int m = seat.Parts.Count;
            float r = seat.SeatRadius;
            if (m == 1) return seat.Center;
            if (!seat.Core)
            {
                // 맞붙은 재료 사이 각
                float step = 2f * Mathf.Asin(r / BandRadius);
                return Polar(BandRadius, seat.Angle + (j - (m - 1) * 0.5f) * step);
            }
            if (m == 2) return seat.Center + new Vector2(j == 0 ? -r : r, 0f);
            if (m == 3)
            {
                // 세모 높이
                float h = Mathf.Sqrt(3f) * r;
                return seat.Center + (j == 0 ? new Vector2(-r, -h / 3f) : j == 1 ? new Vector2(r, -h / 3f) : new Vector2(0f, 2f * h / 3f));
            }
            return seat.Center + Polar(r / Mathf.Sin(Mathf.PI / m), j * 2f * Mathf.PI / m);
        }
        #endregion

        #region LineGap - 홑줄 끝이 룬 가운데에서 떨어지는 길이 (낱개 LineEnd, 결합은 끝에서 LinePad)
        /// <param name="seat">룬 자리</param>
        static float LineGap(Seat seat) => seat.Parts.Count == 1 ? LineEnd : seat.Extent + LinePad;
        #endregion

        #region Place - 룬 그림 획을 칸 가운데·배율로 옮김
        /// <param name="glyph">룬 그림 획 (y 위가 +)</param>
        /// <param name="center">칸 가운데</param>
        /// <param name="scale">배율</param>
        static Vector2[][] Place(IReadOnlyList<Vector2[]> glyph, Vector2 center, float scale)
        {
            // 옮긴 획
            var placed = new Vector2[glyph.Count][];
            for (int s = 0; s < glyph.Count; s++)
            {
                placed[s] = new Vector2[glyph[s].Length];
                for (int i = 0; i < glyph[s].Length; i++) placed[s][i] = center + glyph[s][i] * scale;
            }
            return placed;
        }
        #endregion

        #region Turn - 점을 배율만큼 키우고 시계 방향으로 돌려 옮김 (띠 룬·마름모)
        /// <param name="points">점</param>
        /// <param name="scale">배율</param>
        /// <param name="angle">돌릴 각 (라디안, 시계 방향)</param>
        /// <param name="offset">옮길 자리</param>
        static Vector2[] Turn(IReadOnlyList<Vector2> points, float scale, float angle, Vector2 offset)
        {
            // 돌림 값
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            // 돌린 점
            var turned = new Vector2[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                // 키운 점
                Vector2 p = points[i] * scale;
                turned[i] = offset + new Vector2(p.x * cos + p.y * sin, -p.x * sin + p.y * cos);
            }
            return turned;
        }
        #endregion

        #region Circle - 원 (맨 위에서 시계 방향, 처음 점으로 닫음. 점 수는 크기에 맞춰 12~96칸)
        /// <param name="center">가운데</param>
        /// <param name="radius">반지름</param>
        static Vector2[] Circle(Vector2 center, float radius)
        {
            // 칸 수
            int segments = Mathf.Clamp(Mathf.CeilToInt(radius * 0.6f), 12, 96);
            // 원 점
            var points = new Vector2[segments + 1];
            for (int i = 0; i <= segments; i++) points[i] = center + Polar(radius, i * 2f * Mathf.PI / segments);
            return points;
        }
        #endregion

        #region Arc - 원호 (시작 각에서 끝 각으로, 길이 4마다 점)
        /// <param name="radius">반지름</param>
        /// <param name="from">시작 각 (라디안)</param>
        /// <param name="to">끝 각 (라디안)</param>
        static Vector2[] Arc(float radius, float from, float to)
        {
            // 칸 수
            int segments = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(to - from) * radius / 4f));
            // 원호 점
            var points = new Vector2[segments + 1];
            for (int i = 0; i <= segments; i++) points[i] = Polar(radius, Mathf.Lerp(from, to, (float)i / segments));
            return points;
        }
        #endregion

        #region EndStroke - 그리던 획이 점 2개 이상이면 남기고 비움
        /// <param name="current">그리던 획</param>
        /// <param name="strokes">획을 넣을 목록</param>
        static void EndStroke(List<Vector2> current, List<Vector2[]> strokes)
        {
            if (current.Count >= 2) strokes.Add(current.ToArray());
            current.Clear();
        }
        #endregion

        #region ReadNumber - 수 하나를 읽고 자리를 옮김 (부호, 숫자, 점 하나까지. 못 읽으면 자리 그대로 false)
        /// <param name="text">글자</param>
        /// <param name="index">읽을 자리 (읽은 뒤로 옮김)</param>
        /// <param name="value">읽은 수</param>
        static bool ReadNumber(string text, ref int index, out float value)
        {
            // 수 시작 자리
            int begin = index;
            if (index < text.Length && (text[index] == '-' || text[index] == '+')) index++;
            // 숫자·점을 봤는지
            bool digits = false, dot = false;
            while (index < text.Length)
            {
                // 지금 글자
                char c = text[index];
                if (c >= '0' && c <= '9') digits = true;
                else if (c == '.' && !dot) dot = true;
                else break;
                index++;
            }
            if (digits && float.TryParse(text.Substring(begin, index - begin), NumberStyles.Float, CultureInfo.InvariantCulture, out value)) return true;
            index = begin;
            value = 0f;
            return false;
        }
        #endregion
    }
}
```

### `Assets/Scripts/Spell/SpellSlotJudgeCalculator.cs` (새 파일)

그은 획은 무게중심에 가장 가까운 칸으로. 칸에 쌓인 선: 틀(+ 여유 3)을 넘은 점이 있으면 `Crossed`, 룬 그림에서 배율 × 0.35보다 먼 점이 10% 넘으면 `Stray`, 룬 그림 점의 80%가 배율 × 0.2 안으로 덮이면 `Lit`, 아니면 `Pending` (선은 남음). 다시 뽑는 간격 배율 × 0.05. 허용 값은 임시.

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>칸 판정 결과</summary>
    public enum SpellSlotJudge
    {
        /// <summary>아직 덜 그림 (선은 그대로)</summary>
        Pending,

        /// <summary>룬이 켜짐 (80% 넘게 따라 그림)</summary>
        Lit,

        /// <summary>틀(원)을 넘음 (그 칸 선을 지움)</summary>
        Crossed,

        /// <summary>룬 그림에서 먼 선이 많음 (그 칸 선을 지움)</summary>
        Stray,
    }

    /// <summary>마법진 칸 판정 (static pure function): 그은 획은 무게중심에 가장 가까운 칸으로 감. 칸에 쌓인 선이 틀을 넘으면 Crossed, 룬 그림에서 먼 점이 많으면 Stray, 룬 그림 점의 80%가 가까이 덮이면 Lit, 아니면 Pending. 거리는 칸 룬 그림 배율 대비 (임시 값). 좌표는 마법진 단위</summary>
    public static class SpellSlotJudgeCalculator
    {
        /// <summary>틀 여유 (마법진 단위. 틀 선 굵기만큼은 봐줌)</summary>
        public const float FrameSlack = 3f;

        /// <summary>룬이 켜지는 덮인 비율</summary>
        public const float LitCoverage = 0.8f;

        /// <summary>다시 뽑는 점 간격 (룬 그림 배율 대비)</summary>
        const float StepRatio = 0.05f;

        /// <summary>룬 그림 점이 덮였다고 보는 거리 (룬 그림 배율 대비)</summary>
        const float HitRatio = 0.2f;

        /// <summary>그은 점이 룬 그림에서 멀다고 보는 거리 (룬 그림 배율 대비)</summary>
        const float StrayRatio = 0.35f;

        /// <summary>먼 점 비율이 이보다 크면 Stray</summary>
        const float StrayLimit = 0.1f;

        #region Nearest - 획 무게중심에 가장 가까운 칸 번호 (칸이나 점이 없으면 -1)
        /// <param name="spec">주문 배치</param>
        /// <param name="stroke">그은 획 (마법진 단위)</param>
        public static int Nearest(MagicCircleSpec spec, IReadOnlyList<Vector2> stroke)
        {
            if (stroke == null || stroke.Count == 0 || spec.Slots.Count == 0) return -1;
            // 무게중심
            Vector2 sum = Vector2.zero;
            foreach (Vector2 p in stroke) sum += p;
            Vector2 centroid = sum / stroke.Count;
            // 가장 가까운 칸, 그 거리 제곱
            int best = -1;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < spec.Slots.Count; i++)
            {
                // 이 칸까지 거리 제곱
                float distance = (spec.Slots[i].Center - centroid).sqrMagnitude;
                if (distance >= bestDistance) continue;
                best = i;
                bestDistance = distance;
            }
            return best;
        }
        #endregion

        #region Judge - 칸에 쌓인 선 판정: 틀을 넘은 점이 있으면 Crossed, 먼 점 비율이 한도를 넘으면 Stray, 덮인 비율이 80% 이상이면 Lit, 아니면 Pending (선이 없으면 Pending)
        /// <param name="slot">칸</param>
        /// <param name="strokes">그 칸에 쌓인 선 (마법진 단위)</param>
        public static SpellSlotJudge Judge(MagicCircleSlotSpec slot, IReadOnlyList<Vector2[]> strokes)
        {
            if (strokes == null || strokes.Count == 0) return SpellSlotJudge.Pending;
            foreach (Vector2[] stroke in strokes)
                foreach (Vector2 p in stroke)
                    if (!slot.IsInside(p, FrameSlack)) return SpellSlotJudge.Crossed;
            // 다시 뽑는 간격
            float step = StepRatio * slot.Scale;
            // 그은 점, 룬 그림 점
            List<Vector2> drawn = Sample(strokes, step);
            List<Vector2> template = Sample(slot.Template, step);
            if (drawn.Count == 0 || template.Count == 0) return SpellSlotJudge.Pending;
            // 덮였다고 보는 거리 제곱, 멀다고 보는 거리 제곱
            float hit = HitRatio * slot.Scale, stray = StrayRatio * slot.Scale;
            float hitSq = hit * hit, straySq = stray * stray;
            // 먼 그은 점 수
            int far = 0;
            foreach (Vector2 d in drawn)
                if (MinDistanceSq(d, template) > straySq) far++;
            if ((float)far / drawn.Count > StrayLimit) return SpellSlotJudge.Stray;
            // 덮인 룬 그림 점 수
            int covered = 0;
            foreach (Vector2 t in template)
                if (MinDistanceSq(t, drawn) <= hitSq) covered++;
            return (float)covered / template.Count >= LitCoverage ? SpellSlotJudge.Lit : SpellSlotJudge.Pending;
        }
        #endregion

        #region Sample - 획마다 길이 기준 간격으로 다시 뽑아 한 목록으로 (점 1개짜리 획은 그 점 하나)
        /// <param name="strokes">획</param>
        /// <param name="step">점 간격 (0보다 커야 함)</param>
        static List<Vector2> Sample(IReadOnlyList<Vector2[]> strokes, float step)
        {
            // 뽑은 점
            var points = new List<Vector2>();
            if (strokes == null || !(step > 0f)) return points;
            foreach (Vector2[] stroke in strokes)
            {
                if (stroke == null || stroke.Length == 0) continue;
                // 이 획 점 수
                int count = Mathf.Max(2, Mathf.CeilToInt(PathLength(stroke) / step) + 1);
                points.AddRange(Resample(stroke, count));
            }
            return points;
        }
        #endregion

        #region MinDistanceSq - 점에서 점 목록까지 가장 가까운 거리 제곱
        /// <param name="point">점</param>
        /// <param name="points">점 목록 (1개 이상)</param>
        static float MinDistanceSq(Vector2 point, List<Vector2> points)
        {
            // 지금까지 가장 가까운 거리 제곱
            float best = float.PositiveInfinity;
            foreach (Vector2 p in points)
            {
                // 이 점까지 거리 제곱
                float distance = (p - point).sqrMagnitude;
                if (distance < best) best = distance;
            }
            return best;
        }
        #endregion

        #region PathLength - 점 줄 길이 (null이면 0)
        /// <param name="points">점 줄</param>
        public static float PathLength(IReadOnlyList<Vector2> points)
        {
            if (points == null) return 0f;
            // 지금까지 길이
            float length = 0f;
            for (int i = 1; i < points.Count; i++) length += Vector2.Distance(points[i - 1], points[i]);
            return length;
        }
        #endregion

        #region Resample - 획 하나를 길이 기준 count개 점으로 다시 뽑음 (길이가 0이면 첫 점 count개)
        /// <param name="points">획 (점 1개 이상)</param>
        /// <param name="count">뽑을 점 수 (2 이상)</param>
        public static Vector2[] Resample(IReadOnlyList<Vector2> points, int count)
        {
            if (points == null || points.Count == 0) throw new ArgumentException("빈 획", nameof(points));
            if (count < 2) throw new ArgumentOutOfRangeException(nameof(count), count, "점 수는 2 이상");
            // 다시 뽑는 중인 점 (사이에 새 점을 끼워 넣음)
            var pts = new List<Vector2>(points);
            // 점 사이 간격
            float interval = PathLength(pts) / (count - 1);
            if (!(interval > 0f)) return Fill(pts[0], count);
            // 뽑은 점
            var result = new List<Vector2>(count) { pts[0] };
            // 마지막으로 뽑은 뒤 지난 길이
            float walked = 0f;
            Walk(pts, interval, ref walked, result);
            return Finish(result, pts[pts.Count - 1], count);
        }
        #endregion

        #region Walk - 점 줄을 따라가며 간격마다 점을 뽑아 넣음 (뽑은 자리를 줄에 끼워 거기서 다시 셈)
        /// <param name="pts">따라갈 점 줄 (뽑은 점이 끼워짐)</param>
        /// <param name="interval">점 사이 간격</param>
        /// <param name="walked">마지막으로 뽑은 뒤 지난 길이 (이어서 씀)</param>
        /// <param name="result">뽑은 점을 넣을 목록</param>
        static void Walk(List<Vector2> pts, float interval, ref float walked, List<Vector2> result)
        {
            for (int i = 1; i < pts.Count; i++)
            {
                // 이번 선분
                Vector2 a = pts[i - 1], b = pts[i];
                float d = Vector2.Distance(a, b);
                if (walked + d >= interval && d > 0f)
                {
                    // 간격이 차는 자리
                    Vector2 q = a + (interval - walked) / d * (b - a);
                    result.Add(q);
                    pts.Insert(i, q);
                    walked = 0f;
                }
                else
                {
                    walked += d;
                }
            }
        }
        #endregion

        #region Finish - 모자라면 마지막 점으로 채우고 넘치면 자름 (반올림 오차)
        /// <param name="result">뽑은 점</param>
        /// <param name="last">채울 점</param>
        /// <param name="count">점 수</param>
        static Vector2[] Finish(List<Vector2> result, Vector2 last, int count)
        {
            while (result.Count < count) result.Add(last);
            if (result.Count > count) result.RemoveRange(count, result.Count - count);
            return result.ToArray();
        }
        #endregion

        #region Fill - 같은 점 count개
        /// <param name="point">채울 점</param>
        /// <param name="count">점 수</param>
        static Vector2[] Fill(Vector2 point, int count)
        {
            // 같은 점 배열
            var result = new Vector2[count];
            for (int i = 0; i < count; i++) result[i] = point;
            return result;
        }
        #endregion
    }
}
```

### `Assets/Scripts/UI/Drawers/StrokeDrawer.cs`

**추가/변경 내용:**

1. `_fit` 필드 아래에 추가:

```csharp

        /// <summary>마법진 반지름 (0보다 크면 가운데 0,0·이 반지름 원을 칸 짧은 변에 맞춰 그림)</summary>
        float _radius;

        #region SetCircleStrokes - 마법진 단위 획을 바꾸고 다시 그림 (가운데 0,0·반지름 원이 칸 가운데·짧은 변에 맞음. 그림이 달라도 같은 배율)
        /// <param name="strokes">획 → 점 (마법진 단위, null이면 지움)</param>
        /// <param name="radius">칸 짧은 변의 반에 맞출 반지름</param>
        public void SetCircleStrokes(IEnumerable<IReadOnlyList<Vector2>> strokes, float radius)
        {
            SetStrokes(strokes, false);
            _radius = radius;
        }
        #endregion
```

2. `SetStrokes` 맨 앞 (`_strokes.Clear();` 위)에 `_radius = 0f;` 추가
3. `GetMapping` region 설명 → `GetMapping - 마법진이면 반지름 원을 칸 가운데·짧은 변에 맞추는 배율·이동, 맞춤이면 모든 점의 테두리 상자를 칸 가운데에 비율을 지켜 맞추는 배율·이동, 아니면 그대로`. `offset = Vector2.zero;` 아래 (`if (!_fit) return;` 위)에 추가:

```csharp
            if (_radius > 0f)
            {
                // 이 그래픽 칸
                Rect area = rectTransform.rect;
                scale = Mathf.Min(area.width, area.height) * 0.5f / _radius;
                offset = area.center;
                return;
            }
```

### `Assets/Scripts/Spell/Draw/SpellDrawView.cs` (전체 교체)

`_frame`(장식·바탕)·`_glyphs`(켜진 룬 그림) 더함, `_detail` 없앰. 그림 칸은 다 칸을 꽉 채움.

```csharp
using UnityEngine;
using UnityEngine.Localization.Components;

namespace Mage
{
    /// <summary>주문 그리기 칸 참조 (그리기 칸 루트. 책상·손에 든 코덱스 주문 연습과 숲 HUD가 같이 씀). 그림 칸은 다 칸을 꽉 채우고 마법진 단위(반지름 198)를 칸 짧은 변에 맞춤</summary>
    public sealed class SpellDrawView : MonoBehaviour
    {
        /// <summary>마법진 장식·바탕 (늘 보임. 인스펙터에서만 연결)</summary>
        [SerializeField] StrokeDrawer _frame;

        /// <summary>따라 그릴 룬 그림 (반투명 안내. 인스펙터에서만 연결)</summary>
        [SerializeField] StrokeDrawer _guide;

        /// <summary>켜진 룬 그림 (인스펙터에서만 연결)</summary>
        [SerializeField] StrokeDrawer _glyphs;

        /// <summary>그린 획 (인스펙터에서만 연결)</summary>
        [SerializeField] StrokeDrawer _ink;

        /// <summary>펜 점 (그리는 동안만 켬. 칸 가운데 기준. 인스펙터에서만 연결)</summary>
        [SerializeField] RectTransform _pen;

        /// <summary>양피지 그림판 (그리는 동안만 켬. 칸을 꽉 채움. 안 보이게 두려면 비움. 인스펙터에서만 연결)</summary>
        [SerializeField] GameObject _board;

        /// <summary>칸 판정·완성·취소·갈무리 글 (키는 컨트롤러가 넣음. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _result;

        /// <summary>안내 글 (주문 선택 전 Cast/cast.select, 고른 뒤 Cast/cast.hint. 키는 컨트롤러가 넣음. 인스펙터에서만 연결)</summary>
        [SerializeField] LocalizeStringEvent _hint;

        /// <summary>마법진 장식·바탕</summary>
        public StrokeDrawer Frame => _frame;

        /// <summary>따라 그릴 룬 그림</summary>
        public StrokeDrawer Guide => _guide;

        /// <summary>켜진 룬 그림</summary>
        public StrokeDrawer Glyphs => _glyphs;

        /// <summary>그린 획</summary>
        public StrokeDrawer Ink => _ink;

        /// <summary>펜 점</summary>
        public RectTransform Pen => _pen;

        /// <summary>양피지 그림판 (없으면 null)</summary>
        public GameObject Board => _board;

        /// <summary>칸 판정·완성·취소·갈무리 글</summary>
        public LocalizeStringEvent Result => _result;

        /// <summary>안내 글</summary>
        public LocalizeStringEvent Hint => _hint;
    }
}
```

### `Assets/Scripts/Spell/Draw/SpellDrawController.cs` (전체 교체)

- 주문 룬을 받으면(`Begin`) 마법진(장식 + 바탕)에 그 룬 그림을 반투명 안내로 깖. 주문 선택 전(`ShowEmpty`)은 장식만 + '주문을 선택하세요'
- 마법진 안을 좌클릭하면 그리기 시작 (커서 잠금, 펜은 누른 자리에서 마우스 이동량으로, 양피지 안에서만). 좌클릭을 누른 동안 선, 떼면 그 획의 칸을 바로 판정: 켜지면 룬 그림이 진하게 남고, 틀을 넘었거나 남는 선이면 그 칸 선을 지움. 다 켜지면 완성 → 커서를 되돌리고 할 일
- 우클릭: 선을 그었으면 룬 수 × 1초 갈무리, 아니면 그냥 취소. Esc·창(게임 시간이 멈춤)은 갈무리 없이 취소
- F·Space 입력은 안 씀 (`Player/Interact`·`Player/Cast` 없앰)

```csharp
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

namespace Mage
{
    /// <summary>주문 그리기 패드 (책상·손에 든 코덱스의 주문 연습·연구 따라 그리기. 숲 HUD는 갈무리 글만): 주문 룬을 받으면 마법진(장식·바탕)에 그 룬을 반투명 안내로 깔고, 마법진 안을 좌클릭하면 그리기 시작 (커서 잠금, 펜은 누른 자리에서 마우스 이동량으로 움직임, 양피지 안에서만). 좌클릭을 누른 동안 선을 긋고, 떼면 그 획에 가장 가까운 칸을 바로 판정 (SpellSlotJudgeCalculator): 켜지면 그 룬 그림이 진하게 남고, 틀(원)을 넘었거나 남는 선이 있으면 그 칸 선을 지움. 모든 칸이 켜지면 완성 (커서를 되돌리고 할 일). 우클릭은 취소: 선을 그었으면 룬 수 × 1초 갈무리 (아무것도 못 함), 아니면 그냥 취소. Esc·창(게임 시간이 멈춤)은 갈무리 없이 취소. 결과 글·갈무리 시간은 게임 시간 (일시정지 중엔 멈춤)</summary>
    public sealed class SpellDrawController : MonoBehaviour
    {
        /// <summary>그리기 시작·선 긋기 입력 액션 경로 (전역 액션, 왼쪽 버튼)</summary>
        const string PenActionPath = "Player/Attack";

        /// <summary>취소 입력 액션 경로 (전역 액션, 오른쪽 버튼)</summary>
        const string CancelActionPath = "Player/CancelCast";

        /// <summary>펜을 움직일 입력 액션 경로 (전역 액션, 마우스 이동량)</summary>
        const string LookActionPath = "Player/Look";

        /// <summary>이보다 가까운 점은 안 넣음 (마법진 단위. 점 수를 줄이려고)</summary>
        const float MinPointGap = 1.5f;

        /// <summary>펜이 칸 가장자리에서 떨어져 있는 거리 (칸 단위)</summary>
        const float PenMargin = 8f;

        /// <summary>룬 하나당 갈무리 시간 (초). 룬 주문 1초, 2룬 마법 2초 …</summary>
        public const float RecoverSecondsPerRune = 1f;

        /// <summary>안내 글: 주문 선택 전</summary>
        const string SelectKey = "cast.select";

        /// <summary>안내 글: 주문을 고른 뒤 (그리기 시작·취소 방법)</summary>
        const string HintKey = "cast.hint";

        /// <summary>룬이 켜짐 ({0} 룬 이름, {1} 켜진 칸 수, {2} 칸 수)</summary>
        const string LitKey = "cast.slot.lit";

        /// <summary>틀을 넘어 그 칸 선을 지움 ({0} 룬 이름)</summary>
        const string CrossKey = "cast.slot.cross";

        /// <summary>남는 선이 있어 그 칸 선을 지움 ({0} 룬 이름)</summary>
        const string ExtraKey = "cast.slot.extra";

        /// <summary>완성 ({0} 주문 이름)</summary>
        const string CompleteKey = "cast.result.complete";

        /// <summary>취소 (갈무리 없음)</summary>
        const string CanceledKey = "cast.result.canceled";

        /// <summary>갈무리 중 글 키 ({0} 남은 초)</summary>
        const string RecoverKey = "cast.recover";

        /// <summary>주문 그리기 문구 테이블</summary>
        static readonly TableReference Table = "Cast";

        /// <summary>같은 칸의 참조 (인스펙터에서만 연결)</summary>
        [SerializeField] SpellDrawView _view;

        /// <summary>펜 속도 (마우스 화면 픽셀 1당 펜 화면 픽셀)</summary>
        [SerializeField, Min(0.1f)] float _penSpeed = 1f;

        /// <summary>안내 글을 보일지 (책상·손 코덱스는 켬, 숲 HUD는 끔)</summary>
        [SerializeField] bool _showHint = true;

        /// <summary>결과 글을 보이는 시간 (초, 게임 시간). 0이면 다음 글까지 남김 (코덱스). 숲은 1.4</summary>
        [SerializeField, Min(0f)] float _resultSeconds;

        /// <summary>칸마다 쌓인 선 (마법진 단위, 켜진 칸은 비움)</summary>
        readonly List<List<Vector2[]>> _slotStrokes = new();

        /// <summary>칸 모서리 월드 좌표 (펜 속도 계산에 다시 씀)</summary>
        readonly Vector3[] _corners = new Vector3[4];

        /// <summary>마법진 장식 획 (코덱스가 넘김. 없으면 빔)</summary>
        IReadOnlyList<Vector2[]> _decoration = Array.Empty<Vector2[]>();

        /// <summary>받은 주문 룬 (Begin ~ ShowEmpty·End. 없으면 null)</summary>
        IReadOnlyList<RuneSO> _runes;

        /// <summary>받은 주문 배치</summary>
        MagicCircleSpec _spec;

        /// <summary>칸마다 켜졌는지</summary>
        bool[] _lit = Array.Empty<bool>();

        /// <summary>켜진 칸 수</summary>
        int _litCount;

        /// <summary>받은 주문 이름 (완성 글)</summary>
        string _name = string.Empty;

        /// <summary>완성 뒤 할 일</summary>
        Action _onCompleted;

        /// <summary>그리기를 시작해도 되는지 묻는 함수 (넘기는 중·조준 중 같은 때 막음). 없으면 null (늘 됨)</summary>
        Func<bool> _canStart;

        /// <summary>그리는 중인 획 (마법진 단위). 없으면 null</summary>
        List<Vector2> _stroke;

        /// <summary>이번 그리기에서 선을 그었는지 (우클릭 취소 갈무리)</summary>
        bool _drew;

        /// <summary>그리는 중인지 (좌클릭으로 시작한 때부터 완성·취소까지)</summary>
        bool _casting;

        /// <summary>좌클릭을 누르고 있는지 (선을 긋는 중)</summary>
        bool _penDown;

        /// <summary>펜 자리 (칸 가운데 기준, 칸 단위)</summary>
        Vector2 _pen;

        /// <summary>칸 단위 1당 화면 픽셀 (그리기를 시작할 때 잼. 월드 캔버스도 마우스 1픽셀 = 펜 1픽셀이 되게)</summary>
        float _pixelsPerUnit = 1f;

        /// <summary>갈무리 남은 시간 (초, 게임 시간). 0이면 갈무리 아님</summary>
        float _lockLeft;

        /// <summary>갈무리 글에 마지막으로 넣은 남은 시간 (0.1초 단위, 바뀔 때만 글을 다시 씀)</summary>
        int _lockShown = -1;

        /// <summary>결과 글을 지울 때까지 (초, 게임 시간. 0이면 안 지움)</summary>
        float _resultLeft;

        /// <summary>그리기를 시작하기 전 커서 잠금 상태</summary>
        CursorLockMode _prevCursor;

        /// <summary>그리기를 시작한 포인터의 화면 위치 (끝나면 되돌림)</summary>
        Vector2? _pointerBefore;

        /// <summary>커서를 푼 뒤 포인터를 되돌릴 차례인지 (푼 프레임엔 유니티가 포인터를 가운데에 두어서 다음 프레임에 되돌림)</summary>
        bool _restorePending;

        /// <summary>그리는 동안 이 캔버스 포인터 입력(UI 클릭)을 꺼 뒀는지</summary>
        bool _raycasterOff;

        /// <summary>입력을 구독했는지</summary>
        bool _subscribed;

        /// <summary>이 칸이 든 맨 위 캔버스 (펜 속도·포인터 자리 계산)</summary>
        Canvas _canvas;

        /// <summary>이 칸이 든 캔버스의 UI 클릭 검출 (그리는 동안엔 꺼서 커서 자리의 버튼이 눌리지 않게)</summary>
        GraphicRaycaster _raycaster;

        /// <summary>그리기 시작·선 긋기 입력. 없으면 null (Awake에서 에러 로그)</summary>
        InputAction _penAction;

        /// <summary>취소 입력</summary>
        InputAction _cancelAction;

        /// <summary>펜 이동 입력 (마우스 이동량)</summary>
        InputAction _lookAction;

        /// <summary>갈무리가 시작됨 (갈무리 초)</summary>
        public event Action<float> Locked;

        /// <summary>갈무리가 끝남</summary>
        public event Action Unlocked;

        /// <summary>주문을 받은 중인지 (Begin ~ ShowEmpty·End)</summary>
        public bool IsActive => _runes != null;

        /// <summary>그리는 중인지</summary>
        public bool IsCasting => _casting;

        /// <summary>갈무리 중인지 (아무것도 못 함)</summary>
        public bool IsLocked => _lockLeft > 0f;

        #region Awake - 연결 확인, 입력 액션·캔버스 찾기, 빈 칸으로
        void Awake()
        {
            if (_view == null || _view.Frame == null || _view.Guide == null || _view.Glyphs == null || _view.Ink == null || _view.Result == null || _view.Hint == null)
                Debug.LogError("[Draw] SpellDrawView·그림 칸·글자 연결 안 됨", this);
            _penAction = FindAction(PenActionPath);
            _cancelAction = FindAction(CancelActionPath);
            _lookAction = FindAction(LookActionPath);
            Canvas canvas = GetComponentInParent<Canvas>();
            _canvas = canvas != null ? canvas.rootCanvas : null;
            _raycaster = GetComponentInParent<GraphicRaycaster>();
            ClearRunes();
        }
        #endregion

        #region FindAction - 전역 입력 액션 찾기. 없으면 에러 로그 후 null
        /// <param name="path">액션 경로 (묶음/이름)</param>
        static InputAction FindAction(string path)
        {
            // 찾은 액션 (없으면 null)
            var action = InputSystem.actions.FindAction(path);
            if (action == null) Debug.LogError($"[Draw] {path} 액션 없음");
            return action;
        }
        #endregion

        #region OnDisable - 꺼지면 그리기를 끝냄 (입력 구독 해제)
        void OnDisable() => End();
        #endregion

        #region SetDecoration - 마법진 장식 획을 정함 (코덱스 표지를 채울 때. 주문이 없으면 장식만 보임)
        /// <param name="decoration">장식 획 (마법진 단위, 없으면 null)</param>
        public void SetDecoration(IReadOnlyList<Vector2[]> decoration)
        {
            _decoration = decoration ?? Array.Empty<Vector2[]>();
            RefreshFrame();
        }
        #endregion

        #region Begin - 주문 받기: 마법진 장식·바탕에 그 룬을 반투명 안내로 깔고 입력을 구독, 선·켜진 룬·결과 글을 비움 (다시 부르면 처음부터. 갈무리는 그대로 이어짐)
        /// <param name="runes">주문 룬 (룬 주문이면 하나)</param>
        /// <param name="name">주문 이름 (지금 언어, 완성 글)</param>
        /// <param name="onCompleted">완성 뒤 할 일 (없으면 null)</param>
        /// <param name="canStart">그리기를 시작해도 되는지 묻는 함수 (없으면 null: 늘 됨)</param>
        public void Begin(IReadOnlyList<RuneSO> runes, string name, Action onCompleted, Func<bool> canStart = null)
        {
            if (runes == null) throw new ArgumentNullException(nameof(runes));
            if (_casting) EndCasting();
            _runes = runes;
            _name = name ?? string.Empty;
            _onCompleted = onCompleted;
            _canStart = canStart;
            _spec = MagicCircleLayoutCalculator.Build(runes);
            ResetSlots();
            Subscribe(true);
            RefreshFrame();
            if (_view == null) return;
            _view.Guide.SetCircleStrokes(Templates(false), MagicCircleLayoutCalculator.Radius);
            if (IsLocked) return;
            _resultLeft = 0f;
            _view.Result.gameObject.SetActive(false);
            ShowHint(HintKey);
        }
        #endregion

        #region ShowEmpty - 주문 선택 전 화면: 주문을 놓고 장식만 보임, "주문을 선택하세요" 안내 (갈무리는 그대로 이어짐)
        public void ShowEmpty()
        {
            if (_casting) EndCasting();
            ClearRunes();
        }
        #endregion

        #region End - 그리기 끝: 입력 구독 해제, 그리기·갈무리를 조용히 끝내고 포인터 되돌리기 대기·주문·선을 비움 (여러 번 불려도 됨, Awake 전에도 됨)
        public void End()
        {
            if (_casting) EndCasting();
            _restorePending = false;
            _lockLeft = 0f;
            ClearRunes();
        }
        #endregion

        #region CancelCast - 직접 취소 (Esc·창이 떠서 게임 시간이 멈춤): 갈무리 없이 그리기를 끝내고 선·켜진 룬을 비움
        public void CancelCast()
        {
            if (!_casting) return;
            EndCasting();
            ResetSlots();
            ShowResult(CanceledKey);
        }
        #endregion

        #region Recover - 갈무리: 룬 수 × 1초 동안 아무것도 못 함 (0 이하면 무시)
        /// <param name="runeCount">취소한 마법의 룬 수</param>
        public void Recover(int runeCount) => Lock(runeCount * RecoverSecondsPerRune);
        #endregion

        #region Lock - 갈무리 시작: 새 그리기를 막고 "갈무리 중 · N초"를 보임, 끝날 때까지 시작·끝을 알림
        /// <param name="seconds">갈무리 초 (0 이하면 무시)</param>
        public void Lock(float seconds)
        {
            if (seconds <= 0f) return;
            _lockLeft = seconds;
            _lockShown = -1;
            _resultLeft = 0f;
            ShowLockText();
            Locked?.Invoke(seconds);
        }
        #endregion

        #region Update - 포인터 되돌리기 확인. 그리는 중이면 (게임 시간이 멈췄으면 취소) 펜 이동. 갈무리·결과 글 시간 (게임 시간)
        void Update()
        {
            UpdateRestore();
            if (_casting && Time.timeScale <= 0f) CancelCast();
            if (_casting) UpdatePen();
            // 이번 프레임 게임 시간 (초). 일시정지 중엔 0
            float dt = Time.deltaTime;
            UpdateLock(dt);
            UpdateResult(dt);
        }
        #endregion

        #region UpdateRestore - 커서를 푼 다음 프레임에 포인터를 그리기 시작한 자리로 되돌림 (그 사이 다시 잠겼으면 안 함)
        void UpdateRestore()
        {
            if (!_restorePending) return;
            _restorePending = false;
            if (_pointerBefore.HasValue && Mouse.current != null && Cursor.lockState != CursorLockMode.Locked)
                Mouse.current.WarpCursorPosition(_pointerBefore.Value);
        }
        #endregion

        #region UpdatePen - 마우스 이동량으로 펜을 옮기고 칸(양피지) 안으로 자름. 선을 긋는 중이면 점을 더함
        void UpdatePen()
        {
            if (_lookAction == null) return;
            // 이번 프레임 펜 이동 (칸 단위)
            Vector2 delta = _lookAction.ReadValue<Vector2>() * (_penSpeed / _pixelsPerUnit);
            if (delta == Vector2.zero) return;
            _pen = ClampPen(_pen + delta);
            if (_view != null && _view.Pen != null) _view.Pen.anchoredPosition = _pen;
            if (_penDown) PenMove(ToCircle(_pen));
        }
        #endregion

        #region UpdateLock - 갈무리 시간을 줄이고 글을 갱신. 끝나면 글을 지우고 알림
        /// <param name="dt">프레임 시간 (초)</param>
        void UpdateLock(float dt)
        {
            if (_lockLeft <= 0f) return;
            _lockLeft -= dt;
            if (_lockLeft <= 0f)
            {
                _lockLeft = 0f;
                HideResult();
                Unlocked?.Invoke();
                return;
            }
            ShowLockText();
        }
        #endregion

        #region UpdateResult - 결과 글을 보인 지 정한 시간이 지났으면 지움 (정한 시간이 0이면 안 지움)
        /// <param name="dt">프레임 시간 (초)</param>
        void UpdateResult(float dt)
        {
            if (_resultLeft <= 0f) return;
            _resultLeft -= dt;
            if (_resultLeft > 0f) return;
            _resultLeft = 0f;
            HideResult();
        }
        #endregion

        #region Subscribe - 입력 구독·해제 (그리기 시작·선 긋기, 취소). 이미 그 상태면 그대로
        /// <param name="on">구독할지 (false면 해제)</param>
        void Subscribe(bool on)
        {
            if (_subscribed == on) return;
            _subscribed = on;
            if (_penAction != null)
            {
                if (on)
                {
                    _penAction.performed += OnPenPressed;
                    _penAction.canceled += OnPenReleased;
                }
                else
                {
                    _penAction.performed -= OnPenPressed;
                    _penAction.canceled -= OnPenReleased;
                }
            }
            if (_cancelAction != null)
            {
                if (on) _cancelAction.performed += OnCancelPressed;
                else _cancelAction.performed -= OnCancelPressed;
            }
        }
        #endregion

        #region OnPenPressed - 좌클릭: 그리는 중이면 펜 자리에서 새 획. 아니면 주문을 받았고 갈무리 중이 아니고 시작을 막지 않았을 때, 포인터가 마법진 안이면 그 자리에서 그리기 시작 + 새 획
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnPenPressed(InputAction.CallbackContext context)
        {
            if (!_casting)
            {
                if (!IsActive || IsLocked || (_canStart != null && !_canStart())) return;
                if (!TryPointer(out Vector2 screen, out Vector2 local)) return;
                StartCast(screen, local);
            }
            _penDown = true;
            BeginStroke(ToCircle(_pen));
        }
        #endregion

        #region OnPenReleased - 좌클릭을 뗌: 그리던 획을 끝내고 그 칸을 판정
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnPenReleased(InputAction.CallbackContext context)
        {
            if (!_casting || !_penDown) return;
            _penDown = false;
            EndStroke();
        }
        #endregion

        #region OnCancelPressed - 우클릭: 그리는 중이면 취소 (선을 그었으면 갈무리)
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnCancelPressed(InputAction.CallbackContext context)
        {
            if (_casting) CancelRecover();
        }
        #endregion

        #region TryPointer - 보이는 포인터가 마법진 안이면 그 화면 위치·칸 좌표 (커서가 잠겼거나 마우스가 없거나 마법진 밖이면 false)
        /// <param name="screen">포인터 화면 위치</param>
        /// <param name="local">칸 좌표</param>
        bool TryPointer(out Vector2 screen, out Vector2 local)
        {
            screen = default;
            local = default;
            if (Cursor.lockState == CursorLockMode.Locked || Mouse.current == null) return false;
            screen = Mouse.current.position.ReadValue();
            // 월드 캔버스면 그 카메라 (오버레이면 없음)
            Camera cam = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screen, cam, out local)) return false;
            return ToCircle(local).magnitude <= MagicCircleLayoutCalculator.Radius;
        }
        #endregion

        #region StartCast - 그리기 시작: 앞 결과·선·켜진 룬을 지우고 양피지·펜 점을 켬(펜은 누른 자리), 커서를 잠금
        /// <param name="screen">누른 포인터 화면 위치 (끝나면 되돌림)</param>
        /// <param name="local">누른 자리 (칸 좌표)</param>
        void StartCast(Vector2 screen, Vector2 local)
        {
            _casting = true;
            _penDown = false;
            _drew = false;
            ResetSlots();
            _resultLeft = 0f;
            _pixelsPerUnit = PixelsPerUnit();
            _pointerBefore = screen;
            _pen = ClampPen(local);
            if (_view != null)
            {
                _view.Result.gameObject.SetActive(false);
                _view.Hint.gameObject.SetActive(false);
                if (_view.Board != null) _view.Board.SetActive(true);
                if (_view.Pen != null)
                {
                    _view.Pen.anchoredPosition = _pen;
                    _view.Pen.gameObject.SetActive(true);
                }
            }
            LockCursor();
        }
        #endregion

        #region EndCasting - 그리기 끝: 그리던 획·양피지·펜 점을 끄고 커서·UI 클릭을 되돌림 (선·켜진 룬·결과 글은 부른 쪽이 정함)
        void EndCasting()
        {
            _casting = false;
            _penDown = false;
            _stroke = null;
            if (_view != null)
            {
                if (_view.Board != null) _view.Board.SetActive(false);
                if (_view.Pen != null) _view.Pen.gameObject.SetActive(false);
            }
            RefreshInk();
            UnlockCursor();
        }
        #endregion

        #region CancelRecover - 우클릭 취소: 그리기를 끝내고 선·켜진 룬을 비움. 선을 그었으면 주문 룬 수 × 1초 갈무리, 아니면 "취소"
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
        }
        #endregion

        #region Complete - 모든 칸이 켜짐: 그리기를 끝내고(켜진 룬은 다음 그리기까지 남김) "{이름} 완성"을 보인 뒤 할 일
        void Complete()
        {
            // 완성 뒤 할 일 (그 안에서 다시 Begin해도 되게 먼저 꺼냄)
            Action done = _onCompleted;
            EndCasting();
            ShowResult(CompleteKey, _name);
            done?.Invoke();
        }
        #endregion

        #region ClampPen - 펜 자리를 칸 안으로 자름 (가장자리 여백)
        /// <param name="pen">펜 자리 (칸 좌표)</param>
        Vector2 ClampPen(Vector2 pen)
        {
            // 칸 크기
            Rect area = ((RectTransform)transform).rect;
            return new Vector2(
                Mathf.Clamp(pen.x, area.xMin + PenMargin, area.xMax - PenMargin),
                Mathf.Clamp(pen.y, area.yMin + PenMargin, area.yMax - PenMargin));
        }
        #endregion

        #region ToCircle - 칸 좌표를 마법진 단위로 (칸 가운데 0,0, 짧은 변의 반 = 반지름 198)
        /// <param name="local">칸 좌표</param>
        Vector2 ToCircle(Vector2 local)
        {
            // 칸 크기
            Rect area = ((RectTransform)transform).rect;
            // 칸 짧은 변의 반
            float half = Mathf.Min(area.width, area.height) * 0.5f;
            return half > 0f ? (local - area.center) * (MagicCircleLayoutCalculator.Radius / half) : Vector2.zero;
        }
        #endregion

        #region LockCursor - 커서를 잠그고(펜은 마우스 이동량으로 움직임) 이 캔버스의 UI 클릭을 꺼 둠 (커서 자리의 버튼이 눌리지 않게). 되돌리기 대기 중이었으면 취소
        void LockCursor()
        {
            _restorePending = false;
            _prevCursor = Cursor.lockState;
            Cursor.lockState = CursorLockMode.Locked;
            if (_raycaster != null && _raycaster.enabled)
            {
                _raycaster.enabled = false;
                _raycasterOff = true;
            }
        }
        #endregion

        #region UnlockCursor - 커서·UI 클릭을 되돌림. 커서는 우리가 잠근 그대로일 때만 (그 사이 일시정지가 풀었으면 건드리지 않음). 그리기 시작한 포인터 자리로 되돌릴 차례를 받음
        void UnlockCursor()
        {
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Cursor.lockState = _prevCursor;
                _restorePending = _pointerBefore.HasValue;
            }
            if (_raycasterOff && _raycaster != null) _raycaster.enabled = true;
            _raycasterOff = false;
        }
        #endregion

        #region PixelsPerUnit - 이 칸의 화면 픽셀 폭 / 칸 단위 폭 (오버레이 캔버스면 배율, 월드 캔버스면 카메라에 비친 크기)
        float PixelsPerUnit()
        {
            // 이 칸
            var rect = (RectTransform)transform;
            if (_canvas == null || rect.rect.width <= 0f) return 1f;
            // 월드 좌표를 화면에 옮길 카메라 (오버레이면 없음)
            Camera cam = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            rect.GetWorldCorners(_corners);
            // 왼쪽 아래~오른쪽 아래 화면 픽셀 거리
            float pixels = Vector2.Distance(RectTransformUtility.WorldToScreenPoint(cam, _corners[0]), RectTransformUtility.WorldToScreenPoint(cam, _corners[3]));
            return pixels > 0.01f ? pixels / rect.rect.width : 1f;
        }
        #endregion

        #region BeginStroke - 새 획 시작 (앞 획은 끝냄)
        /// <param name="point">마법진 단위 점</param>
        void BeginStroke(Vector2 point)
        {
            EndStroke();
            _stroke = new List<Vector2> { point };
            RefreshInk();
        }
        #endregion

        #region PenMove - 그리는 중이면 점을 더함 (앞 점과 너무 가까우면 뺌)
        /// <param name="point">마법진 단위 점</param>
        void PenMove(Vector2 point)
        {
            if (_stroke == null) return;
            if ((point - _stroke[_stroke.Count - 1]).sqrMagnitude < MinPointGap * MinPointGap) return;
            _stroke.Add(point);
            RefreshInk();
        }
        #endregion

        #region EndStroke - 그리던 획을 끝냄: 점 2개 이상이면 그 획에 가장 가까운 칸에 넣고 판정
        void EndStroke()
        {
            if (_stroke == null) return;
            // 끝난 획 (점 2개 미만이면 버림)
            Vector2[] stroke = _stroke.Count >= 2 ? _stroke.ToArray() : null;
            _stroke = null;
            if (stroke != null)
            {
                _drew = true;
                JudgeStroke(stroke);
            }
            RefreshInk();
        }
        #endregion

        #region JudgeStroke - 획을 가장 가까운 칸에 넣고 그 칸을 판정 (켜진 칸이면 버림): 켜지면 룬 그림을 남기고 다 켜졌으면 완성, 틀을 넘었거나 남는 선이 있으면 그 칸 선을 지움
        /// <param name="stroke">끝난 획 (마법진 단위)</param>
        void JudgeStroke(Vector2[] stroke)
        {
            // 넣을 칸
            int index = SpellSlotJudgeCalculator.Nearest(_spec, stroke);
            if (index < 0 || _lit[index]) return;
            _slotStrokes[index].Add(stroke);
            // 그 칸
            MagicCircleSlotSpec slot = _spec.Slots[index];
            // 판정
            SpellSlotJudge judge = SpellSlotJudgeCalculator.Judge(slot, _slotStrokes[index]);
            if (judge == SpellSlotJudge.Pending) return;
            _slotStrokes[index].Clear();
            // 룬 이름 (지금 언어)
            string rune = slot.Rune.Name.GetLocalizedString();
            if (judge != SpellSlotJudge.Lit)
            {
                ShowResult(judge == SpellSlotJudge.Crossed ? CrossKey : ExtraKey, rune);
                return;
            }
            _lit[index] = true;
            _litCount++;
            RefreshGlyphs();
            if (_litCount == _lit.Length) Complete();
            else ShowResult(LitKey, rune, _litCount, _lit.Length);
        }
        #endregion

        #region ClearRunes - 주문을 놓음: 입력 구독 해제, 배치·선·켜진 룬을 비우고 장식만 보임, "주문을 선택하세요" 안내 (갈무리 중이면 갈무리 글은 그대로)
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
            if (IsLocked) return;
            _resultLeft = 0f;
            if (_view.Result != null) _view.Result.gameObject.SetActive(false);
            ShowHint(SelectKey);
        }
        #endregion

        #region ResetSlots - 칸마다 선·켜짐을 지금 배치에 맞춰 비우고 선·켜진 룬 그림을 지움
        void ResetSlots()
        {
            // 칸 수
            int count = _spec.Slots.Count;
            _slotStrokes.Clear();
            for (int i = 0; i < count; i++) _slotStrokes.Add(new List<Vector2[]>());
            _lit = new bool[count];
            _litCount = 0;
            _stroke = null;
            RefreshGlyphs();
            RefreshInk();
        }
        #endregion

        #region Templates - 칸 룬 그림 획을 모음 (켜진 칸만 또는 전부)
        /// <param name="litOnly">켜진 칸만 모을지</param>
        List<Vector2[]> Templates(bool litOnly)
        {
            // 모은 획
            var strokes = new List<Vector2[]>();
            for (int i = 0; i < _spec.Slots.Count; i++)
                if (!litOnly || (i < _lit.Length && _lit[i])) strokes.AddRange(_spec.Slots[i].Template);
            return strokes;
        }
        #endregion

        #region RefreshFrame - 장식 + 받은 주문 바탕을 그림
        void RefreshFrame()
        {
            if (_view == null || _view.Frame == null) return;
            // 그릴 획 (장식 + 바탕)
            var strokes = new List<Vector2[]>(_decoration);
            strokes.AddRange(_spec.Frame);
            _view.Frame.SetCircleStrokes(strokes, MagicCircleLayoutCalculator.Radius);
        }
        #endregion

        #region RefreshGlyphs - 켜진 칸의 룬 그림을 진하게 그림
        void RefreshGlyphs()
        {
            if (_view == null || _view.Glyphs == null) return;
            _view.Glyphs.SetCircleStrokes(Templates(true), MagicCircleLayoutCalculator.Radius);
        }
        #endregion

        #region RefreshInk - 칸마다 쌓인 선과 그리는 중인 획을 다시 그림
        void RefreshInk()
        {
            if (_view == null || _view.Ink == null) return;
            // 그릴 획 전부
            var all = new List<IReadOnlyList<Vector2>>();
            foreach (List<Vector2[]> strokes in _slotStrokes) all.AddRange(strokes);
            if (_stroke != null) all.Add(_stroke);
            _view.Ink.SetCircleStrokes(all, MagicCircleLayoutCalculator.Radius);
        }
        #endregion

        #region ShowHint - 안내 글 키를 넣고 보임 (안내 글을 안 보이는 칸이면 끔)
        /// <param name="key">문구 키</param>
        void ShowHint(string key)
        {
            if (_view == null || _view.Hint == null) return;
            if (!_showHint)
            {
                _view.Hint.gameObject.SetActive(false);
                return;
            }
            SetText(_view.Hint, key);
        }
        #endregion

        #region HideResult - 결과 글을 지우고, 그리는 중이 아니면 안내 글을 다시 보임 (주문을 받았으면 그리기 안내, 아니면 주문 선택 안내)
        void HideResult()
        {
            if (_view == null) return;
            _view.Result.gameObject.SetActive(false);
            if (!_casting) ShowHint(IsActive ? HintKey : SelectKey);
        }
        #endregion

        #region ShowLockText - "갈무리 중 · N초" (0.1초가 바뀔 때만 다시 씀)
        void ShowLockText()
        {
            if (_view == null) return;
            // 보일 남은 시간 (0.1초 단위)
            int tenths = Mathf.CeilToInt(_lockLeft * 10f);
            if (tenths == _lockShown) return;
            _lockShown = tenths;
            _view.Hint.gameObject.SetActive(false);
            SetText(_view.Result, RecoverKey, (tenths / 10f).ToString("F1", CultureInfo.InvariantCulture));
        }
        #endregion

        #region ShowResult - 결과 글을 보임 (안내 글은 숨김, 정한 시간 뒤 지움)
        /// <param name="key">문구 키</param>
        /// <param name="args">자리 값</param>
        void ShowResult(string key, params object[] args)
        {
            if (_view == null) return;
            _view.Hint.gameObject.SetActive(false);
            SetText(_view.Result, key, args);
            _resultLeft = _resultSeconds;
        }
        #endregion

        #region SetText - 글자에 이 테이블 키·자리 값을 넣고 켬
        /// <param name="text">넣을 글자</param>
        /// <param name="key">문구 키</param>
        /// <param name="args">자리 값</param>
        static void SetText(LocalizeStringEvent text, string key, params object[] args)
        {
            // 글자의 String Reference
            var reference = text.StringReference;
            reference.SetReference(Table, key);
            reference.Arguments = args != null && args.Length > 0 ? args : null;
            text.gameObject.SetActive(true);
            text.RefreshString();
        }
        #endregion
    }
}
```

### `Assets/Scripts/Spell/Codex/CodexService.cs` (전체 교체)

판정(`Judge`·후보 그림·생략·따라 그리기)을 다 없애고 익힌 룬·등록한 마법·캐릭터 생성 룬만 남김. 룬 주문 이름('불 룬 주문')을 정적으로 (현장 시전이 씀).

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>코덱스 캡슐 (MonoBehaviour 아님. 상태가 만들어 책상·손에 든 코덱스·메뉴 주문 도감에 넘김): 코덱스 판 데이터와 다중 룬 마법·룬 목록을 받아 익힌 룬·등록한 마법을 알려 줌. 다중 룬 마법은 공부로 배워 등록해야 코덱스에 나옴. 캐릭터 생성에서 익힐 룬을 정함. 연구를 다 배우면 룬을 익히거나 마법을 등록 (토스트는 상태). 룬 주문 이름('불 룬 주문')도 여기서</summary>
    public sealed partial class CodexService
    {
        /// <summary>룬 주문 이름 키 ({0} 룬 이름)</summary>
        const string RuneSpellKey = "codex.rune_spell";

        /// <summary>코덱스 문구 테이블</summary>
        static readonly TableReference Table = "Codex";

        /// <summary>코덱스 판 데이터</summary>
        readonly CodexEntry _data;

        /// <summary>다중 룬 마법 전부 (DataManager 순서)</summary>
        readonly IReadOnlyList<SpellSO> _spells;

        /// <summary>룬 전부 (DataManager 순서)</summary>
        readonly IReadOnlyList<RuneSO> _runes;

        #region CodexService - 코덱스 판 데이터·다중 룬 마법·룬 목록을 받음
        /// <param name="data">코덱스 판 데이터</param>
        /// <param name="spells">다중 룬 마법 전부 (DataManager 순서)</param>
        /// <param name="runes">룬 전부 (DataManager 순서)</param>
        public CodexService(CodexEntry data, IReadOnlyList<SpellSO> spells, IReadOnlyList<RuneSO> runes)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _spells = spells ?? throw new ArgumentNullException(nameof(spells));
            _runes = runes ?? throw new ArgumentNullException(nameof(runes));
        }
        #endregion

        #region RuneSpellName - 룬 주문 이름 (지금 언어, '불 룬 주문')
        /// <param name="rune">룬</param>
        public static string RuneSpellName(RuneSO rune) =>
            rune != null ? new LocalizedString(Table, RuneSpellKey).GetLocalizedString(rune.Name.GetLocalizedString()) : string.Empty;
        #endregion

        #region LearnedRunes - 익힌 룬 (룬 목록 순서, 복사본)
        public RuneSO[] LearnedRunes() => _runes.Where(rune => rune != null && _data.LearnedRunes.Contains(rune)).ToArray();
        #endregion

        #region CollectedSpells - 등록한 다중 룬 마법 (다중 룬 마법 목록 순서, 복사본)
        public SpellSO[] CollectedSpells() => _spells.Where(spell => spell != null && _data.CollectedSpells.Contains(spell)).ToArray();
        #endregion

        #region CollectedSpellsInRegisterOrder - 등록한 다중 룬 마법 (등록 순서, 복사본. 메뉴 주문 도감 탭)
        public SpellSO[] CollectedSpellsInRegisterOrder() => _data.CollectedSpells.Where(spell => spell != null).ToArray();
        #endregion

        #region LearnRune - 연구로 다 배운 룬을 익힘 (이미 익혔으면 그대로). 새로 익혔으면 true
        /// <param name="rune">익힐 룬</param>
        public bool LearnRune(RuneSO rune)
        {
            if (rune == null || _data.LearnedRunes.Contains(rune)) return false;
            _data.LearnedRunes.Add(rune);
            return true;
        }
        #endregion

        #region RegisterSpell - 연구로 다 배운 다중 룬 마법을 등록 (이미 등록했으면 그대로). 새로 등록했으면 true
        /// <param name="spell">등록할 마법</param>
        public bool RegisterSpell(SpellSO spell)
        {
            if (spell == null || _data.CollectedSpells.Contains(spell)) return false;
            _data.CollectedSpells.Add(spell);
            return true;
        }
        #endregion

        #region SetLearned - 익힌 룬을 이 룬들로 바꿈 (빈 칸은 건너뜀. 캐릭터 생성)
        /// <param name="runes">익힐 룬</param>
        public void SetLearned(IEnumerable<RuneSO> runes)
        {
            if (runes == null) throw new ArgumentNullException(nameof(runes));
            _data.LearnedRunes.Clear();
            foreach (RuneSO rune in runes)
                if (rune != null) _data.LearnedRunes.Add(rune);
        }
        #endregion
    }
}
```

### `Assets/Scripts/Spell/Codex/CodexService.Debug.cs`

**추가/변경 내용:**

1. 클래스 summary `생략 가능 수, 익힌 룬 수, 등록 지우기. 바꾸면 판정 비교 그림을 다시 만듦 (자기 데이터` → `익힌 룬 수, 등록 지우기 (자기 데이터`
2. `RebuildCandidates();` 줄을 다 지움 (`DebugAllSpells` 두 곳, `DebugClearSpells` 한 곳)
3. `DebugOmitLimit` region 통째로 지움
4. `DebugClearSpells` region 설명 끝 ` (판정 비교 그림을 다시 만듦)` 지움

### `Assets/Scripts/Spell/Codex/CodexEntry.cs`

**추가/변경 내용:**

1. `LearnedRunes` summary → `익힌 룬 (캐릭터 생성에서 1단계 룬 전부 + 고른 2단계 룬). 코덱스 룬 주문 장·연구가 씀`
2. `CollectedSpells` summary 끝 `. 생략은 등록한 마법에만` 지움
3. `OmitLimit` 프로퍼티 (summary 포함) 지움

### `Assets/Scripts/Spell/Codex/CodexEmblemCalculator.cs`

표지 둘레는 그림 있는 룬 23개를 띠 차례로 (결합 룬은 그림이 없어 빠짐).

**추가/변경 내용:**

1. 클래스 summary `둘레에 룬 그림 (룬 순서로 위에서 시계 방향)` → `둘레에 그림 있는 룬 (마법진 장식 띠 차례로 위에서 시계 방향)`
2. `Build`의 `runes` param 설명 → `룬 전부 (띠 자리가 있는 그림 룬만 띠 차례로, null이면 룬 없이)`
3. 그릴 룬 줄 교체:

```csharp
            // 그릴 룬 (띠 차례)
            List<RuneSO> drawn = runes.Where(rune => rune != null && rune.Band >= 0 && rune.Strokes.Count > 0).OrderBy(rune => rune.Band).ToList();
```

4. 룬 그림 획 루프 교체:

```csharp
                foreach (Vector2[] stroke in drawn[i].Strokes)
                    strokes.Add(stroke.Select(p => center + p * GlyphScale).ToArray());
```

### `Assets/Scripts/Spell/Codex/CodexView.cs`

**추가/변경 내용:**

1. 클래스 summary `연습 목록·그리기 칸` → `연습 목록·그리기 패드·모드`
2. `_practiceTitle` summary → `주문 연습 제목 (그릴 주문 이름, 주문을 고르기 전엔 숨김. 인스펙터에서만 연결)`, `_draw` summary → `그리기 패드 (인스펙터에서만 연결)`
3. `_draw` 필드 아래에 추가:

```csharp

        /// <summary>주문 연습 모드 줄 (주문 연습 탭에서만 켬. 인스펙터에서만 연결)</summary>
        [SerializeField] GameObject _modes;

        /// <summary>'연습' 모드 토글 (모드 줄 토글 그룹. 인스펙터에서만 연결)</summary>
        [SerializeField] Toggle _practiceMode;

        /// <summary>'마법 발동' 모드 토글 (모드 줄 토글 그룹, 숲에서만 누름. 인스펙터에서만 연결)</summary>
        [SerializeField] Toggle _castMode;
```

4. `Draw` 프로퍼티 summary → `그리기 패드`, 그 아래에 추가:

```csharp

        /// <summary>주문 연습 모드 줄</summary>
        public GameObject Modes => _modes;

        /// <summary>'연습' 모드 토글</summary>
        public Toggle PracticeMode => _practiceMode;

        /// <summary>'마법 발동' 모드 토글</summary>
        public Toggle CastMode => _castMode;
```

### `Assets/Scripts/Spell/Codex/CodexController.cs`

주문 연습 탭: 처음엔 장식만 + '주문을 선택하세요', 항목을 고르면 그 주문 룬을 패드에 받음. 모드 줄(연습·마법 발동, 마법 발동은 숲의 손 코덱스만). 완성하면 연습은 `PracticeCompleted`, 마법 발동은 `MagicCast`. 장은 완성된 마법진. 패드 갈무리 중·현장 시전(조준·갈무리) 중엔 클릭이 안 닿고 못 덮음.

**추가/변경 내용:**

1. 클래스 summary 교체:

```csharp
    /// <summary>코덱스 (마법사가 늘 들고 다니는 책이자 주문 도감. 방에선 책상 위에 덮어 두고 앉으면 쓰고, 밖에선 왼손에 들고 펼쳐 봄): 책상에선 덮인 표지를 누르면 왼쪽으로 펼치고, 손에선 바로 펼침. 탭은 룬 주문·다중 룬 마법(장마다 하나, 완성된 마법진, 장 바깥 끝 띠로 넘김, 다중 룬 마법은 묶음 드롭다운)·주문 연습(목록 + 마법진 그리기 패드, 연습·마법 발동 모드)·연구(가진 연구를 읽고 따라 그려 한 부분씩 익힘, CodexController.Research.cs). 익힌 룬·등록한 마법만 나옴. 연구 인정은 연구 캡슐이 하고, 연습·따라 그리기 완성은 PracticeCompleted, 마법 발동 완성은 MagicCast로 알림 (소리·튜토리얼·토스트·시전은 상태가 함). 패드 갈무리 중엔 입력을 막고 못 덮음. 표지 마법진은 CodexEmblemCalculator, 장·패드 마법진은 MagicCircleLayoutCalculator</summary>
```

2. `Tab` enum 아래 (`PageEntry` 위)에 추가:

```csharp
        /// <summary>주문 연습 모드</summary>
        enum PracticeMode
        {
            /// <summary>연습 (완성해도 시전 안 함)</summary>
            Practice,

            /// <summary>마법 발동 (완성하면 시전. 숲에서만)</summary>
            Cast,
        }

```

3. `FreeDrawKey` 상수 (summary 포함) 지움
4. `_codex` summary → `익힌 룬·등록한 마법을 맡는 코덱스 캡슐 (앉아 있는 동안. 일어나면 null)`
5. `_routine` 필드 아래에 추가:

```csharp

        /// <summary>주문 연습 모드</summary>
        PracticeMode _mode;

        /// <summary>'마법 발동'을 쓸 수 있는지 (Open이 받음. 숲의 손 코덱스만)</summary>
        bool _canCast;

        /// <summary>현장 시전(조준·갈무리)이 코덱스 입력을 막는 중인지</summary>
        bool _castBlocked;

        /// <summary>현장 시전 막기가 풀린 프레임 (그 프레임의 발사 클릭으로 새 그리기가 시작되지 않게). 없으면 -1</summary>
        int _unblockedFrame = -1;

        /// <summary>앉아서 쓰는 중인지 (입력을 켬)</summary>
        bool _seated;

        /// <summary>마법진 장식 획 (표지를 채울 때 룬 전부로 만듦)</summary>
        IReadOnlyList<Vector2[]> _decoration = Array.Empty<Vector2[]>();
```

6. `PracticeJudged` 이벤트 (summary 포함) 교체:

```csharp
        /// <summary>그리기 패드 갈무리 중인지 (그동안 못 덮음)</summary>
        public bool IsLocked => _view != null && _view.Draw.IsLocked;

        /// <summary>주문 연습·연구 따라 그리기 마법진 완성 (다중 룬 마법, 룬 주문의 룬. 둘 중 하나). 상태가 소리·튜토리얼을 맡음</summary>
        public event Action<SpellSO, RuneSO> PracticeCompleted;

        /// <summary>'마법 발동' 마법진 완성 (다중 룬 마법, 룬 주문의 룬. 둘 중 하나). 상태가 현장 시전에 넘김</summary>
        public event Action<SpellSO, RuneSO> MagicCast;
```

7. `Awake` region 설명 → `Awake - 연결 확인, 버튼·모드 토글·패드 갈무리 연결 (처음 한 번), 덮인 책으로 두고 입력을 막음 (책상에 앉으면 Open)`. `_view.CategoryBlocker.onClick.AddListener(HideCategories);` 아래에 추가:

```csharp
            _view.PracticeMode.onValueChanged.AddListener(on => { if (on) _mode = PracticeMode.Practice; });
            _view.CastMode.onValueChanged.AddListener(on => { if (on) _mode = PracticeMode.Cast; });
            _view.Draw.Locked += _ => RefreshInput();
            _view.Draw.Unlocked += RefreshInput;
```

8. `ShowCover` region 설명 끝 `씬이 준비될 때 상태가 부름` 앞에 `장·그리기 패드의 마법진 장식도 만듦. ` 넣음, `runes` param → `룬 전부 (둘레에 그릴 룬 그림, 마법진 장식 띠)`. 메서드 끝 (`_view.Emblem.SetStrokes(...)` 아래)에 추가:

```csharp
            _decoration = MagicCircleLayoutCalculator.Decoration(runes);
            _view.Draw.SetDecoration(_decoration);
```

9. `Open` region 교체:

```csharp
        #region Open - 앉아서 쓰기 시작: 코덱스·연구 캡슐과 '마법 발동'을 쓸 수 있는지 받아 장을 만들고 입력을 켬 (못 쓰면 연습 모드로). 책은 덮인 채 (표지를 누르면 펼침)
        /// <param name="codex">익힌 룬·등록한 마법을 맡는 코덱스 캡슐</param>
        /// <param name="research">가진 연구·공부를 맡는 연구 캡슐</param>
        /// <param name="onLeave">일어나기를 누르면 할 일</param>
        /// <param name="canCast">'마법 발동'을 쓸 수 있는지 (숲의 손 코덱스만 true)</param>
        public void Open(CodexService codex, ResearchService research, Action onLeave, bool canCast)
        {
            if (_view == null) return;
            _codex = codex ?? throw new ArgumentNullException(nameof(codex));
            _research = research ?? throw new ArgumentNullException(nameof(research));
            _onLeave = onLeave;
            _canCast = canCast;
            if (!canCast) _mode = PracticeMode.Practice;
            RefreshModes();
            BuildPages();
            SetSeated(true);
        }
        #endregion
```

10. `Close`: region 설명 `(연출 중이면 무시)` → `(연출 중·패드 갈무리 중이면 무시)`, 첫 줄 → `if (_view == null || _busy || IsLocked) return;`
11. `Release`: region 설명 `드롭다운을 지우고 입력을 막고` → `드롭다운을 지우고 현장 시전 막기를 풀고 입력을 막고`, `ClearItems(_listItems);` 아래에 `_castBlocked = false;` 추가
12. `SetSeated` region 교체 (아래 네 region을 그 자리에):

```csharp
        #region SetSeated - 앉아 있는지에 맞춰 입력과 위 줄(일어나기, 펼쳤으면 탭)을 켜고 끔
        /// <param name="on">앉아 있는지</param>
        void SetSeated(bool on)
        {
            _seated = on;
            RefreshInput();
            _view.SeatedBar.SetActive(on);
            _view.Tabs.SetActive(on && _bookOpen);
        }
        #endregion

        #region RefreshInput - 입력을 맞춤: 앉아 있으면 누를 수 있고, 현장 시전이 막는 중·패드 갈무리 중이면 클릭이 안 닿음 (탭을 바꿔 갈무리를 건너뛰지 않게)
        void RefreshInput()
        {
            _view.Group.interactable = _seated;
            _view.Group.blocksRaycasts = _seated && !_castBlocked && !_view.Draw.IsLocked;
        }
        #endregion

        #region SetCastBlocked - 현장 시전(조준·갈무리) 동안 코덱스 입력을 막음. 풀린 프레임을 적어 둠 (그 프레임의 발사 클릭으로 새 그리기가 시작되지 않게)
        /// <param name="blocked">막을지</param>
        public void SetCastBlocked(bool blocked)
        {
            if (_castBlocked && !blocked) _unblockedFrame = Time.frameCount;
            _castBlocked = blocked;
            if (_view != null) RefreshInput();
        }
        #endregion

        #region CanStartDraw - 패드가 그리기를 시작해도 되는지 (연출 중·현장 시전이 막는 중·막기가 풀린 그 프레임엔 안 됨)
        bool CanStartDraw() => !_busy && !_castBlocked && Time.frameCount != _unblockedFrame;
        #endregion

        #region RefreshModes - 모드 토글을 지금 모드에 맞춤 (알림 없이. 토글 그룹이 둘 다 끄지 않게 켤 쪽 먼저), '마법 발동'은 쓸 수 있을 때만 누름
        void RefreshModes()
        {
            // 켤 토글, 끌 토글
            UnityEngine.UI.Toggle on = _mode == PracticeMode.Cast ? _view.CastMode : _view.PracticeMode;
            UnityEngine.UI.Toggle off = _mode == PracticeMode.Cast ? _view.PracticeMode : _view.CastMode;
            on.SetIsOnWithoutNotify(true);
            off.SetIsOnWithoutNotify(false);
            _view.CastMode.interactable = _canCast;
        }
        #endregion
```

13. `ApplyTabLayout`: region 설명 `주문 연습은 왼쪽 목록과 오른쪽 그리기 칸 (처음엔 자유 그리기)` → `주문 연습은 왼쪽 목록과 오른쪽 그리기 패드·모드 줄 (처음엔 주문 선택 안내)`. `_view.PracticePage.SetActive(_tab == Tab.Practice);` 아래에 `_view.Modes.SetActive(_tab == Tab.Practice);` 추가
14. `FillPage`: region 설명 `룬 주문(묶음·'불 룬 주문'·룬 그림·설명) 또는 다중 룬 마법(묶음·이름·그림·필요한 룬·설명)` → `룬 주문(묶음·'불 룬 주문'·완성된 마법진·설명) 또는 다중 룬 마법(묶음·이름·완성된 마법진·필요한 룬·설명)`. `if (!has) { ... }` 아래를 교체:

```csharp
            page.Drawing.SetCircleStrokes(MagicCircleLayoutCalculator.Complete(MagicCircleLayoutCalculator.Build(RunesOf(entry)), _decoration), MagicCircleLayoutCalculator.Radius);
            if (entry.Rune != null)
            {
                SetText(page.Category, Table, RunesCategoryKey);
                SetText(page.Title, Table, RuneSpellKey, entry.Rune.Name.GetLocalizedString());
                SetText(page.Body, entry.Rune.Description);
                return;
            }
            SetText(page.Category, Table, MagicCategoryKey, entry.RuneCount);
            SetText(page.Title, entry.Spell.Name);
            SetText(page.Runes, Table, RunesKey, RuneNames(entry.Spell));
            SetText(page.Body, entry.Spell.Description);
```

15. `RebuildList` region 설명 끝 `항목을 누르면 그 그림을 흐리게` → `항목을 누르면 그 마법진을 패드에`
16. `SelectPractice`·`OnJudged` region 교체:

```csharp
        #region SelectPractice - 주문 연습 오른쪽: 항목이면 제목을 넣고 그 마법진을 패드에 받음 (반투명 안내), 없으면 제목을 숨기고 장식만 + 주문 선택 안내
        /// <param name="entry">그릴 항목 (처음 화면이면 null)</param>
        void SelectPractice(PageEntry entry)
        {
            _view.PracticeTitle.gameObject.SetActive(entry != null);
            if (entry == null)
            {
                _view.Draw.ShowEmpty();
                return;
            }
            if (entry.Rune != null) SetText(_view.PracticeTitle, Table, RuneSpellKey, entry.Rune.Name.GetLocalizedString());
            else SetText(_view.PracticeTitle, entry.Spell.Name);
            _view.Draw.Begin(RunesOf(entry), NameOf(entry), () => OnPracticeDone(entry), CanStartDraw);
        }
        #endregion

        #region OnPracticeDone - 주문 연습 완성 뒤: '마법 발동' 모드이고 쓸 수 있으면 시전을 알리고(상태가 현장 시전에 넘김), 아니면 연습 완성을 알림 (상태가 소리·튜토리얼. 그려서는 등록 안 됨)
        /// <param name="entry">완성한 항목</param>
        void OnPracticeDone(PageEntry entry)
        {
            if (_mode == PracticeMode.Cast && _canCast) MagicCast?.Invoke(entry.Spell, entry.Rune);
            else PracticeCompleted?.Invoke(entry.Spell, entry.Rune);
        }
        #endregion
```

17. `BuildPages`: `spell.Parts.Count == n` → `spell.Runes.Count == n`
18. `RuneNames` region 교체하고 그 아래에 둘 추가:

```csharp
        #region RuneNames - 마법 룬 이름 목록 (지금 언어)
        /// <param name="spell">다중 룬 마법</param>
        static string RuneNames(SpellSO spell) =>
            TextListCalculator.Join(spell.Runes.Select(rune => rune != null ? rune.Name.GetLocalizedString() : null));
        #endregion

        #region RunesOf - 장 항목의 주문 룬 (룬 주문이면 그 룬 하나)
        /// <param name="entry">장 항목</param>
        static IReadOnlyList<RuneSO> RunesOf(PageEntry entry) => entry.Rune != null ? new[] { entry.Rune } : entry.Spell.Runes;
        #endregion

        #region NameOf - 장 항목 이름 (지금 언어, 룬 주문이면 '불 룬 주문')
        /// <param name="entry">장 항목</param>
        static string NameOf(PageEntry entry) => entry.Rune != null ? CodexService.RuneSpellName(entry.Rune) : entry.Spell.Name.GetLocalizedString();
        #endregion
```

### `Assets/Scripts/Spell/Codex/CodexController.Research.cs`

따라 그리기 = 그 연구 주문의 마법진을 패드에 받아 완성하면 인정 (안 익힌 룬도 마법진에 나와 그릴 수 있어 `SetTrace` 필요 없음).

**추가/변경 내용:**

1. 클래스 summary 끝 `따라 그리기는 주문 연습 칸에 그 그림을 흐리게 깔고(코덱스 캡슐이 그 그림의 룬을 익힌 것으로 침) 생략 없이 그 그림으로 판정되면 연구 캡슐이 그 부분을 인정 (다 배우면 상태가 코덱스에 넣음)` → `따라 그리기는 주문 연습 패드에 그 마법진을 반투명 안내로 깔고 완성하면 연구 캡슐이 그 부분을 인정 (다 배우면 상태가 코덱스에 넣음)`
2. `TracePassSeconds` summary → `따라 그리기를 완성한 뒤 완성 글을 보이는 시간 (초, 실제 시간. 이 사이 그리기 패드가 포인터를 그리기 시작한 자리로 되돌림)`
3. `StartTrace`·`OnTraceJudged` region을 `StartTrace`·`OnTraceDone`으로 교체 (`OnTraceDone`의 인정 부분 `int studied = ...` 아래는 옛 `OnTraceJudged`와 같음):

```csharp
        #region StartTrace - 따라 그리기 버튼: 오늘 아직 공부 안 했고 룬이 다 있으면 읽기 장을 끄고 주문 연습 패드에 그 마법진을 받음 (모드 줄은 숨김)
        void StartTrace()
        {
            if (!_bookOpen || _busy || _tab != Tab.Research || _researchItem == null || _research == null || !_research.StudyReady) return;
            if (ResearchService.MissingRunes(_researchItem, _codex.LearnedRunes()).Count > 0) return;
            _tracing = true;
            _view.ResearchPage.SetActive(false);
            _view.PracticePage.SetActive(true);
            _view.Modes.SetActive(false);
            _view.PracticeTitle.gameObject.SetActive(true);
            SetText(_view.PracticeTitle, Table, ResearchTraceTitleKey, ResearchService.NameOf(_researchItem));
            _view.Draw.Begin(_researchItem.Runes, ResearchService.SubjectName(_researchItem), OnTraceDone, CanStartDraw);
        }
        #endregion

        #region OnTraceDone - 따라 그리기 완성 뒤: 완성을 알리고(상태가 소리·튜토리얼) 연구 캡슐이 그 부분을 인정하면(다 배우면 상태가 코덱스에 넣음) 잠깐 뒤 읽기 장으로
        void OnTraceDone()
        {
            if (_codex == null || _research == null || _researchItem == null) return;
            // 인정받을 연구
            ResearchItemEntry item = _researchItem;
            PracticeCompleted?.Invoke(item.Spell, item.Rune);
            // 인정 뒤 인정 수
            int studied = item.Studied + 1;
            // 공부 횟수
            int count = ResearchService.StudyCount(item);
            if (!_research.Study(item, _codex.LearnedRunes())) return;
            _routine = StartCoroutine(TracePassRoutine(item, studied, count));
        }
        #endregion
```

4. `TracePassRoutine` region 설명 `판정 글을 잠깐 보인 다음(그동안 입력을 막음. 바로 끄면 그리기 칸이 포인터를 못 되돌림)` → `완성 글을 잠깐 보인 다음(그동안 입력을 막음. 바로 끄면 그리기 패드가 포인터를 못 되돌림)`
5. `EndTrace` region 교체:

```csharp
        #region EndTrace - 따라 그리던 중이면 끝냄: 주문 연습 패드를 끔 (꺼지면 패드가 그리기를 끝냄)
        void EndTrace()
        {
            if (!_tracing) return;
            _tracing = false;
            _view.PracticePage.SetActive(false);
        }
        #endregion
```

### `Assets/Scripts/Spell/Codex/SpellCodexUIBinder.cs`

**추가/변경 내용:**

1. 클래스 summary `플레이어 이름. 탭이 켜질 때` → `플레이어 이름·룬 전부(마법진 장식). 탭이 켜질 때`, `필요한 룬·그림·설명` → `필요한 룬·완성된 마법진·설명`
2. `_playerName` 필드 아래에 추가, `Bind`·`Unbind` region 교체:

```csharp

        /// <summary>마법진 장식 획 (Bind 때 룬 전부로 만듦)</summary>
        IReadOnlyList<Vector2[]> _decoration = Array.Empty<Vector2[]>();

        #region Bind - 코덱스 캡슐·플레이어 이름을 받고 마법진 장식을 만듦 (전초기지·숲이 들어올 때 UIManager를 거쳐)
        /// <param name="codex">코덱스 캡슐</param>
        /// <param name="playerName">플레이어 이름</param>
        /// <param name="runes">룬 전부 (마법진 장식 띠)</param>
        public void Bind(CodexService codex, string playerName, IReadOnlyList<RuneSO> runes)
        {
            _codex = codex ?? throw new ArgumentNullException(nameof(codex));
            _playerName = playerName ?? string.Empty;
            _decoration = MagicCircleLayoutCalculator.Decoration(runes);
        }
        #endregion

        #region Unbind - 출처를 놓음 (나갈 때. 다음에 열면 빈 도감)
        public void Unbind()
        {
            _codex = null;
            _playerName = string.Empty;
            _decoration = Array.Empty<Vector2[]>();
        }
        #endregion
```

3. `ShowDetail` region 설명 끝 `그림을 그림` → `완성된 마법진을 그림`. 룬 이름 줄·그림 줄 교체:

```csharp
                TextListCalculator.Join(spell.Runes.Select(rune => rune != null ? rune.Name.GetLocalizedString() : null)),
```

```csharp
            _view.SpellDrawing.SetCircleStrokes(MagicCircleLayoutCalculator.Complete(MagicCircleLayoutCalculator.Build(spell.Runes), _decoration), MagicCircleLayoutCalculator.Radius);
```

### `Assets/Scripts/Managers/UIManager.cs`

**추가/변경 내용:**

1. `SetCodexSource` region 교체:

```csharp
        #region SetCodexSource - 메뉴 창 주문 도감 탭에 코덱스 캡슐·플레이어 이름·룬 전부(마법진 장식)를 넘김 (전초기지·숲이 들어올 때)
        /// <param name="codex">코덱스 캡슐</param>
        /// <param name="playerName">플레이어 이름</param>
        /// <param name="runes">룬 전부</param>
        public void SetCodexSource(CodexService codex, string playerName, IReadOnlyList<RuneSO> runes)
        {
            if (_menuSpells != null) _menuSpells.Bind(codex, playerName, runes);
        }
        #endregion
```

### `Assets/Scripts/Spell/Research/ResearchItemEntry.cs`

**추가/변경 내용:**

1. using에 `using System.Collections.Generic;` 추가
2. `RuneCount` 교체, `Shape` 프로퍼티 (summary 포함) 지움:

```csharp
        /// <summary>주문에 쓰인 룬 수 (룬 주문 1, 다중 룬 마법은 그 룬 수)</summary>
        public int RuneCount => Runes.Count;

        /// <summary>따라 그릴 주문 룬 (룬 주문은 그 룬 하나, 다중 룬 마법은 그 룬들)</summary>
        public IReadOnlyList<RuneSO> Runes { get; }
```

3. 생성자 끝 (`Spell = spell;` 아래)에 `Runes = spell != null ? spell.Runes : new[] { rune };` 추가

### `Assets/Scripts/Spell/Research/ResearchService.cs`

**추가/변경 내용:**

1. `MissingRunes` region 설명 `그림 부분 순서·겹침 없이` → `주문 룬 순서·겹침 없이`, 루프 교체:

```csharp
            foreach (RuneSO rune in item.Spell.Runes)
                if (rune != null && !learned.Contains(rune) && !missing.Contains(rune)) missing.Add(rune);
```

### `Assets/Scripts/Field/Cast/FieldCastSpec.cs` (전체 교체)

`Cooldown`·`Accuracy` 없앰 (재사용 대기·정확 판정 없음).

```csharp
using UnityEngine;

namespace Mage
{
    /// <summary>현장에서 시전할 주문 하나 (완성한 마법을 받을 때 만듦): 효과·마나·위력·범위·시간, 이름(지금 언어), 룬 수(갈무리 초), 성공 사운드·효과 프리팹</summary>
    public readonly struct FieldCastSpec
    {
        /// <summary>현장 효과</summary>
        public SpellFieldEffect Effect { get; }

        /// <summary>마나</summary>
        public int ManaCost { get; }

        /// <summary>위력 (뜻은 SpellFieldEffect)</summary>
        public float Power { get; }

        /// <summary>범위 (뜻은 SpellFieldEffect)</summary>
        public float Area { get; }

        /// <summary>지속 시간 (초)</summary>
        public float Duration { get; }

        /// <summary>이름 (지금 언어, 조준 글에 씀)</summary>
        public string Name { get; }

        /// <summary>마법의 룬 수 (룬 주문 1, 2룬 마법 2 …. 조준 중 취소하면 이 수 × 1초 갈무리)</summary>
        public int Tier { get; }

        /// <summary>성공 사운드 (없으면 null)</summary>
        public SoundDataSO Sound { get; }

        /// <summary>효과 프리팹 (없으면 null. 투사체·불벽·방호막에 입힘)</summary>
        public GameObject EffectPrefab { get; }

        #region FieldCastSpec - 값을 받아 만듦
        /// <param name="effect">현장 효과</param>
        /// <param name="manaCost">마나</param>
        /// <param name="power">위력</param>
        /// <param name="area">범위</param>
        /// <param name="duration">지속 시간 (초)</param>
        /// <param name="name">이름</param>
        /// <param name="tier">마법의 룬 수</param>
        /// <param name="sound">성공 사운드</param>
        /// <param name="effectPrefab">효과 프리팹</param>
        public FieldCastSpec(SpellFieldEffect effect, int manaCost, float power, float area, float duration, string name, int tier, SoundDataSO sound, GameObject effectPrefab)
        {
            Effect = effect;
            ManaCost = manaCost;
            Power = power;
            Area = area;
            Duration = duration;
            Name = name ?? string.Empty;
            Tier = tier;
            Sound = sound;
            EffectPrefab = effectPrefab;
        }
        #endregion

        #region FromSpell - 다중 룬 마법의 현장 값으로 만듦
        /// <param name="spell">마법</param>
        /// <param name="name">이름 (지금 언어)</param>
        /// <param name="tier">마법의 룬 수</param>
        public static FieldCastSpec FromSpell(SpellSO spell, string name, int tier) =>
            new(spell.FieldEffect, spell.ManaCost, spell.Power, spell.Area, spell.Duration, name, tier, spell.SuccessSound, spell.EffectPrefab);
        #endregion

        #region FromRune - 룬 하나를 혼자 던질 때 값으로 만듦 (지속 없음)
        /// <param name="rune">룬</param>
        /// <param name="name">이름 (지금 언어)</param>
        /// <param name="tier">마법의 룬 수 (룬 주문은 1)</param>
        public static FieldCastSpec FromRune(RuneSO rune, string name, int tier) =>
            new(rune.SoloEffect, rune.SoloManaCost, rune.SoloPower, rune.SoloArea, 0f, name, tier, rune.SuccessSound, rune.EffectPrefab);
        #endregion
    }
}
```

### `Assets/Scripts/Field/Cast/FieldCastController.cs` (전체 교체)

그리기를 다 빼고 완성한 마법을 받아(`Accept`) 처리만: 막을 이유(두루마리·효과 없음·혼자 효과 없는 룬·마나)가 없으면 성공 사운드 → 방호막은 바로, 나머지는 3초 조준. 실패 벌칙(`CastFailed`)·재사용 대기·`Blocked`·코덱스 캡슐 없앰. 조준 취소 갈무리 시간·글은 HUD 그리기 패드(`Recover`). 손 코덱스를 펼친 동안 조준점만 숨김 (`SetReading`). 조준을 취소해도 마나는 안 씀 (plan-memorize-cast에서).

```csharp
using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Tables;

namespace Mage
{
    /// <summary>현장 시전 (숲): 완성한 마법을 받아(손에 든 코덱스 '마법 발동' → 상태가 Accept로 넘김) 처리함. 두루마리·효과 없는 주문·혼자 효과 없는 룬·마나 모자람은 알림만, 아니면 성공 사운드 → 방호막은 바로, 나머지는 3초 조준(시점만, 좌클릭이나 3초 끝 발사, 우클릭은 취소·룬 수 × 1초 갈무리) → 효과(투사체·불벽·방호막, 효과 프리팹이 있으면 입힘). 마나(초당 9 회복), 만드는 룬 혼자 던지기. 조준 중 이동, 갈무리 중 이동·시점·상호작용을 막음 (갈무리 시간·글은 HUD 그리기 패드). 처음엔 꺼져 있고 켜고 끄는 건 상태가 함. 탄·벽은 SpellEffectService가 하고, 받아들임은 CastAccepted로 알림 (소리는 상태가 함). 조작 잠금·상호작용 잠금·방호막 배율도 알림만 내고, 플레이어·몸·감지기는 상태가 바꿈. 코덱스를 펼친 동안엔 조준점을 숨김</summary>
    public sealed class FieldCastController : MonoBehaviour
    {
        /// <summary>발사 입력 액션 경로 (전역 액션, 왼쪽 버튼. 조준 중에만)</summary>
        const string FireActionPath = "Player/Attack";

        /// <summary>조준 취소 입력 액션 경로 (전역 액션, 오른쪽 버튼. 조준 중에만)</summary>
        const string CancelActionPath = "Player/CancelCast";

        /// <summary>완성 뒤 조준 시간 (초, v1)</summary>
        const float AimSeconds = 3f;

        /// <summary>최대 마나 (v1: 100 + 마나 × 8, 마나 0. 임시)</summary>
        const float ManaMaxValue = 100f;

        /// <summary>초당 마나 회복 (v1)</summary>
        const float ManaRegen = 9f;

        /// <summary>알림 글이 남는 시간 (초)</summary>
        const float NoteSeconds = 1.6f;

        /// <summary>조준 글 키 ({0} 이름, {1} 남은 초)</summary>
        const string AimKey = "field.aim";

        /// <summary>알림: 마나 모자람</summary>
        const string NoManaKey = "field.note.no_mana";

        /// <summary>알림: 두루마리는 현장에서 안 만듦</summary>
        const string ScrollKey = "field.note.scroll";

        /// <summary>알림: 혼자서는 효과 없는 룬 ({0} 룬 주문 이름)</summary>
        const string RuneAloneKey = "field.note.rune_alone";

        /// <summary>알림: 현장 효과가 아직 없는 주문 ({0} 주문 이름)</summary>
        const string NoEffectKey = "field.note.no_effect";

        /// <summary>숲 문구 테이블</summary>
        static readonly TableReference Table = "Field";

        /// <summary>시전 상태</summary>
        enum CastState
        {
            /// <summary>Init 전</summary>
            Off,

            /// <summary>겨누지 않음</summary>
            Idle,

            /// <summary>완성 뒤 3초 조준</summary>
            Aiming,
        }

        /// <summary>HUD 그리기 패드 (갈무리 시간·글. 인스펙터에서만 연결)</summary>
        [SerializeField] SpellDrawController _draw;

        /// <summary>숲 HUD (조준점·조준 원·조준 글·알림 글·방호막 화면. 인스펙터에서만 연결)</summary>
        [SerializeField] FieldHudView _hud;

        /// <summary>겨누는 눈 (플레이어 Head. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _eye;

        /// <summary>주문 탄 프리팹 (SpellProjectile.prefab. 인스펙터에서만 연결)</summary>
        [SerializeField] SpellProjectileController _projectilePrefab;

        /// <summary>화염 벽 프리팹 (FlameWall.prefab. 인스펙터에서만 연결)</summary>
        [SerializeField] FlameWallController _wallPrefab;

        /// <summary>탄·벽 효과</summary>
        SpellEffectService _effects;

        /// <summary>발사 입력</summary>
        InputAction _fireAction;

        /// <summary>조준 취소 입력</summary>
        InputAction _cancelAction;

        /// <summary>지금 시전 상태</summary>
        CastState _state;

        /// <summary>조준 중인 주문</summary>
        FieldCastSpec _aim;

        /// <summary>조준 남은 시간 (초)</summary>
        float _aimLeft;

        /// <summary>조준 글에 마지막으로 넣은 남은 시간 (0.1초 단위, 바뀔 때만 글을 다시 씀)</summary>
        int _aimShown = -1;

        /// <summary>알림 글을 숨길 때까지 (초)</summary>
        float _noteLeft;

        /// <summary>방호막 남은 시간 (초)</summary>
        float _shieldLeft;

        /// <summary>방호막에 입힌 효과 프리팹 (없으면 null)</summary>
        GameObject _shieldFx;

        /// <summary>손에 든 코덱스를 펼친 중인지 (조준점을 숨김)</summary>
        bool _reading;

        /// <summary>지금 마나</summary>
        public float Mana { get; private set; }

        /// <summary>최대 마나</summary>
        public float ManaMax => ManaMaxValue;

        /// <summary>완성한 주문을 받아들임 (조준·방호막 전. 상태가 성공 사운드를 냄)</summary>
        public event Action<FieldCastSpec> CastAccepted;

        /// <summary>조작 잠금이 바뀜 (이동 잠금, 시점 잠금). 상태가 손에 넣음</summary>
        public event Action<bool, bool> ControlLockChanged;

        /// <summary>상호작용 잠금이 바뀜 (갈무리 동안 잠금). 상태가 상호작용 감지기를 끄고 켬</summary>
        public event Action<bool> InteractLockChanged;

        /// <summary>방호막이 켜지거나 끝남 (마법사 몸이 받는 피해 배율, 끝나면 1). 상태가 몸에 넣음</summary>
        public event Action<float> ShieldChanged;

        #region Awake - 연결 확인, 입력 액션 찾기, 처음엔 꺼 둠 (Reveal에서 상태가 켬)
        void Awake()
        {
            if (_draw == null || _hud == null || _eye == null || _projectilePrefab == null || _wallPrefab == null)
                Debug.LogError("[Cast] 그리기 패드·HUD·눈·탄·벽 연결 안 됨", this);
            _fireAction = FindAction(FireActionPath);
            _cancelAction = FindAction(CancelActionPath);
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

        #region Init - 현장 규칙·마법사 몸(탄·벽의 피해 출처)을 받아 탄·벽 효과를 만들고 마나를 채움, HUD 조준·방호막 표시를 끔
        /// <param name="service">현장 규칙 (탄·벽이 씀)</param>
        /// <param name="unit">마법사 몸 (탄·벽의 피해 출처·벽 높이)</param>
        public void Init(FieldService service, FieldUnitController unit)
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            if (unit == null) throw new ArgumentNullException(nameof(unit));
            _effects = new SpellEffectService(_projectilePrefab, _wallPrefab, _eye, unit, service);
            Mana = ManaMax;
            _state = CastState.Idle;
            if (_hud == null) return;
            _hud.AimRing.SetActive(false);
            _hud.AimText.gameObject.SetActive(false);
            _hud.NoteText.gameObject.SetActive(false);
            if (_hud.Shield != null) _hud.Shield.SetActive(false);
            RefreshCrosshair();
        }
        #endregion

        #region OnEnable - 발사·취소 입력 구독, 패드 갈무리 알림 구독
        void OnEnable()
        {
            if (_state == CastState.Off || _draw == null) return;
            if (_fireAction != null) _fireAction.performed += OnFirePressed;
            if (_cancelAction != null) _cancelAction.performed += OnCancelPressed;
            _draw.Locked += OnLocked;
            _draw.Unlocked += OnUnlocked;
        }
        #endregion

        #region OnDisable - 구독 해제, 패드를 끝내고 (겨누던 것·갈무리도 그만둠) 조작 잠금을 풂 (상태가 끄거나 마법사가 죽을 때)
        void OnDisable()
        {
            if (_fireAction != null) _fireAction.performed -= OnFirePressed;
            if (_cancelAction != null) _cancelAction.performed -= OnCancelPressed;
            if (_draw != null)
            {
                _draw.Locked -= OnLocked;
                _draw.Unlocked -= OnUnlocked;
                _draw.End();
            }
            if (_state == CastState.Aiming) HideAim();
            if (_state != CastState.Off) UnlockPlayer();
            HideShield();
        }
        #endregion

        #region Update - 멈췄으면 안 함. 마나 회복, 방호막, 알림 글 지우기, 조준 중엔 남은 시간
        void Update()
        {
            if (_state == CastState.Off) return;
            // 이번 프레임 시간 (초)
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Mana = Mathf.Min(ManaMax, Mana + ManaRegen * dt);
            UpdateShield(dt);
            if (_noteLeft > 0f)
            {
                _noteLeft -= dt;
                if (_noteLeft <= 0f) _hud.NoteText.gameObject.SetActive(false);
            }
            if (_state == CastState.Aiming) UpdateAim(dt);
        }
        #endregion

        #region Accept - 완성한 마법을 받음 (다중 룬 마법이나 룬 주문 중 하나): 켜져 있고 겨누지 않을 때만. 현장 값을 만들어 막을 이유가 없으면 성공 사운드 → 방호막은 바로, 나머지는 3초 조준
        /// <param name="spell">완성한 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">완성한 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        public void Accept(SpellSO spell, RuneSO rune)
        {
            if (!isActiveAndEnabled || _state != CastState.Idle) return;
            if (!TryMakeCast(spell, rune, out FieldCastSpec cast) || !CanCast(cast)) return;
            PlaySuccess(cast);
            if (cast.Effect == SpellFieldEffect.Shield)
            {
                Cast(cast);
                return;
            }
            StartAim(cast);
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

        #region RefreshCrosshair - 조준점은 코덱스를 안 펼쳤고 겨누지 않을 때만
        void RefreshCrosshair()
        {
            if (_hud == null) return;
            _hud.Crosshair.SetActive(!_reading && _state != CastState.Aiming);
        }
        #endregion

        #region OnLocked - 갈무리 시작: 이동·시점 잠금과 상호작용 잠금 알림 (상태가 손·감지기에 넣음)
        /// <param name="seconds">갈무리 초 (안 씀)</param>
        void OnLocked(float seconds)
        {
            ControlLockChanged?.Invoke(true, true);
            InteractLockChanged?.Invoke(true);
        }
        #endregion

        #region OnUnlocked - 갈무리 끝: 이동·시점·상호작용 잠금을 푸는 알림
        void OnUnlocked()
        {
            UnlockPlayer();
            InteractLockChanged?.Invoke(false);
        }
        #endregion

        #region UnlockPlayer - 이동·시점 잠금을 푸는 알림
        void UnlockPlayer() => ControlLockChanged?.Invoke(false, false);
        #endregion

        #region OnFirePressed - 좌클릭: 조준 중이면 발사
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnFirePressed(InputAction.CallbackContext context)
        {
            if (_state == CastState.Aiming) Fire();
        }
        #endregion

        #region OnCancelPressed - 우클릭: 조준 중이면 조준을 취소하고 그 마법의 룬 수 × 1초 갈무리
        /// <param name="context">입력 정보 (안 씀)</param>
        void OnCancelPressed(InputAction.CallbackContext context)
        {
            if (_state != CastState.Aiming) return;
            // 취소한 마법의 룬 수
            int runes = _aim.Tier;
            HideAim();
            _draw.Recover(runes);
        }
        #endregion

        #region PlaySuccess - 받아들인 주문을 알림 (상태가 성공 사운드를 2D로 냄. 소리를 안 넣었으면 조용히 넘어감)
        /// <param name="cast">받아들여진 주문</param>
        void PlaySuccess(FieldCastSpec cast) => CastAccepted?.Invoke(cast);
        #endregion

        #region TryMakeCast - 완성한 마법으로 현장 값을 만듦. 두루마리·현장 효과 없는 주문·혼자 효과 없는 룬이면 알림 후 false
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

        #region CanCast - 마나가 모자라면 알림 후 false
        /// <param name="cast">쓸 주문</param>
        bool CanCast(FieldCastSpec cast)
        {
            if (Mana >= cast.ManaCost) return true;
            Note(NoManaKey);
            return false;
        }
        #endregion

        #region StartAim - 3초 조준 시작: 이동만 잠그고 시점은 푸는 알림, 조준 원·글을 켬
        /// <param name="cast">조준할 주문</param>
        void StartAim(FieldCastSpec cast)
        {
            _aim = cast;
            _aimLeft = AimSeconds;
            _aimShown = -1;
            _state = CastState.Aiming;
            ControlLockChanged?.Invoke(true, false);
            RefreshCrosshair();
            _hud.AimRing.SetActive(true);
            RefreshAimText();
        }
        #endregion

        #region UpdateAim - 조준 남은 시간을 셈. 다 되면 발사, 아니면 조준 글 갱신
        /// <param name="dt">프레임 시간 (초)</param>
        void UpdateAim(float dt)
        {
            _aimLeft -= dt;
            if (_aimLeft <= 0f)
            {
                Fire();
                return;
            }
            RefreshAimText();
        }
        #endregion

        #region RefreshAimText - 조준 글 "이름 · 남은 초 · 좌클릭 시전 · 우클릭 취소" (0.1초가 바뀔 때만 다시 씀)
        void RefreshAimText()
        {
            // 보일 남은 시간 (0.1초 단위)
            int tenths = Mathf.CeilToInt(Mathf.Max(0f, _aimLeft) * 10f);
            if (tenths == _aimShown) return;
            _aimShown = tenths;
            // 조준 글의 String Reference
            var text = _hud.AimText.StringReference;
            text.SetReference(Table, AimKey);
            text.Arguments = new object[] { _aim.Name, (tenths / 10f).ToString("F1", CultureInfo.InvariantCulture) };
            _hud.AimText.gameObject.SetActive(true);
            _hud.AimText.RefreshString();
        }
        #endregion

        #region Fire - 조준을 끝내고, 마나를 다시 보고 되면 시전
        void Fire()
        {
            if (_state != CastState.Aiming) return;
            // 쏠 주문 (HideAim이 상태를 바꾸기 전에 꺼냄)
            FieldCastSpec cast = _aim;
            HideAim();
            if (CanCast(cast)) Cast(cast);
        }
        #endregion

        #region HideAim - 조준을 끝냄: 이동·시점 잠금을 풀고 조준 원·글을 끄고 조준점을 맞춤
        void HideAim()
        {
            if (_state == CastState.Aiming) _state = CastState.Idle;
            UnlockPlayer();
            if (_hud == null) return;
            _hud.AimRing.SetActive(false);
            _hud.AimText.gameObject.SetActive(false);
            RefreshCrosshair();
        }
        #endregion

        #region Cast - 마나를 쓰고 효과를 냄: 탄·폭발 탄·물탄·부채꼴 세 발·화염 벽은 효과 서비스가, 방호막은 여기서. 효과 프리팹이 있으면 입힘
        /// <param name="cast">쓸 주문</param>
        void Cast(FieldCastSpec cast)
        {
            Mana -= cast.ManaCost;
            if (cast.Effect != SpellFieldEffect.Shield)
            {
                _effects.Apply(cast, cast.Power);
                return;
            }
            _shieldLeft = cast.Duration;
            ShieldChanged?.Invoke(cast.Power);
            ShowShield(cast.EffectPrefab);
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

### `Assets/Scripts/Player/HandsController.cs`

현장 시전 잠금을 손이 받아 코덱스를 펼쳤는지에 맞춰 넣음 (펼친 채 조준하면 커서를 잠그고 시점을 풂). 코덱스 갈무리 중엔 못 덮고 못 걸음.

**추가/변경 내용:**

1. 클래스 summary 교체:

```csharp
    /// <summary>1인칭 두 손 (Player 프리팹 Head/Hands): 왼손에 코덱스, 오른손에 지팡이. 코덱스 키(C)를 누르면 왼손이 올라오며 코덱스가 눈앞에 펼쳐짐 (화면을 다 가리지 않는 월드 물건, 시간은 계속 흐름). 다시 누르거나 Esc·닫기 버튼이면 덮고 내림 (코덱스 갈무리 중엔 못 덮음). 펼친 동안 시점·상호작용을 막고 걷기는 됨 (그리는 중·갈무리 중엔 걷기도 막음). 현장 시전 잠금(조준·갈무리)은 상태가 SetCastLock으로 넣고, 펼친 채 조준하면 커서를 잠그고 시점을 풂 (그동안 코덱스 입력은 막음). 처음엔 꺼져 있고 켜고 끄는 건 상태가 함. 여관 방에서 손을 비우는 것, 화면 글자는 상태가 함</summary>
```

2. `_raise` 필드 아래에 추가:

```csharp

        /// <summary>펼친 코덱스에서 '마법 발동'을 쓸 수 있는지 (숲만)</summary>
        bool _canCast;

        /// <summary>현장 시전 이동 잠금 (조준·갈무리)</summary>
        bool _castMove;

        /// <summary>현장 시전 시점 잠금 (갈무리)</summary>
        bool _castLook;
```

3. `PracticeJudged` 이벤트 교체:

```csharp
        /// <summary>손에 든 코덱스의 연습·따라 그리기 마법진 완성 (다중 룬 마법, 룬 주문의 룬. 둘 중 하나). 상태가 소리·튜토리얼을 맡음</summary>
        public event Action<SpellSO, RuneSO> PracticeCompleted
        {
            add => _book.PracticeCompleted += value;
            remove => _book.PracticeCompleted -= value;
        }

        /// <summary>손에 든 코덱스의 '마법 발동' 마법진 완성 (다중 룬 마법, 룬 주문의 룬. 둘 중 하나). 상태가 현장 시전에 넘김</summary>
        public event Action<SpellSO, RuneSO> MagicCast
        {
            add => _book.MagicCast += value;
            remove => _book.MagicCast -= value;
        }
```

4. `Init` region 교체:

```csharp
        #region Init - 코덱스·연구 캡슐과 '마법 발동'을 쓸 수 있는지 받고 손에 든 코덱스 표지를 채움
        /// <param name="codex">익힌 룬·등록한 마법을 맡는 코덱스 캡슐</param>
        /// <param name="research">가진 연구·공부를 맡는 연구 캡슐</param>
        /// <param name="playerName">표지에 쓸 플레이어 이름</param>
        /// <param name="runes">룬 전부 (표지·마법진 장식)</param>
        /// <param name="canCast">'마법 발동'을 쓸 수 있는지 (숲 true, 전초기지 false)</param>
        public void Init(CodexService codex, ResearchService research, string playerName, IReadOnlyList<RuneSO> runes, bool canCast)
        {
            _codex = codex ?? throw new ArgumentNullException(nameof(codex));
            _research = research ?? throw new ArgumentNullException(nameof(research));
            _canCast = canCast;
            _book.ShowCover(playerName, runes);
        }
        #endregion
```

5. `SetHeld` region 아래에 추가:

```csharp

        #region SetCastLock - 현장 시전 잠금 (조준: 이동만, 갈무리: 이동·시점). 잠긴 동안 코덱스 입력을 막음. 덮었으면 그대로 플레이어에 넣고, 펼쳤으면 조준 중에만 커서를 잠그고 시점을 풂 (걷기는 코덱스 그리기·갈무리까지 봄)
        /// <param name="move">이동 잠금</param>
        /// <param name="look">시점 잠금</param>
        public void SetCastLock(bool move, bool look)
        {
            _castMove = move;
            _castLook = look;
            _book.SetCastBlocked(move || look);
            if (!IsReading)
            {
                _player.MoveLocked = move;
                _player.LookLocked = look;
                return;
            }
            // 펼친 채 조준 중인지 (이동만 잠김)
            bool aiming = move && !look;
            Cursor.lockState = aiming ? CursorLockMode.Locked : CursorLockMode.None;
            _player.LookLocked = !aiming;
            _player.MoveLocked = move || _book.IsCasting || _book.IsLocked;
        }
        #endregion
```

6. `Update`: region 설명 `펼쳐 보며 그리는 중엔 걷기도 막음 (실전 시전과 같게)` → `펼쳐 보며 그리는 중·갈무리 중·현장 시전 이동 잠금 중엔 걷기도 막음`, 첫 줄 → `if (IsReading) _player.MoveLocked = _book.IsCasting || _book.IsLocked || _castMove;`
7. `Read`: `_book.Open(_codex, _research, Close);` → `_book.Open(_codex, _research, Close, _canCast);`
8. `Close`: region 설명 `장을 넘기는 중이면 무시` → `장을 넘기는 중·코덱스 갈무리 중이면 무시`, 첫 줄 → `if (!IsReading || _book.IsBusy || _book.IsLocked) return;`
9. `SetReading`: region 설명 `덮으면 되돌림. 상태에 알림` → `덮으면 되돌림 (현장 시전 잠금은 남김). 상태에 알림`. 잠금 세 줄 교체:

```csharp
            _player.LookLocked = on || _castLook;
            _player.MoveLocked = _castMove;
            _detector.enabled = !on && !_castLook;
```

### `Assets/Scripts/Creation/CharacterCreationController.cs`

1단계 룬은 카드 없이 다 익히고, 2단계 룬만 카드로 3개 고름.

**추가/변경 내용:**

1. 클래스 summary `룬마다 카드를 만들어` → `2단계 룬마다 카드를 만들어`, `확정 검사·이름·고른 룬을 알려 줌` → `1단계 룬은 카드 없이 다 익힘. 확정 검사·이름·익힐 룬(1단계 전부 + 고른 2단계)을 알려 줌`
2. `StartRuneCount` 교체:

```csharp
        /// <summary>캐릭터 생성에서 고를 2단계 룬 수</summary>
        public const int StartRuneCount = 3;

        /// <summary>다 익히는 룬 단계</summary>
        const int StarterTier = 1;

        /// <summary>카드로 골라 익히는 룬 단계</summary>
        const int ChoiceTier = 2;
```

3. `_cards` 필드 아래에 추가:

```csharp

        /// <summary>카드 없이 다 익히는 1단계 룬 (룬 목록 순서)</summary>
        readonly List<RuneSO> _starters = new();
```

4. `ChosenRunes`: region 설명 → `ChosenRunes - 익힐 룬: 1단계 룬 전부 + 고른 2단계 룬 (룬 목록·카드 순서, 복사본)`, 목록 만드는 두 줄 교체:

```csharp
            // 익힐 룬 (1단계 먼저)
            var chosen = new List<RuneSO>(_starters);
```

5. `CreateCards`: region 설명 `룬마다 카드를 만들어` → `1단계 룬은 다 익힐 룬으로 적고, 2단계 룬마다 카드를 만들어`. `if (rune == null) continue;` 아래에 추가:

```csharp
                if (rune.Tier == StarterTier)
                {
                    _starters.Add(rune);
                    continue;
                }
                if (rune.Tier != ChoiceTier) continue;
```

### `Assets/Scripts/Managers/DataManager.cs`

**추가/변경 내용:**

1. `_runes` summary `생성 화면 카드·코덱스` → `생성 화면 카드(2단계)·코덱스`, `_spells` summary `이 순서가 인식기 비교 순서` → `이 순서대로 코덱스 다중 룬 마법 장이 나옴`, `_castFailSound` summary → `시전 실패 사운드 (Boot에서 연결. 비면 무음. 지금은 쓰는 곳 없음: 마법진 칸 판정엔 실패가 없음)`
2. `InitSingleton` region 설명 끝 `그림 획 없음·점 2개 미만 획` → `룬 그림·결합 재료·띠 자리`. `var ids = ...` 아래에 추가:

```csharp
            // 지금까지 본 띠 자리의 룬 (빈 자리는 null)
            var bands = new RuneSO[MagicCircleLayoutCalculator.BandCount];
```

   룬 루프 끝 두 갈래 (`else if (rune.Strokes.Count == 0)` 그림 획 없음 에러와 `else` 아래 `foreach (StrokeEntry stroke in rune.Strokes)` 점 2개 미만 검사) 교체:

```csharp
                else
                    ValidateRuneShape(rune, bands);
```
3. `InitSingleton` region 아래에 추가:

```csharp

        #region ValidateRuneShape - 룬 모양 검사: 그림 룬은 그림 획·띠 자리(0~22, 겹침 없음), 결합 룬은 재료(빈 칸·룬 목록에 없음)와 그림 없음
        /// <param name="rune">검사할 룬</param>
        /// <param name="bands">지금까지 본 띠 자리의 룬 (이 룬 자리를 채움)</param>
        void ValidateRuneShape(RuneSO rune, RuneSO[] bands)
        {
            if (rune.Materials.Count > 0)
            {
                if (rune.Strokes.Count > 0) Debug.LogError($"[Data] {rune.name}는 결합 룬인데 룬 그림도 있음");
                foreach (RuneSO material in rune.Materials)
                    if (material == null) Debug.LogError($"[Data] {rune.name}의 결합 재료 칸 비어 있음");
                    else if (Array.IndexOf(_runes, material) < 0) Debug.LogError($"[Data] {rune.name}의 결합 재료 {material.name}가 룬 목록에 없음");
                return;
            }
            if (rune.Strokes.Count == 0)
            {
                Debug.LogError($"[Data] {rune.name}의 룬 그림·결합 재료 둘 다 없음");
                return;
            }
            if (rune.Band < 0 || rune.Band >= bands.Length)
                Debug.LogError($"[Data] {rune.name}의 띠 자리 없음 ({rune.Band})");
            else if (bands[rune.Band] != null)
                Debug.LogError($"[Data] 띠 자리 겹침: {rune.Band} ({bands[rune.Band].name}, {rune.name})");
            else
                bands[rune.Band] = rune;
        }
        #endregion
```

4. `ValidateSpells`: region 설명 `비었으면 경고(책상 연습에 비교할 그림이 없음)` → `비었으면 경고(코덱스에 다중 룬 마법이 없음)`, `그림 부분 없음, 부분 검사` → `룬 없음, 룬 검사`. 경고 글 → `"[Data] 주문 목록 비어 있음. 코덱스에 다중 룬 마법이 없음"`. 부분 검사 두 갈래 교체:

```csharp
                else if (spell.Runes.Count == 0)
                    Debug.LogError($"[Data] {spell.name}의 룬 없음");
                else
                    ValidateSpellRunes(spell);
```

5. `ValidateParts` region을 교체:

```csharp
        #region ValidateSpellRunes - 주문 룬 검사: 룬 빔·룬 목록에 없음·같은 룬 두 번
        /// <param name="spell">검사할 주문</param>
        void ValidateSpellRunes(SpellSO spell)
        {
            // 이 주문에서 이미 본 룬
            var seen = new HashSet<RuneSO>();
            foreach (RuneSO rune in spell.Runes)
            {
                if (rune == null)
                {
                    Debug.LogError($"[Data] {spell.name}의 룬 칸 비어 있음");
                    continue;
                }
                if (_runes == null || Array.IndexOf(_runes, rune) < 0)
                    Debug.LogError($"[Data] {spell.name}의 {rune.name}가 룬 목록에 없음");
                if (!seen.Add(rune))
                    Debug.LogError($"[Data] {spell.name}에 {rune.name}가 둘 이상");
            }
        }
        #endregion
```

### `Assets/Scripts/Flow/FieldState.cs`

**추가/변경 내용:**

1. `_view.Cast.Init(_codex, _service, _view.PlayerUnit);` → `_view.Cast.Init(_service, _view.PlayerUnit);`. `_view.Cast.CastFailed += OnCastFailed;`와 나갈 때 `-=` 줄 지움
2. `_view.Hands.Init(..., DataManager.Instance.Runes);` → 끝 인자에 `, true` 추가. `_view.Hands.PracticeJudged += OnPracticeJudged;` → 아래 두 줄 (나갈 때도 `-=` 두 줄):

```csharp
            _view.Hands.PracticeCompleted += OnPracticeCompleted;
            _view.Hands.MagicCast += OnMagicCast;
```

3. `UIManager.Instance.SetCodexSource(_codex, run.PlayerName);` → `UIManager.Instance.SetCodexSource(_codex, run.PlayerName, DataManager.Instance.Runes);`
4. `OnCastFailed` region 지움
5. `OnCastControlLock`·`OnCastInteractLock` region 교체:

```csharp
        #region OnCastControlLock - 현장 시전이 조작 잠금을 바꿈 (조준·갈무리): 손에 넣음 (손이 코덱스를 펼쳤는지에 맞춰 플레이어 이동·시점·커서를 맞춤. 씬이 내려갔으면 무시)
        /// <param name="move">이동 잠금</param>
        /// <param name="look">시점 잠금</param>
        void OnCastControlLock(bool move, bool look)
        {
            if (_view == null) return;
            _view.Hands.SetCastLock(move, look);
        }
        #endregion

        #region OnCastInteractLock - 현장 시전 갈무리 동안 상호작용을 막음: 상호작용 감지기를 끄고 켬 (코덱스를 펼쳐 보는 중이면 꺼 둔 채. 씬이 내려갔으면 무시)
        /// <param name="locked">막을지</param>
        void OnCastInteractLock(bool locked)
        {
            if (_view == null) return;
            _view.Detector.enabled = !locked && !_view.Hands.IsReading;
        }
        #endregion
```

6. `OnReadingChanged`·`OnPracticeJudged` region 교체:

```csharp
        #region OnReadingChanged - 손에 든 코덱스를 펼치거나 덮음 (손 알림): 펼친 동안 조준점을 숨김, 펼치면 코덱스 튜토리얼 배움 (Play를 끌 때처럼 HUD가 먼저 지워졌으면 무시)
        /// <param name="reading">펼쳤는지</param>
        void OnReadingChanged(bool reading)
        {
            if (_view == null || _view.Hud == null) return;
            _view.Cast.SetReading(reading);
            if (reading) TutorialManager.Instance.MarkLearned(CodexTutorialId);
        }
        #endregion

        #region OnPracticeCompleted - 손에 든 코덱스의 연습·따라 그리기 마법진 완성 (코덱스 알림): 그 주문의 성공 사운드 (책상과 같게. 소리를 안 넣었으면 조용히 넘어감), 주문 그리기 배움
        /// <param name="spell">완성한 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">완성한 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        void OnPracticeCompleted(SpellSO spell, RuneSO rune)
        {
            // 소리를 낼 곳 (없으면 무음)
            AudioManager audio = AudioManager.Instance;
            if (audio != null) audio.Play(spell != null ? spell.SuccessSound : rune != null ? rune.SuccessSound : null);
            TutorialManager.Instance.MarkLearned(DrawTutorialId);
        }
        #endregion

        #region OnMagicCast - 손에 든 코덱스의 '마법 발동' 마법진 완성 (코덱스 알림): 현장 시전에 넘김 (소리는 받아들일 때), 주문 그리기 배움 (씬이 내려갔으면 무시)
        /// <param name="spell">완성한 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">완성한 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        void OnMagicCast(SpellSO spell, RuneSO rune)
        {
            if (_view == null) return;
            _view.Cast.Accept(spell, rune);
            TutorialManager.Instance.MarkLearned(DrawTutorialId);
        }
        #endregion
```

### `Assets/Scripts/Flow/HubState.cs`

**추가/변경 내용:**

1. `_view.Codex.PracticeJudged += OnPracticeJudged;` → `_view.Codex.PracticeCompleted += OnPracticeCompleted;` (나갈 때 `-=`도)
2. `_view.Hands.Init(..., DataManager.Instance.Runes);` → 끝 인자에 `, false` 추가. `_view.Hands.PracticeJudged += OnPracticeJudged;` → `_view.Hands.PracticeCompleted += OnPracticeCompleted;` (나갈 때 `-=`도)
3. `UIManager.Instance.SetCodexSource(_codex, run.PlayerName);` → `UIManager.Instance.SetCodexSource(_codex, run.PlayerName, DataManager.Instance.Runes);`
4. `OnPracticeJudged` region 교체:

```csharp
        #region OnPracticeCompleted - 책상·손에 든 코덱스의 연습·따라 그리기 마법진 완성 (코덱스 알림): 그 주문의 성공 사운드 (소리를 안 넣었으면 조용히 넘어감), 주문 그리기 배움
        /// <param name="spell">완성한 다중 룬 마법 (룬 주문이면 null)</param>
        /// <param name="rune">완성한 룬 주문의 룬 (다중 룬 마법이면 null)</param>
        void OnPracticeCompleted(SpellSO spell, RuneSO rune)
        {
            // 소리를 낼 곳 (없으면 무음)
            AudioManager audio = AudioManager.Instance;
            if (audio != null) audio.Play(spell != null ? spell.SuccessSound : rune != null ? rune.SuccessSound : null);
            TutorialManager.Instance.MarkLearned(DrawTutorialId);
        }
        #endregion
```

### `Assets/Scripts/Hub/Desk/DeskService.cs`

**추가/변경 내용:**

1. `_codex.Open(codex, research, TryLeave)` → `_codex.Open(codex, research, TryLeave, false)`

### 지울 파일 (각 `.meta`도)

- `Assets/Scripts/Spell/SpellRecognitionCalculator.cs`
- `Assets/Scripts/Spell/SpellCandidateEntry.cs`
- `Assets/Scripts/Spell/SpellShapeEntry.cs`
- `Assets/Scripts/Spell/SpellJudgeSpec.cs` (`SpellJudgeReason` 포함)
- `Assets/Scripts/Spell/SpellPartEntry.cs`
- `Assets/Scripts/Spell/StrokeEntry.cs`
- `Assets/Scripts/Spell/Draw/SpellJudgeTextCalculator.cs`
- `Assets/Tests/EditMode/SpellRecognitionCalculatorTests.cs`

### `Assets/Tests/EditMode/MagicCircleLayoutCalculatorTests.cs` (새 파일)

```csharp
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mage.Tests
{
    /// <summary>마법진 배치 확인: 룬 그림 읽기(y 뒤집기·획 나누기), 룬 주문은 가운데 크게, 다중 룬 마법은 핵심·확장 띠, 결합 룬 재료는 맞붙은 원, 원소가 둘이면 같은 카테고리 안을 거꾸로, 시험 마법은 룬 그림이 자기 틀 안·서로 안 닿음, 장식 (룬 그림·차례·띠 자리는 Assets/Data/Runes와 같음)</summary>
    public sealed class MagicCircleLayoutCalculatorTests
    {
        /// <summary>좌표 비교 허용 오차 (마법진 단위)</summary>
        const float Tolerance = 0.01f;

        /// <summary>장식 획 수 (룬 그림 없이): 원 셋 + 마름모 23 + 톱니 안 원·톱니·톱니 바깥 원·맨 바깥 원 + 보석 8개 × 원 둘</summary>
        const int BareDecorationCount = 3 + 23 + 4 + 16;

        /// <summary>테스트가 만든 룬 (끝나면 지움)</summary>
        readonly List<RuneSO> _made = new();

        /// <summary>마나 룬</summary>
        RuneSO _mana;

        /// <summary>흙 룬</summary>
        RuneSO _earth;

        /// <summary>물 룬</summary>
        RuneSO _water;

        /// <summary>불 룬</summary>
        RuneSO _fire;

        /// <summary>속도 룬</summary>
        RuneSO _velocity;

        /// <summary>밀도 룬</summary>
        RuneSO _density;

        /// <summary>원 룬</summary>
        RuneSO _circle;

        /// <summary>구 룬 (원 + 밀도)</summary>
        RuneSO _sphere;

        /// <summary>필드 룬 (좌표 + 확산)</summary>
        RuneSO _field;

        /// <summary>자신 룬</summary>
        RuneSO _self;

        /// <summary>특정 물체 룬</summary>
        RuneSO _target;

        /// <summary>감소 룬</summary>
        RuneSO _decrease;

        #region SetUp - 시험 마법에 드는 룬을 만듦
        [SetUp]
        public void SetUp()
        {
            _mana = MakeRune("mana", RuneCategory.Element, 1, 0, 13, "M-.65,-.9L0,.9L.65,-.9M-.4,-.2L.4,-.2");
            _earth = MakeRune("earth", RuneCategory.Element, 2, 1, 3, "M0,.8L.85,-.65L-.85,-.65ZM-.9,.05L.9,.05");
            _water = MakeRune("water", RuneCategory.Element, 2, 2, 21, "M-.2,.9L-.2,-.9L.3,-.5M-.2,-.45L.3,-.05");
            _fire = MakeRune("fire", RuneCategory.Element, 2, 4, 16, "M-.7,-.85L0,0L-.7,.85M0,-.9L0,.9M.7,-.85L0,0L.7,.85");
            _velocity = MakeRune("velocity", RuneCategory.Physics, 1, 10, 10, "M-.35,.9L-.35,-.9L.35,-.45L-.35,0L.4,.9");
            _density = MakeRune("density", RuneCategory.Physics, 2, 11, 8, "M-.3,-.9L-.3,.9M-.3,-.45L.35,0L-.3,.45");
            _circle = MakeRune("circle", RuneCategory.Shape, 2, 17, 2, "M0,-.85L.85,0L0,.85L-.85,0Z");
            _sphere = MakeRune("sphere", RuneCategory.Shape, 3, 19, -1, string.Empty, _circle, _density);
            // 필드 재료 (좌표, 확산)
            RuneSO coordinate = MakeRune("coordinate", RuneCategory.Target, 2, 21, 17, "M-.75,-.85L0,.45L.75,-.85M-.5,.8L.5,.8");
            RuneSO spread = MakeRune("spread", RuneCategory.Operation, 3, 29, 12, "M-.45,-.5L-.95,0L-.45,.5M-.95,0L.95,0M.45,-.5L.95,0L.45,.5");
            _field = MakeRune("field", RuneCategory.Shape, 4, 20, -1, string.Empty, coordinate, spread);
            _self = MakeRune("self", RuneCategory.Target, 1, 22, 6, "M-.45,.9L-.45,-.9L.45,.25M.45,.9L.45,-.9L-.45,.25");
            _target = MakeRune("target", RuneCategory.Target, 2, 23, 0, "M0,.9L0,-.9M-.5,-.35L0,-.9L.5,-.35");
            _decrease = MakeRune("decrease", RuneCategory.Operation, 2, 27, 14, "M-.9,-.67L0,.23L.9,-.67M-.9,-.23L0,.67L.9,-.23");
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

        #region ParseGlyphFlipsYAndSplitsStrokes - 흙 그림: Z로 닫은 세모와 가로선 둘, y는 위가 +
        [Test]
        public void ParseGlyphFlipsYAndSplitsStrokes()
        {
            // 읽은 획
            Vector2[][] strokes = MagicCircleLayoutCalculator.ParseGlyph("M0,.8L.85,-.65L-.85,-.65ZM-.9,.05L.9,.05");
            Assert.That(strokes.Length, Is.EqualTo(2));
            Assert.That(strokes[0], Is.EqualTo(new[] { new Vector2(0f, -0.8f), new Vector2(0.85f, 0.65f), new Vector2(-0.85f, 0.65f), new Vector2(0f, -0.8f) }));
            Assert.That(strokes[1], Is.EqualTo(new[] { new Vector2(-0.9f, -0.05f), new Vector2(0.9f, -0.05f) }));
        }
        #endregion

        #region ParseGlyphEmptyHasNoStrokes - 빈 글자는 획 없음
        [Test]
        public void ParseGlyphEmptyHasNoStrokes()
        {
            Assert.That(MagicCircleLayoutCalculator.ParseGlyph(string.Empty), Is.Empty);
            Assert.That(MagicCircleLayoutCalculator.ParseGlyph(null), Is.Empty);
        }
        #endregion

        #region SingleRuneIsLargeInTheCore - 룬 주문은 가운데에 크게 (그림 배율 30 × 1.55 × 0.8, 틀 = 가운데 겹원 43 × 1.55), 바탕은 가운데 겹원 둘뿐
        [Test]
        public void SingleRuneIsLargeInTheCore()
        {
            // 불 룬 주문 배치
            MagicCircleSpec spec = MagicCircleLayoutCalculator.Build(new[] { _fire });
            Assert.That(spec.Slots.Count, Is.EqualTo(1));
            // 하나뿐인 칸
            MagicCircleSlotSpec slot = spec.Slots[0];
            Assert.That(slot.Rune, Is.SameAs(_fire));
            Assert.That(slot.Center.magnitude, Is.LessThan(Tolerance));
            Assert.That(slot.Scale, Is.EqualTo(37.2f).Within(Tolerance));
            Assert.That(slot.FrameInner, Is.EqualTo(0f));
            Assert.That(slot.FrameOuter, Is.EqualTo(66.65f).Within(Tolerance));
            Assert.That(slot.Template.Count, Is.EqualTo(_fire.Strokes.Count));
            Assert.That(spec.Frame.Count, Is.EqualTo(2));
        }
        #endregion

        #region FlameShotPutsFireInTheCoreAndVelocityOnTop - 화염 투사: 순서와 상관없이 불이 가운데, 속도가 맨 위 확장 띠 (틀은 안쪽 원 65 ~ 장식 안쪽 원 142)
        [Test]
        public void FlameShotPutsFireInTheCoreAndVelocityOnTop()
        {
            // 화염 투사 배치 (속도를 먼저 넣음)
            MagicCircleSpec spec = MagicCircleLayoutCalculator.Build(new[] { _velocity, _fire });
            Assert.That(spec.Slots.Count, Is.EqualTo(2));
            Assert.That(spec.Slots[0].Rune, Is.SameAs(_fire));
            Assert.That(spec.Slots[1].Rune, Is.SameAs(_velocity));
            Assert.That(Vector2.Distance(spec.Slots[1].Center, new Vector2(0f, 102f)), Is.LessThan(Tolerance));
            Assert.That(spec.Slots[1].FrameInner, Is.EqualTo(65f));
            Assert.That(spec.Slots[1].FrameOuter, Is.EqualTo(142f));
        }
        #endregion

        #region CombinedRuneMembersTouch - 화염구의 구(원 + 밀도): 재료마다 칸, 재료 원(반지름 20)이 맞붙음, 틀은 자기 원
        [Test]
        public void CombinedRuneMembersTouch()
        {
            // 화염구 배치
            MagicCircleSpec spec = MagicCircleLayoutCalculator.Build(new[] { _fire, _density, _velocity, _target, _sphere });
            Assert.That(spec.Slots.Count, Is.EqualTo(6));
            // 구 재료 칸 (불 → 특정 물체 → 구 차례)
            MagicCircleSlotSpec circle = spec.Slots[2], density = spec.Slots[3];
            Assert.That(circle.Rune, Is.SameAs(_circle));
            Assert.That(density.Rune, Is.SameAs(_density));
            Assert.That(Vector2.Distance(circle.Center, density.Center), Is.EqualTo(40f).Within(Tolerance));
            Assert.That(circle.FrameOuter, Is.EqualTo(20f));
            Assert.That(Vector2.Distance(circle.FrameCenter, circle.Center), Is.LessThan(Tolerance));
        }
        #endregion

        #region TwoElementsReverseInsideTheCategory - 마나 탄에 물을 더하면 원소가 둘이라 높은 단계 먼저: 물이 가운데, 마나가 확장 띠
        [Test]
        public void TwoElementsReverseInsideTheCategory()
        {
            // 물 + 마나 배치
            MagicCircleSpec spec = MagicCircleLayoutCalculator.Build(new[] { _mana, _water });
            Assert.That(spec.Slots[0].Rune, Is.SameAs(_water));
            Assert.That(spec.Slots[1].Rune, Is.SameAs(_mana));
        }
        #endregion

        #region TestSpellGlyphsStayInsideTheirFrames - 시험 마법(화염 투사·화염구·방호막·마나 탄): 모든 칸의 룬 그림이 자기 틀 안
        [Test]
        public void TestSpellGlyphsStayInsideTheirFrames()
        {
            foreach (RuneSO[] runes in TestSpells())
                foreach (MagicCircleSlotSpec slot in MagicCircleLayoutCalculator.Build(runes).Slots)
                    foreach (Vector2[] stroke in slot.Template)
                        foreach (Vector2 point in stroke)
                            Assert.That(slot.IsInside(point, 0f), Is.True, $"{slot.Rune.Id} {point}");
        }
        #endregion

        #region TestSpellGlyphsDoNotTouch - 시험 마법: 서로 다른 칸의 룬 그림 점은 2보다 멂
        [Test]
        public void TestSpellGlyphsDoNotTouch()
        {
            foreach (RuneSO[] runes in TestSpells())
            {
                // 이 마법 칸
                IReadOnlyList<MagicCircleSlotSpec> slots = MagicCircleLayoutCalculator.Build(runes).Slots;
                for (int i = 0; i < slots.Count; i++)
                    for (int j = i + 1; j < slots.Count; j++)
                        Assert.That(MinDistance(slots[i], slots[j]), Is.GreaterThan(2f), $"{slots[i].Rune.Id} - {slots[j].Rune.Id}");
            }
        }
        #endregion

        #region DecorationIsFixedAndAddsBandGlyphs - 장식: 룬 없이 46획, 띠 자리 있는 그림 룬마다 그 그림 획이 더해짐 (결합 룬은 안 들어감), 맨 바깥은 반지름 198
        [Test]
        public void DecorationIsFixedAndAddsBandGlyphs()
        {
            Assert.That(MagicCircleLayoutCalculator.Decoration(null).Count, Is.EqualTo(BareDecorationCount));
            // 불·흙·구가 든 장식
            List<Vector2[]> decoration = MagicCircleLayoutCalculator.Decoration(new[] { _fire, _earth, _sphere });
            Assert.That(decoration.Count, Is.EqualTo(BareDecorationCount + _fire.Strokes.Count + _earth.Strokes.Count));
            // 가장 먼 점 거리
            float farthest = 0f;
            foreach (Vector2[] stroke in decoration)
                foreach (Vector2 point in stroke) farthest = Mathf.Max(farthest, point.magnitude);
            Assert.That(farthest, Is.EqualTo(MagicCircleLayoutCalculator.Radius).Within(Tolerance));
        }
        #endregion

        #region TestSpells - 시험 마법 룬 (화염 투사, 화염구, 방호막, 마나 탄)
        IEnumerable<RuneSO[]> TestSpells()
        {
            yield return new[] { _fire, _velocity };
            yield return new[] { _fire, _density, _velocity, _target, _sphere };
            yield return new[] { _field, _velocity, _decrease, _self };
            yield return new[] { _mana, _velocity };
        }
        #endregion

        #region MinDistance - 두 칸 룬 그림 점 사이 가장 가까운 거리
        /// <param name="a">칸</param>
        /// <param name="b">칸</param>
        static float MinDistance(MagicCircleSlotSpec a, MagicCircleSlotSpec b)
        {
            // 지금까지 가장 가까운 거리
            float best = float.PositiveInfinity;
            foreach (Vector2[] sa in a.Template)
                foreach (Vector2 pa in sa)
                    foreach (Vector2[] sb in b.Template)
                        foreach (Vector2 pb in sb) best = Mathf.Min(best, Vector2.Distance(pa, pb));
            return best;
        }
        #endregion

        #region MakeRune - 룬 SO를 만들어 직렬화 필드를 넣음 (끝나면 지움)
        /// <param name="id">id</param>
        /// <param name="category">카테고리</param>
        /// <param name="tier">단계</param>
        /// <param name="order">룬 그림 차례</param>
        /// <param name="band">장식 띠 자리 (결합 룬은 -1)</param>
        /// <param name="glyph">룬 그림 경로 글자 (결합 룬은 빔)</param>
        /// <param name="materials">결합 재료 (그림 룬은 없음)</param>
        RuneSO MakeRune(string id, RuneCategory category, int tier, int order, int band, string glyph, params RuneSO[] materials)
        {
            // 만든 룬
            var rune = ScriptableObject.CreateInstance<RuneSO>();
            _made.Add(rune);
            // 룬 직렬화 값
            var data = new SerializedObject(rune);
            data.FindProperty("_id").stringValue = id;
            data.FindProperty("_category").intValue = (int)category;
            data.FindProperty("_tier").intValue = tier;
            data.FindProperty("_order").intValue = order;
            data.FindProperty("_band").intValue = band;
            data.FindProperty("_glyph").stringValue = glyph;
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

### `Assets/Tests/EditMode/SpellSlotJudgeCalculatorTests.cs` (새 파일)

```csharp
using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage.Tests
{
    /// <summary>마법진 칸 판정 확인 (불 룬 주문 칸, 그림 배율 37.2, 틀 반지름 66.65): 룬 그림을 그대로 그리면 켜짐, 덜 그리면 그대로, 틀을 넘으면 지움, 먼 선이면 지움, 획은 가장 가까운 칸으로</summary>
    public sealed class SpellSlotJudgeCalculatorTests
    {
        /// <summary>테스트가 만든 룬 (끝나면 지움)</summary>
        readonly List<RuneSO> _made = new();

        /// <summary>불 룬 (획 셋)</summary>
        RuneSO _fire;

        /// <summary>속도 룬</summary>
        RuneSO _velocity;

        /// <summary>불 룬 주문 칸</summary>
        MagicCircleSlotSpec _slot;

        #region SetUp - 불·속도 룬을 만들고 불 룬 주문 칸을 잡음
        [SetUp]
        public void SetUp()
        {
            _fire = MakeRune("fire", RuneCategory.Element, 2, 4, "M-.7,-.85L0,0L-.7,.85M0,-.9L0,.9M.7,-.85L0,0L.7,.85");
            _velocity = MakeRune("velocity", RuneCategory.Physics, 1, 10, "M-.35,.9L-.35,-.9L.35,-.45L-.35,0L.4,.9");
            _slot = MagicCircleLayoutCalculator.Build(new[] { _fire }).Slots[0];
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

        #region TemplateIsLit - 룬 그림을 그대로 그리면 켜짐
        [Test]
        public void TemplateIsLit() =>
            Assert.That(SpellSlotJudgeCalculator.Judge(_slot, _slot.Template), Is.EqualTo(SpellSlotJudge.Lit));
        #endregion

        #region OneStrokeOfThreeIsPending - 불 그림 획 셋 중 하나만 그리면 아직 (선은 남음)
        [Test]
        public void OneStrokeOfThreeIsPending() =>
            Assert.That(SpellSlotJudgeCalculator.Judge(_slot, new[] { _slot.Template[0] }), Is.EqualTo(SpellSlotJudge.Pending));
        #endregion

        #region NothingIsPending - 선이 없으면 아직
        [Test]
        public void NothingIsPending() =>
            Assert.That(SpellSlotJudgeCalculator.Judge(_slot, Array.Empty<Vector2[]>()), Is.EqualTo(SpellSlotJudge.Pending));
        #endregion

        #region StrokeOutsideTheFrameIsCrossed - 룬 그림을 다 그려도 틀(66.65 + 여유 3)을 넘은 선이 있으면 틀 넘음
        [Test]
        public void StrokeOutsideTheFrameIsCrossed()
        {
            // 룬 그림 + 틀 밖까지 그은 선
            var strokes = new List<Vector2[]>(_slot.Template) { new[] { Vector2.zero, new Vector2(0f, 80f) } };
            Assert.That(SpellSlotJudgeCalculator.Judge(_slot, strokes), Is.EqualTo(SpellSlotJudge.Crossed));
        }
        #endregion

        #region FarLineIsStray - 틀 안이어도 룬 그림에서 먼(배율 × 0.35 넘게) 가로선이면 남는 선
        [Test]
        public void FarLineIsStray() =>
            Assert.That(SpellSlotJudgeCalculator.Judge(_slot, new[] { new[] { new Vector2(-40f, -50f), new Vector2(40f, -50f) } }), Is.EqualTo(SpellSlotJudge.Stray));
        #endregion

        #region NearestPicksTheClosestSlot - 화염 투사(불 가운데, 속도 맨 위): 위쪽 획은 속도 칸, 가운데 획은 불 칸, 빈 획·빈 배치는 -1
        [Test]
        public void NearestPicksTheClosestSlot()
        {
            // 화염 투사 배치
            MagicCircleSpec spec = MagicCircleLayoutCalculator.Build(new[] { _fire, _velocity });
            Assert.That(SpellSlotJudgeCalculator.Nearest(spec, new[] { new Vector2(-5f, 95f), new Vector2(5f, 105f) }), Is.EqualTo(1));
            Assert.That(SpellSlotJudgeCalculator.Nearest(spec, new[] { new Vector2(-5f, 0f), new Vector2(5f, 10f) }), Is.EqualTo(0));
            Assert.That(SpellSlotJudgeCalculator.Nearest(spec, Array.Empty<Vector2>()), Is.EqualTo(-1));
            Assert.That(SpellSlotJudgeCalculator.Nearest(default, new[] { Vector2.zero }), Is.EqualTo(-1));
        }
        #endregion

        #region MakeRune - 그림 룬 SO를 만들어 직렬화 필드를 넣음 (끝나면 지움)
        /// <param name="id">id</param>
        /// <param name="category">카테고리</param>
        /// <param name="tier">단계</param>
        /// <param name="order">룬 그림 차례</param>
        /// <param name="glyph">룬 그림 경로 글자</param>
        RuneSO MakeRune(string id, RuneCategory category, int tier, int order, string glyph)
        {
            // 만든 룬
            var rune = ScriptableObject.CreateInstance<RuneSO>();
            _made.Add(rune);
            // 룬 직렬화 값
            var data = new SerializedObject(rune);
            data.FindProperty("_id").stringValue = id;
            data.FindProperty("_category").intValue = (int)category;
            data.FindProperty("_tier").intValue = tier;
            data.FindProperty("_order").intValue = order;
            data.FindProperty("_glyph").stringValue = glyph;
            data.ApplyModifiedPropertiesWithoutUndo();
            return rune;
        }
        #endregion
    }
}
```

---

## Prefab 변경

공통: 새 글자는 `Assets/Localization/Prefabs/LocalizedText.prefab`. 그림 칸(StrokeDrawer)은 Raycast Target 끔.

### `Assets/Prefabs/World/Codex.prefab` (책상 코덱스·손에 든 코덱스가 같이 씀)

1. `PracticePage/DrawArea` (470 × 470, 자식 Board·Guide·Ink·Pen·Hint):
   - `Frame` 새로: `Ink`를 복제해 이름 바꿈, Board 바로 다음. 색 (0.1, 0.06, 0.03, 0.55), 두께 1.5 (장식 + 주문 바탕)
   - `Glyphs` 새로: `Ink`를 복제해 이름 바꿈, Guide 바로 다음. 색 (0.1, 0.06, 0.03, 1), 두께 2.5 (켜진 룬 그림)
   - `Guide` 두께 10 → 4, `Ink` 두께 6 → 3 (띠 룬 그림이 이 칸에서 40px 안팎이라)
   - 자식 차례: Board, Frame, Guide, Glyphs, Ink, Pen, Hint (새 둘은 Ink처럼 칸 전체로 늘림)
2. `PracticePage/Detail` 지움
3. `PracticePage/Modes` 새로 (지운 Detail 자리): RectTransform 아래 늘림 앵커 (anchorMin (0, 0), anchorMax (1, 0), pivot (0.5, 0)), y 16, 높이 34, sizeDelta.x −40. HorizontalLayoutGroup (spacing 16, 가운데, Control Child Size·Force Expand 끔), ToggleGroup (Allow Switch Off 끔). 자식 둘은 `Assets/Prefabs/UI/Toggle.prefab` 인스턴스:
   - `PracticeMode`: 라벨 Codex/`codex.practice.mode.practice`, 글자 크기 22, 체크 칸 28 × 28, Toggle `group` = Modes, Is On 켬
   - `CastMode`: 라벨 Codex/`codex.practice.mode.cast`, 같은 모양, `group` = Modes, Is On 끔
4. `DrawArea`의 `SpellDrawView`: `_frame` → Frame, `_glyphs` → Glyphs (`_detail`은 코드에서 지워져 사라짐)
5. 루트 `CodexView`: `_modes` → Modes, `_practiceMode` → PracticeMode의 Toggle, `_castMode` → CastMode의 Toggle
6. 장 그림 `Drawing` 넷 (룬 주문·다중 룬 마법 장) 두께 6 → 1.5 (완성된 마법진 장식이 촘촘해서)
7. 저장 → 다시 열어 새 칸 다섯 연결 확인. Outpost·Forest 씬의 코덱스 인스턴스에 이 칸들 override가 없는지 확인 (있으면 Revert)

---

## 데이터 변경 (SO 에셋)

### 룬 (`Assets/Data/Runes/`, 34개)

Fire·Water·Line·Spread는 그 자리에서 고침 (GUID·연구 글 키·혼자 던지기 값 그대로: 불 탄 마나 3·위력 9, 물 물탄 마나 4·위력 5·범위 2). Condense·Block·Wall 지움. 나머지 30개 새로. 이름·설명 키는 Rune/`rune.{id}.name`·`rune.{id}.desc`. 새 룬은 연구 글·아이콘·혼자 던지기 없음.

| `_order` | 에셋 | `_id` | 카테고리 | 단계 | 띠 | 그림 (`_glyph`) 또는 결합 재료 (`_materials`) |
|---|---|---|---|---|---|---|
| 0 | Mana | mana | 원소 | 1 | 13 | `M-.65,-.9L0,.9L.65,-.9M-.4,-.2L.4,-.2` |
| 1 | Earth | earth | 원소 | 2 | 3 | `M0,.8L.85,-.65L-.85,-.65ZM-.9,.05L.9,.05` |
| 2 | Water | water | 원소 | 2 | 21 | `M-.2,.9L-.2,-.9L.3,-.5M-.2,-.45L.3,-.05` |
| 3 | Air | air | 원소 | 2 | 9 | `M-.85,-.25L-.42,-.55L0,-.25L.42,-.55L.85,-.25M-.85,.35L-.42,.05L0,.35L.42,.05L.85,.35` |
| 4 | Fire | fire | 원소 | 2 | 16 | `M-.7,-.85L0,0L-.7,.85M0,-.9L0,.9M.7,-.85L0,0L.7,.85` |
| 5 | Light | light | 원소 | 3 | — | 불, 전기 |
| 6 | Dark | dark | 원소 | 3 | — | 마나, 소멸 |
| 7 | Electric | electric | 원소 | 2 | 11 | `M-.71,-.9L.71,-.9M.21,-.9L-.5,.02L.34,-.19L-.36,.9` |
| 8 | Life | life | 원소 | 4 | — | 물, 흙, 전기 |
| 9 | Ether | ether | 원소 | 4 | — | 빛, 마나 |
| 10 | Velocity | velocity | 물리 | 1 | 10 | `M-.35,.9L-.35,-.9L.35,-.45L-.35,0L.4,.9` |
| 11 | Density | density | 물리 | 2 | 8 | `M-.3,-.9L-.3,.9M-.3,-.45L.35,0L-.3,.45` |
| 12 | Temperature | temperature | 물리 | 1 | 4 | `M.35,-.9L-.35,-.45L.35,0L-.35,.45L.35,.9` |
| 13 | Elasticity | elasticity | 물리 | 2 | 1 | `M.35,-.7L0,-.9L0,.9L-.35,.7` |
| 14 | Rotation | rotation | 물리 | 3 | 19 | `M.01,.35L-.9,.05L-.02,-.35L.9,0L.44,.2L.76,.2` |
| 15 | Vibration | vibration | 물리 | 3 | — | 공기, 탄성 |
| 16 | Line | line | 형태 | 1 | 22 | `M-.9,0L.9,0` |
| 17 | Circle | circle | 형태 | 2 | 2 | `M0,-.85L.85,0L0,.85L-.85,0Z` |
| 18 | Square | square | 형태 | 2 | 15 | `M-.75,-.75L.75,-.75L.75,.75L-.75,.75Z` |
| 19 | Sphere | sphere | 형태 | 3 | — | 원, 밀도 |
| 20 | Field | field | 형태 | 4 | — | 좌표, 확산 |
| 21 | Coordinate | coordinate | 대상 | 2 | 17 | `M-.75,-.85L0,.45L.75,-.85M-.5,.8L.5,.8` |
| 22 | Self | self | 대상 | 1 | 6 | `M-.45,.9L-.45,-.9L.45,.25M.45,.9L.45,-.9L-.45,.25` |
| 23 | Target | target | 대상 | 2 | 0 | `M0,.9L0,-.9M-.5,-.35L0,-.9L.5,-.35` |
| 24 | Area | area | 대상 | 3 | 20 | `M-.55,-.9L0,.3L.55,-.9M-.9,.85L-.5,.45L.9,.45L.5,.85Z` |
| 25 | Annihilate | annihilate | 연산 | 1 | 5 | `M-.45,-.9L-.45,.9M.45,-.9L.45,.9M-.45,-.2L.45,.2` |
| 26 | Increase | increase | 연산 | 2 | 7 | `M-.9,.23L0,-.67L.9,.23M-.9,.67L0,-.23L.9,.67` |
| 27 | Decrease | decrease | 연산 | 2 | 14 | `M-.9,-.67L0,.23L.9,-.67M-.9,-.23L0,.67L.9,-.23` |
| 28 | Transfer | transfer | 연산 | 4 | — | 범위, 확산 |
| 29 | Spread | spread | 연산 | 3 | 12 | `M-.45,-.5L-.95,0L-.45,.5M-.95,0L.95,0M.45,-.5L.95,0L.45,.5` |
| 30 | Time | time | 시간 | 2 | 18 | `M-.6,-.8L.6,-.8L-.6,.8L.6,.8Z` |
| 31 | Delay | delay | 시간 | 3 | — | 시간, 감소 |
| 32 | Duration | duration | 시간 | 3 | — | 시간, 증가 |
| 33 | Cycle | cycle | 시간 | 4 | — | 시간, 회전 |

1단계 6개(마나·속도·온도·선·자신·소멸)는 캐릭터 생성에서 다 익히고, 2단계 14개 중 3개를 고름.

### 주문 (`Assets/Data/Spells/`, 4개)

| 에셋 | `_id` | `_runes` | 효과 | 마나 | 위력 | 범위 | 지속 |
|---|---|---|---|---|---|---|---|
| `FlameShot.asset` (고침) | flame_shot | 불, 속도 | Bolt | 6 | 15 | 0 | 0 |
| `Fireball.asset` (고침) | fireball | 불, 밀도, 속도, 특정 물체, 구 | Ball | 14 | 22 | 2.6 | 0 |
| `Shield.asset` (고침) | shield | 필드, 속도, 감소, 자신 | Shield | 30 | 0.4 | 0 | 4 |
| `ManaBolt.asset` (새로) | mana_bolt | 마나, 속도 | Bolt | 5 | 12 | 0 | 0 |

- 세 개는 이름·설명·연구 글 키 그대로 (값도 그대로, 방호막 재사용 대기 9초는 칸째 사라짐). 마나 탄은 Spell/`spell.mana_bolt.name`·`.desc`, 연구 글 없음 (임시 값)
- 지움: WaterShot·FlameFan·FlameWall·FireballScroll·FlameShotScroll·ShieldScroll (각 `.meta`도)

### `Assets/Scenes/Boot.unity` `Managers/DataManager`

- `_runes`: 위 표 `_order` 차례로 34개
- `_spells`: FlameShot, Fireball, Shield, ManaBolt

빌더 (에디터에서 한 번, 커밋 안 함. 다국어 단계에서 `Rune`·`Spell` 테이블에 새 키를 가져온 뒤, 열린 씬을 저장하고. `using Mage;`·`System.Linq`·`System.Collections.Generic`):

```csharp
// Rune·Spell 테이블 (LocalizedString 칸에 넣을 값)
var runeTable = UnityEditor.Localization.LocalizationEditorSettings.GetStringTableCollection("Rune");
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
// 룬: 에셋, id, 카테고리, 단계, 띠, 그림, 결합 재료 (_order 차례)
var runeDefs = new (string file, string id, RuneCategory category, int tier, int band, string glyph, string[] materials)[]
{
    ("Mana", "mana", RuneCategory.Element, 1, 13, "M-.65,-.9L0,.9L.65,-.9M-.4,-.2L.4,-.2", null),
    ("Earth", "earth", RuneCategory.Element, 2, 3, "M0,.8L.85,-.65L-.85,-.65ZM-.9,.05L.9,.05", null),
    ("Water", "water", RuneCategory.Element, 2, 21, "M-.2,.9L-.2,-.9L.3,-.5M-.2,-.45L.3,-.05", null),
    ("Air", "air", RuneCategory.Element, 2, 9, "M-.85,-.25L-.42,-.55L0,-.25L.42,-.55L.85,-.25M-.85,.35L-.42,.05L0,.35L.42,.05L.85,.35", null),
    ("Fire", "fire", RuneCategory.Element, 2, 16, "M-.7,-.85L0,0L-.7,.85M0,-.9L0,.9M.7,-.85L0,0L.7,.85", null),
    ("Light", "light", RuneCategory.Element, 3, -1, "", new[] { "fire", "electric" }),
    ("Dark", "dark", RuneCategory.Element, 3, -1, "", new[] { "mana", "annihilate" }),
    ("Electric", "electric", RuneCategory.Element, 2, 11, "M-.71,-.9L.71,-.9M.21,-.9L-.5,.02L.34,-.19L-.36,.9", null),
    ("Life", "life", RuneCategory.Element, 4, -1, "", new[] { "water", "earth", "electric" }),
    ("Ether", "ether", RuneCategory.Element, 4, -1, "", new[] { "light", "mana" }),
    ("Velocity", "velocity", RuneCategory.Physics, 1, 10, "M-.35,.9L-.35,-.9L.35,-.45L-.35,0L.4,.9", null),
    ("Density", "density", RuneCategory.Physics, 2, 8, "M-.3,-.9L-.3,.9M-.3,-.45L.35,0L-.3,.45", null),
    ("Temperature", "temperature", RuneCategory.Physics, 1, 4, "M.35,-.9L-.35,-.45L.35,0L-.35,.45L.35,.9", null),
    ("Elasticity", "elasticity", RuneCategory.Physics, 2, 1, "M.35,-.7L0,-.9L0,.9L-.35,.7", null),
    ("Rotation", "rotation", RuneCategory.Physics, 3, 19, "M.01,.35L-.9,.05L-.02,-.35L.9,0L.44,.2L.76,.2", null),
    ("Vibration", "vibration", RuneCategory.Physics, 3, -1, "", new[] { "air", "elasticity" }),
    ("Line", "line", RuneCategory.Shape, 1, 22, "M-.9,0L.9,0", null),
    ("Circle", "circle", RuneCategory.Shape, 2, 2, "M0,-.85L.85,0L0,.85L-.85,0Z", null),
    ("Square", "square", RuneCategory.Shape, 2, 15, "M-.75,-.75L.75,-.75L.75,.75L-.75,.75Z", null),
    ("Sphere", "sphere", RuneCategory.Shape, 3, -1, "", new[] { "circle", "density" }),
    ("Field", "field", RuneCategory.Shape, 4, -1, "", new[] { "coordinate", "spread" }),
    ("Coordinate", "coordinate", RuneCategory.Target, 2, 17, "M-.75,-.85L0,.45L.75,-.85M-.5,.8L.5,.8", null),
    ("Self", "self", RuneCategory.Target, 1, 6, "M-.45,.9L-.45,-.9L.45,.25M.45,.9L.45,-.9L-.45,.25", null),
    ("Target", "target", RuneCategory.Target, 2, 0, "M0,.9L0,-.9M-.5,-.35L0,-.9L.5,-.35", null),
    ("Area", "area", RuneCategory.Target, 3, 20, "M-.55,-.9L0,.3L.55,-.9M-.9,.85L-.5,.45L.9,.45L.5,.85Z", null),
    ("Annihilate", "annihilate", RuneCategory.Operation, 1, 5, "M-.45,-.9L-.45,.9M.45,-.9L.45,.9M-.45,-.2L.45,.2", null),
    ("Increase", "increase", RuneCategory.Operation, 2, 7, "M-.9,.23L0,-.67L.9,.23M-.9,.67L0,-.23L.9,.67", null),
    ("Decrease", "decrease", RuneCategory.Operation, 2, 14, "M-.9,-.67L0,.23L.9,-.67M-.9,-.23L0,.67L.9,-.23", null),
    ("Transfer", "transfer", RuneCategory.Operation, 4, -1, "", new[] { "area", "spread" }),
    ("Spread", "spread", RuneCategory.Operation, 3, 12, "M-.45,-.5L-.95,0L-.45,.5M-.95,0L.95,0M.45,-.5L.95,0L.45,.5", null),
    ("Time", "time", RuneCategory.Time, 2, 18, "M-.6,-.8L.6,-.8L-.6,.8L.6,.8Z", null),
    ("Delay", "delay", RuneCategory.Time, 3, -1, "", new[] { "time", "decrease" }),
    ("Duration", "duration", RuneCategory.Time, 3, -1, "", new[] { "time", "increase" }),
    ("Cycle", "cycle", RuneCategory.Time, 4, -1, "", new[] { "time", "rotation" }),
};
// 1) 옛 룬·옛 주문 지움
foreach (string file in new[] { "Condense", "Block", "Wall" })
    AssetDatabase.DeleteAsset($"Assets/Data/Runes/{file}.asset");
foreach (string file in new[] { "WaterShot", "FlameFan", "FlameWall", "FireballScroll", "FlameShotScroll", "ShieldScroll" })
    AssetDatabase.DeleteAsset($"Assets/Data/Spells/{file}.asset");
// 2) 룬 만들기·고치기 (있으면 그 에셋, 없으면 새로)
var runes = new Dictionary<string, RuneSO>();
for (int i = 0; i < runeDefs.Length; i++)
{
    var def = runeDefs[i];
    string path = $"Assets/Data/Runes/{def.file}.asset";
    var rune = AssetDatabase.LoadAssetAtPath<RuneSO>(path);
    if (rune == null)
    {
        rune = ScriptableObject.CreateInstance<RuneSO>();
        AssetDatabase.CreateAsset(rune, path);
    }
    var so = new SerializedObject(rune);
    so.FindProperty("_id").stringValue = def.id;
    SetKey(so.FindProperty("_name"), runeTable, $"rune.{def.id}.name");
    SetKey(so.FindProperty("_description"), runeTable, $"rune.{def.id}.desc");
    so.FindProperty("_category").intValue = (int)def.category;
    so.FindProperty("_tier").intValue = def.tier;
    so.FindProperty("_order").intValue = i;
    so.FindProperty("_band").intValue = def.band;
    so.FindProperty("_glyph").stringValue = def.glyph;
    so.ApplyModifiedPropertiesWithoutUndo();
    runes[def.id] = rune;
}
// 3) 결합 재료 (룬을 다 만든 뒤)
foreach (var def in runeDefs)
{
    var so = new SerializedObject(runes[def.id]);
    var list = so.FindProperty("_materials");
    list.arraySize = def.materials?.Length ?? 0;
    for (int k = 0; k < list.arraySize; k++) list.GetArrayElementAtIndex(k).objectReferenceValue = runes[def.materials[k]];
    so.ApplyModifiedPropertiesWithoutUndo();
}
// 4) 주문: 에셋, id, 룬, 효과·마나·위력·범위·지속 (있으면 룬만 고침)
SpellSO Spell(string file, string id, string[] runeIds, SpellFieldEffect effect = SpellFieldEffect.None, int mana = 0, float power = 0f)
{
    string path = $"Assets/Data/Spells/{file}.asset";
    var spell = AssetDatabase.LoadAssetAtPath<SpellSO>(path);
    bool created = spell == null;
    if (created)
    {
        spell = ScriptableObject.CreateInstance<SpellSO>();
        AssetDatabase.CreateAsset(spell, path);
    }
    var so = new SerializedObject(spell);
    if (created)
    {
        so.FindProperty("_id").stringValue = id;
        SetKey(so.FindProperty("_name"), spellTable, $"spell.{id}.name");
        SetKey(so.FindProperty("_description"), spellTable, $"spell.{id}.desc");
        so.FindProperty("_kind").enumValueIndex = (int)SpellKind.Combat;
        so.FindProperty("_fieldEffect").enumValueIndex = (int)effect;
        so.FindProperty("_manaCost").intValue = mana;
        so.FindProperty("_power").floatValue = power;
    }
    var list = so.FindProperty("_runes");
    list.arraySize = runeIds.Length;
    for (int k = 0; k < runeIds.Length; k++) list.GetArrayElementAtIndex(k).objectReferenceValue = runes[runeIds[k]];
    so.ApplyModifiedPropertiesWithoutUndo();
    return spell;
}
var spells = new[]
{
    Spell("FlameShot", "flame_shot", new[] { "fire", "velocity" }),
    Spell("Fireball", "fireball", new[] { "fire", "density", "velocity", "target", "sphere" }),
    Spell("Shield", "shield", new[] { "field", "velocity", "decrease", "self" }),
    Spell("ManaBolt", "mana_bolt", new[] { "mana", "velocity" }, SpellFieldEffect.Bolt, 5, 12f),
};
AssetDatabase.SaveAssets();
// 5) 옛 칸(_strokes·_parts·_cooldown)을 파일에서 지움
AssetDatabase.ForceReserializeAssets(runes.Values.Select(AssetDatabase.GetAssetPath).Concat(spells.Select(AssetDatabase.GetAssetPath)).ToList());
// 6) Boot DataManager 목록
var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Boot.unity");
var data = new SerializedObject(Object.FindFirstObjectByType<DataManager>());
var runeList = data.FindProperty("_runes");
runeList.arraySize = runeDefs.Length;
for (int i = 0; i < runeDefs.Length; i++) runeList.GetArrayElementAtIndex(i).objectReferenceValue = runes[runeDefs[i].id];
var spellList = data.FindProperty("_spells");
spellList.arraySize = spells.Length;
for (int i = 0; i < spells.Length; i++) spellList.GetArrayElementAtIndex(i).objectReferenceValue = spells[i];
data.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
```

만든 뒤: 룬 34개 다시 읽어 이름·설명 키, 카테고리·단계·차례·띠, 그림 룬 23개는 `Strokes` 수 > 0, 결합 룬 11개는 재료 수(빛·어둠·진동·구·필드·전이·지연·지속·주기 2, 생명 3, 에테르 2) 확인. 주문 4개 룬 수 (2·5·4·2). Boot를 다시 열어 DataManager 목록 34·4, Play 때 `[Data]` 에러 0

---

## 씬 변경

### `Assets/Scenes/Forest.unity`

1. HUD 그리기 칸 `Draw` (972 × 972, `SpellDrawController` `_showHint` 끔): 코덱스 `DrawArea`처럼 `Frame` (Board 다음)·`Glyphs` (Guide 다음) 새로 (색·두께 같게), `SpellDrawView` `_frame`·`_glyphs` 연결. `Detail` 지움. 숲 HUD 칸은 이번엔 조준 취소 갈무리 글만 씀 (그리기는 손에 든 코덱스, 양피지 HUD는 plan-memorize-cast)
2. `FieldCastController`의 사라진 칸(`_codex` 등)은 저장만 다시 해서 정리
3. 저장 → 다시 열어 SpellDrawView 칸 연결 확인, 콘솔 에러 0

### `Assets/Scenes/Boot.unity`

1. 메뉴 창 주문 도감 `Drawing` (`SpellCodexUIBinder` 뷰의 `_spellDrawing`) 두께 6 → 1.5
2. `DataManager` 목록은 빌더가 넣음 (위 데이터 변경)

### `Assets/Scenes/CharacterCreation.unity`

1. `Canvas/ElementGrid`: HorizontalLayoutGroup 지우고 GridLayoutGroup 추가 (Cell Size 220 × 220, Spacing (24, 20), Start Corner Upper Left, Start Axis Horizontal, Child Alignment Upper Center, Constraint Fixed Column Count 7). RectTransform 위치 (0, −60) → (0, −120), 크기 1760 × 300 → 1684 × 460 (카드 14장 = 7 × 2줄)
2. `ConfirmButton` 위치 y −380 → −420
3. 저장 → Play로 카드 14장 두 줄, 위 `ElementCount`(y 140)·아래 확정 버튼과 안 겹치는지 확인

---

## 입력 변경

### `Assets/InputSystem_Actions.inputactions`

1. `Player` 액션 `Cast` (id `0669208a-4325-4d1b-b56c-1e3f483c76c1`) 지움
2. 그 바인딩 `<Keyboard>/space` (id `fae56ce7-9711-4109-a391-d922398be249`, action `Cast`) 지움. Space는 `Jump`에 그대로
3. 그리기 패드는 `Player/Attack`(펜)·`Player/CancelCast`(우클릭)·`Player/Look`만 씀. F 꾹(`InteractDetector.HoldSeconds`)은 그대로 둠 (주의사항)

---

## 다국어 변경

원본은 Google 시트. 탭마다 고친 뒤 CSV로 받아 `Assets/Localization/CSV/{탭}.csv`에 덮어쓰고 `Import Tables from CSV` → Check Missing Translations·Check Missing Glyphs. en만 채우고 나머지 언어는 비움.

### `Rune` 탭

지움: `rune.condense.name`·`.desc`·`.research`, `rune.block.name`·`.desc`·`.research`, `rune.wall.name`·`.research`, `rune.test.desc`

고침:

| Key | Comment | ko | en |
|---|---|---|---|
| rune.fire.desc | 룬 설명: 불 (임시) | 불을 다룬다 | Works with fire |
| rune.water.name | 룬 이름: 물 | 물 | Water |
| rune.line.name | 룬 이름: 선 | 선 | Line |
| rune.line.desc | 룬 설명: 선 (임시) | 선 모양으로 | In the shape of a line |
| rune.spread.name | 룬 이름: 확산 | 확산 | Spread |

`rune.fire.research`·`rune.water.research`·`rune.line.research`·`rune.spread.research`는 그대로 (옛 룬 설명이라 주문 기획 때 다시 씀).

새로 (이름 Comment `룬 이름: {ko}`, 설명 Comment `룬 설명: {ko} (임시)`):

| Key | ko | en |
|---|---|---|
| rune.mana.name | 마나 | Mana |
| rune.mana.desc | 마나를 그대로 쓴다 | Uses raw mana |
| rune.earth.name | 흙 | Earth |
| rune.earth.desc | 흙을 다룬다 | Works with earth |
| rune.water.desc | 물을 다룬다 | Works with water |
| rune.air.name | 공기 | Air |
| rune.air.desc | 공기를 다룬다 | Works with air |
| rune.light.name | 빛 | Light |
| rune.light.desc | 빛을 다룬다. 불과 전기를 결합한 룬 | Works with light. Combines Fire and Electricity |
| rune.dark.name | 어둠 | Darkness |
| rune.dark.desc | 어둠을 다룬다. 마나와 소멸을 결합한 룬 | Works with darkness. Combines Mana and Annihilation |
| rune.electric.name | 전기 | Electricity |
| rune.electric.desc | 전기를 다룬다 | Works with electricity |
| rune.life.name | 생명 | Life |
| rune.life.desc | 생명을 다룬다. 물·흙·전기를 결합한 룬 | Works with life. Combines Water, Earth and Electricity |
| rune.ether.name | 에테르 | Ether |
| rune.ether.desc | 에테르를 다룬다. 빛과 마나를 결합한 룬 | Works with ether. Combines Light and Mana |
| rune.velocity.name | 속도 | Velocity |
| rune.velocity.desc | 움직이는 빠르기를 정한다 | Sets how fast it moves |
| rune.density.name | 밀도 | Density |
| rune.density.desc | 얼마나 빽빽한지 정한다 | Sets how dense it is |
| rune.temperature.name | 온도 | Temperature |
| rune.temperature.desc | 얼마나 뜨겁고 차가운지 정한다 | Sets how hot or cold it is |
| rune.elasticity.name | 탄성 | Elasticity |
| rune.elasticity.desc | 얼마나 튕기는지 정한다 | Sets how much it bounces |
| rune.rotation.name | 회전 | Rotation |
| rune.rotation.desc | 돌게 한다 | Makes it spin |
| rune.vibration.name | 진동 | Vibration |
| rune.vibration.desc | 떨게 한다. 공기와 탄성을 결합한 룬 | Makes it vibrate. Combines Air and Elasticity |
| rune.circle.name | 원 | Circle |
| rune.circle.desc | 원 모양으로 | In the shape of a circle |
| rune.square.name | 정사각형 | Square |
| rune.square.desc | 정사각형 모양으로 | In the shape of a square |
| rune.sphere.name | 구 | Sphere |
| rune.sphere.desc | 구 모양으로. 원과 밀도를 결합한 룬 | In the shape of a sphere. Combines Circle and Density |
| rune.field.name | 필드 | Field |
| rune.field.desc | 넓게 깔린 장으로. 좌표와 확산을 결합한 룬 | As a wide field. Combines Coordinate and Spread |
| rune.coordinate.name | 좌표 | Coordinate |
| rune.coordinate.desc | 정한 자리에서 일어난다 | Happens at a chosen spot |
| rune.self.name | 자신 | Self |
| rune.self.desc | 시전자에게 일어난다 | Happens to the caster |
| rune.target.name | 특정 물체 | Target |
| rune.target.desc | 겨눈 물체에 일어난다 | Happens to the object you aim at |
| rune.area.name | 범위 | Area |
| rune.area.desc | 둘레 여럿에게 일어난다 | Happens to many around |
| rune.annihilate.name | 소멸 | Annihilation |
| rune.annihilate.desc | 없앤다 | Removes it |
| rune.increase.name | 증가 | Increase |
| rune.increase.desc | 늘린다 | Increases it |
| rune.decrease.name | 감소 | Decrease |
| rune.decrease.desc | 줄인다 | Decreases it |
| rune.transfer.name | 전이 | Transfer |
| rune.transfer.desc | 옮긴다. 범위와 확산을 결합한 룬 | Moves it. Combines Area and Spread |
| rune.spread.desc | 퍼뜨린다 | Spreads it |
| rune.time.name | 시간 | Time |
| rune.time.desc | 때를 정한다 | Sets when |
| rune.delay.name | 지연 | Delay |
| rune.delay.desc | 늦게 일어난다. 시간과 감소를 결합한 룬 | Happens later. Combines Time and Decrease |
| rune.duration.name | 지속 | Duration |
| rune.duration.desc | 오래 이어진다. 시간과 증가를 결합한 룬 | Lasts longer. Combines Time and Increase |
| rune.cycle.name | 주기 | Cycle |
| rune.cycle.desc | 되풀이된다. 시간과 회전을 결합한 룬 | Repeats. Combines Time and Rotation |

### `Spell` 탭

지움: `spell.water_shot.name`·`.desc`·`.research`, `spell.flame_fan.name`·`.desc`, `spell.flame_wall.name`·`.desc`, `spell.fireball_scroll.name`·`.desc`, `spell.flame_shot_scroll.name`·`.desc`, `spell.shield_scroll.name`·`.desc`

| Key | Comment | ko | en |
|---|---|---|---|
| spell.flame_shot.desc | 주문 설명 (임시) | 불을 빠르게 날린다. 화염탄 한 발 | Launches fire at speed. One fire bolt. |
| spell.fireball.desc | 주문 설명 (임시) | 불을 빽빽한 구로 뭉쳐 겨눈 대상에게 날린다. 맞으면 둘레가 터진다 | Packs fire into a dense sphere and hurls it at your target. Bursts on impact. |
| spell.shield.name | 주문 이름 | 방호막 | Shield |
| spell.shield.desc | 주문 설명 (임시) | 자신 둘레에 장을 펼쳐 날아오는 것을 늦추고 받는 피해를 줄인다 | Spreads a field around you that slows what comes at you and reduces damage taken. |
| spell.mana_bolt.name (새) | 주문 이름 | 마나 탄 | Mana Bolt |
| spell.mana_bolt.desc (새) | 주문 설명 (임시) | 마나를 그대로 빠르게 날린다. 마나 탄 한 발 | Launches raw mana at speed. One mana bolt. |

`spell.flame_shot.research`·`spell.fireball.research`·`spell.shield.research`는 그대로 (옛 룬 설명이라 주문 기획 때 다시 씀).

### `Cast` 탭

지움: `cast.result.cast`, `cast.result.cancel`, `cast.result.fail`, `cast.why.empty`·`.small`·`.none`·`.nomatch`·`.parts`·`.unlearned`·`.ambiguous`·`.canceled`·`.unstudied`, `cast.part`, `cast.extra`, `cast.parts`, `cast.nearest`

| Key | Comment | ko | en |
|---|---|---|---|
| cast.hint | 그리기 패드 안내 (주문을 받은 뒤) | 마법진 안을 좌클릭해 그리기 시작 · 우클릭 취소 | Left-click inside the circle to start drawing · Right-click to cancel |
| cast.select (새) | 그리기 패드 처음 화면 (주문 선택 전) | 주문을 선택하세요 | Choose a spell |
| cast.slot.lit (새) | 칸 켜짐. {0} 룬 이름, {1} 켜진 수, {2} 룬 수 | {0} 룬 ({1}/{2}) | {0} rune ({1}/{2}) |
| cast.slot.cross (새) | 칸 지움: 틀을 넘은 선. {0} 룬 이름 | {0} 룬: 틀을 넘어서 지움 | {0} rune: crossed the frame, erased |
| cast.slot.extra (새) | 칸 지움: 남는 선. {0} 룬 이름 | {0} 룬: 남는 선이 있어서 지움 | {0} rune: stray lines, erased |
| cast.result.complete (새) | 마법진 완성. {0} 주문 이름 | {0} 완성 | {0} complete |
| cast.result.canceled (새) | 그리기 취소 (선을 긋기 전 우클릭·Esc·창) | 취소 | Canceled |

`cast.recover`는 그대로.

### `Codex` 탭

지움: `codex.practice.free`

| Key | Comment | ko | en |
|---|---|---|---|
| codex.practice.mode.practice (새) | 주문 연습 모드 토글: 연습 | 연습 | Practice |
| codex.practice.mode.cast (새) | 주문 연습 모드 토글: 마법 발동 (숲에서만) | 마법 발동 | Cast Magic |

### `Field` 탭

지움: `field.note.shield_cooldown`

| Key | Comment | ko | en |
|---|---|---|---|
| field.aim | 조준 글. {0} 주문 이름, {1} 남은 초 | {0} · {1}초 · 좌클릭 시전 · 우클릭 취소 | {0} · {1}s · Left-click to cast · Right-click to cancel |

### `Tutorial` 탭

| Key | Comment | ko | en |
|---|---|---|---|
| tutorial.draw.body | 튜토리얼 탭 설명 (임시) | 코덱스의 주문 연습 탭에서 주문을 고르면 마법진에 룬이 흐리게 깔린다. 마법진 안을 좌클릭해 시작하고, 좌클릭을 누른 채 룬을 하나씩 따라 그린다. 다 그린 룬은 켜지고, 틀을 넘거나 남는 선이 있으면 그 룬의 선만 지워진다. 룬이 다 켜지면 완성. 숲에서 '마법 발동'으로 바꾸면 완성한 주문이 나간다. 우클릭은 취소 (선을 그었으면 룬 수만큼 갈무리), Esc도 취소. | On the Spell Practice tab of your codex, choose a spell and its runes appear faintly in the magic circle. Left-click inside the circle to start, then hold left-click and trace the runes one by one. A finished rune lights up; if you cross its frame or leave stray lines, only that rune's lines are erased. The spell is complete when every rune is lit. In the field, switch to Cast Magic and a completed spell is cast. Right-click cancels (if you've drawn anything, you recover for one second per rune); Esc also cancels. |

`tutorial.combat.*`는 그대로 (F 꾹 시전 설명이 남음, plan-memorize-cast에서 단축키 시전으로 다시 씀).

---

## 주의사항

- 다국어를 먼저 가져온 뒤 빌더를 돌림 (새 키 id가 있어야 LocalizedString 칸을 채움). 빌더에서 에셋은 쓰기 직전에 읽고, 다 만든 뒤 `ForceReserializeAssets`로 옛 칸(`_strokes`·`_parts`·`_cooldown`)을 파일에서 지움
- 코드·데이터를 같이 바꿔야 컴파일됨: 옛 룬·주문 에셋의 옛 칸은 리로드 뒤 인스펙터에서 사라지고 값만 파일에 남음 (빌더가 정리)
- 띠 룬 그림이 작음 (코덱스 패드 470px에서 40px 안팎). 허용 값(켜짐 80%·남는 선 10%·거리 배율 × 0.2·× 0.35·틀 여유 3)과 선 두께는 임시라 그려 보고 맞춤
- 마법진 크기 값(반지름·띠·자리)은 모형 값 (기획 '배치 세부값' 미정)
- 연구 보상은 연구 글이 있는 룬·마법만 나옴 (`ResearchService.GiveReward`): 새 룬 30개·마나 탄은 안 나옴. 불·물·선·확산·화염 투사·화염구·방호막 연구 글은 옛 룬 설명이 남음 (주문 기획 때 다시 씀)
- 숲 시전은 손에 든 코덱스 '마법 발동'으로만 (F 꾹 시전은 없음). 단축키·양피지 HUD·대상 룬 조준·마나를 쓰는 때·마나 저절로 안 참은 plan-memorize-cast. 지금은 조준을 취소해도 마나를 안 쓰고, 마나는 저절로 참 (9/초)
- `InteractDetector`의 F 짧게(0.35초 미만)·꾹 나눔은 그대로: 꾹 누르면 아무 일도 없음 (상호작용은 짧게만). plan-memorize-cast에서 정리
- `tutorial.combat.*` 전투 설명창은 F 꾹 시전 설명이 남음 (plan-memorize-cast)
- `DataManager._castFailSound`는 쓰는 곳이 없어짐 (칸 판정엔 실패가 없음). 칸은 그대로 둠
- Esc·창(게임 시간 멈춤)은 갈무리 없이 취소, 우클릭만 갈무리. 완성 뒤 포인터는 처음 누른 자리로 되돌림 (방법 2 그대로)
- 모드는 처음에 '연습'. 책상 코덱스·전초기지 손 코덱스는 '마법 발동'을 누를 수 없음 (`Open(..., false)`)
- 결합 룬 재료는 4단계까지 펼침 (`MaxDepth`), 재료 셋까지 그림
- Play 중엔 코드·에셋을 고치지 않음 (리로드로 판 데이터가 날아감)

---

## 진행 추적

- [ ] 묶음 Logic — 새 파일 6 (MagicCircleSlotSpec·MagicCircleSpec·MagicCircleLayoutCalculator·SpellSlotJudgeCalculator + 테스트 2), 전체 교체 7 (RuneSO·SpellSO·SpellDrawView·SpellDrawController·CodexService·FieldCastSpec·FieldCastController), 부분 17, 지울 파일 8
- [ ] 묶음 Localization — 시트 Rune·Spell·Cast·Codex·Field·Tutorial 탭 → CSV 6개 → Import → Missing Translations·Glyphs
- [ ] 묶음 Data — 빌더 (룬 34·주문 4·지움 9·Boot DataManager), 다시 읽어 확인
- [ ] 묶음 Prefab/Scene — Codex.prefab (Frame·Glyphs·Modes·두께·연결), Forest HUD Draw, Boot 메뉴 Drawing 두께, CharacterCreation 카드 칸, 입력 Cast 지움
- [ ] 묶음 Compile/Test — 콘솔 에러 0, EditMode 테스트 (MagicCircleLayoutCalculatorTests·SpellSlotJudgeCalculatorTests) 통과
- [ ] 묶음 Verify — 사용자 확인 목록

---

## 확인 목록 (사용자, 에디터 Play)

디버그 패널은 `Tools > Mage > 디버그 패널`. 코덱스 '룬 전부 익힘'·'다중 룬 마법 전부 등록'을 켜면 장·연습 목록이 다 나옴.

1. 새로 시작 → 캐릭터 생성 → 룬 카드 14장이 7장씩 두 줄로 보임 (마나·속도 같은 1단계 룬 카드는 없음)
2. 카드 3장을 고르면 `3/3`, 4장째는 안 눌림. 2장만 고르고 확정하면 '룬을 3개 골라 줘'
3. 여관 책상에 앉아 코덱스를 펼침 → 룬 주문 탭 장마다 완성된 마법진 (가운데 그 룬이 크게, 둘레에 장식 띠와 룬 23개·톱니·보석)
4. 디버그 '룬 전부 익힘'·'다중 룬 마법 전부 등록' → 다중 룬 마법 탭: 2룬 마법(화염 투사·마나 탄)은 가운데 불·마나, 위에 속도. 화염구는 5룬 장에 가운데 불, 띠에 특정 물체·구(맞붙은 원 둘: 원·밀도)·속도·밀도
5. 방호막 장: 가운데 자신 (대상이 형태보다 앞), 띠에 필드(맞붙은 원 둘: 좌표·확산)·속도·감소
6. 주문 연습 탭 → 오른쪽 패드에 장식만 + '주문을 선택하세요', 제목 없음, 아래 '연습'·'마법 발동' 토글 ('마법 발동'은 흐리게 못 누름)
7. 목록에서 '불 룬 주문' → 가운데 불 룬 그림이 반투명으로 깔리고 '마법진 안을 좌클릭해 그리기 시작 · 우클릭 취소'
8. 마법진 밖을 좌클릭 → 아무 일 없음. 마법진 안을 좌클릭 → 커서가 사라지고 펜이 그 자리에서 시작, 좌클릭을 누른 채 움직이면 선
9. 불 룬을 따라 다 그림 → 불 룬이 진하게 켜지고 '불 룬 주문 완성', 성공 사운드(넣었으면), 포인터가 처음 누른 자리로 돌아옴
10. 다시 고른 뒤 불 룬 일부(한 획)만 그음 → 선이 남고 아무 글 없음 (기다림)
11. 불 룬을 그리다 가운데 겹원 밖으로 선을 넘김 → 그 칸 선이 지워지고 '불 룬: 틀을 넘어서 지움'
12. 겹원 안에서 불 룬과 먼 곳에 엉뚱한 선을 그음 → 그 칸 선이 지워지고 '불 룬: 남는 선이 있어서 지움'
13. 화염 투사 고름 → 가운데 불·위 속도를 차례로 그림: 하나 켜질 때마다 '속도 룬 (1/2)' 같은 글, 둘 다 켜지면 '화염 투사 완성'
14. 화염구 고름 → 구 자리의 맞붙은 원 둘(원·밀도)을 따로 그려야 각각 켜짐, 5칸 다 켜지면 완성
15. 그리다가 우클릭 → '갈무리 중 · N초' (룬 수 × 1초, 화염구 5초). 그동안 탭·목록·닫기(Esc·일어나기)가 안 눌리고, 끝나면 다시 됨
16. 선을 긋기 전(마법진 안을 누르기 전) 우클릭 → 아무 일 없음, 누른 뒤 선 없이 우클릭 → '취소' (갈무리 없음)
17. 그리다가 Esc → 갈무리 없이 취소, 다시 Esc → 코덱스가 닫힘
18. 연구 탭: 연구가 있으면 따라 그리기 → 패드에 그 주문 마법진, 모드 줄 숨김. 완성 → 그 부분 인정 글, 잠깐 뒤 읽기 장으로
19. Esc 메뉴 → 주문 도감 탭: 주문을 누르면 완성된 마법진·필요한 룬
20. 전초기지 밖(정문 앞)에서 C로 손 코덱스 → 주문 연습 탭 '마법 발동'이 흐림 (못 누름)
21. 숲에서 C → 주문 연습 탭 '마법 발동' 켜고 화염 투사 완성 → 3초 조준 (커서가 잠기고 시점을 돌릴 수 있음, 이동은 막힘, 조준점 대신 조준 원). 좌클릭 → 발사, 마나가 줄어듦. 조준하는 동안 코덱스 클릭이 안 닿음
22. 21처럼 조준 중 우클릭 → 2초 갈무리 (숲 HUD에 '갈무리 중'), 마나는 그대로. 그동안 걷기·시점·F 상호작용·코덱스 클릭이 안 됨, 끝나면 펼친 코덱스에서 다시 그릴 수 있음
23. 숲에서 '마법 발동'으로 방호막 완성 → 바로 방호막 (조준 없음), 마나가 줄어듦, 재사용 대기 없이 다시 펼칠 수 있음
24. 숲에서 '마법 발동'으로 '선 룬 주문' 완성 → '혼자서는 효과가 없다: 선 룬 주문', 마나 그대로
25. 숲에서 '연습' 모드로 완성 → 시전 안 됨 (성공 사운드만)
26. 숲에서 코덱스를 덮고 Space → 점프만 (판정 없음), F 꾹 → 아무 일 없음
27. 마나가 모자랄 때 '마법 발동' 완성 → '마나가 부족하다', 시전 안 됨

---

## 커밋 메시지

```
Add — 마법진 그리기: 룬 34개(6카테고리·1~4단계·룬 결합), 주문 = 룬 목록, 세 층 마법진(가운데 핵심·확장 띠·장식), 칸마다 바로 판정, 코덱스 주문 연습 패드(연습·마법 발동)

- 룬: 카테고리·단계·룬 그림 차례·띠 자리·그림 경로·결합 재료, 34개 (기획 룬·마법진 노트 그대로), 1단계는 생성에서 다 익히고 2단계 14개 중 3개를 고름
- 주문: 그림 대신 룬 목록. 시험 마법은 화염 투사(불·속도)·화염구(불·밀도·속도·특정 물체·구)·방호막(필드·속도·감소·자신)·마나 탄(마나·속도)만 남김
- 마법진 계산(MagicCircleLayoutCalculator): 룬 차례대로 가운데 핵심·확장 띠 카테고리 무리·결합 룬은 맞붙은 원, 칸마다 틀, 같은 장식 띠
- 칸 판정(SpellSlotJudgeCalculator): 획은 가까운 칸으로, 룬 그림 80%를 덮으면 켜짐, 틀을 넘거나 남는 선이면 그 칸만 지움, 벌칙 없음
- 그리기 패드: 주문 선택 전 '주문을 선택하세요', 마법진 안을 좌클릭해 시작, 다 켜지면 완성, 우클릭 룬 수 × 1초 갈무리, F 꾹·Space 판정 없앰
- 코덱스: 장·메뉴 도감은 완성된 마법진, 주문 연습 모드(연습·마법 발동), 숲 시전은 손 코덱스 '마법 발동' → 3초 조준
- 옛 그림 인식(후보 그림·생략·일치율)·시전 실패 벌칙·재사용 대기·정확 판정 글 지움

Why: 기획이 룬 그림 하나를 통째로 맞히는 인식에서 마법진 칸을 하나씩 채우는 방식으로 바뀌었고(룬 34개·세 층 마법진·칸마다 80% 판정), 단축키·메모라이즈보다 마법진 틀이 먼저 있어야 다음 plan이 그 위에 얹힘

Alternatives: 옛 인식기를 남겨 칸마다 돌리기 — 후보 비교·생략 규칙이 칸 판정과 안 맞아 뺌. 마법진을 그림(텍스처)으로 깔기 — 주문마다 배치가 달라 계산으로 그림
```
