using System;
using System.Collections.Generic;
using System.Linq;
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

    /// <summary>룬 하나 (룬 주문. 다중 룬 마법의 재료). 캐릭터 생성에서 1단계 룬은 다 익히고 2단계 룬은 골라 익힘. 
    /// 그림은 룬 그림 경로 글자(그림 있는 룬) 또는 룬 결합 재료(결합 룬은 자기 그림 없이 재료를 그림). 
    /// 마법진 자리는 MagicCircleLayoutCalculator</summary>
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
