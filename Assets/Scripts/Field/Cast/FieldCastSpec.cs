using UnityEngine;

namespace Mage
{
    /// <summary>현장에서 시전할 주문 하나 (완성한 마법을 받을 때 만듦): 효과·마나·위력·범위·시간·상태 이상·색, 이름(지금 언어), 룬 수(갈무리 초), 성공 사운드·효과 프리팹, 탄을 손으로 던지는지</summary>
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

        /// <summary>맞은 적에 거는 상태 이상 (없으면 None)</summary>
        public FieldStatus Status { get; }

        /// <summary>임시 도형 색 (투명이면 효과 기본색)</summary>
        public Color Color { get; }

        /// <summary>이름 (지금 언어, 조준 글에 씀)</summary>
        public string Name { get; }

        /// <summary>마법의 룬 수 (룬 주문 1, 2룬 마법 2 …. 조준 중 취소하면 이 수 × 1초 갈무리)</summary>
        public int Tier { get; }

        /// <summary>성공 사운드 (없으면 null)</summary>
        public SoundDataSO Sound { get; }

        /// <summary>효과 프리팹 (없으면 null. 투사체·불벽·방호막에 입힘)</summary>
        public GameObject EffectPrefab { get; }

        /// <summary>탄을 손으로 던지는지 (중력, 원소가 있고 대상·속도 룬이 없음). 아니면 곧게 날림</summary>
        public bool Thrown { get; }

        #region FieldCastSpec - 값을 받아 만듦
        /// <param name="effect">현장 효과</param>
        /// <param name="manaCost">마나</param>
        /// <param name="power">위력</param>
        /// <param name="area">범위</param>
        /// <param name="duration">지속 시간 (초)</param>
        /// <param name="status">맞은 적에 거는 상태 이상</param>
        /// <param name="color">임시 도형 색 (투명이면 효과 기본색)</param>
        /// <param name="name">이름</param>
        /// <param name="tier">마법의 룬 수</param>
        /// <param name="sound">성공 사운드</param>
        /// <param name="effectPrefab">효과 프리팹</param>
        /// <param name="thrown">탄을 손으로 던지는지</param>
        public FieldCastSpec(SpellFieldEffect effect, int manaCost, float power, float area, float duration, FieldStatus status, Color color, string name, int tier, SoundDataSO sound, GameObject effectPrefab, bool thrown)
        {
            Effect = effect;
            ManaCost = manaCost;
            Power = power;
            Area = area;
            Duration = duration;
            Status = status;
            Color = color;
            Name = name ?? string.Empty;
            Tier = tier;
            Sound = sound;
            EffectPrefab = effectPrefab;
            Thrown = thrown;
        }
        #endregion

        #region FromSpell - 다중 룬 마법의 현장 값으로 만듦
        /// <param name="spell">마법</param>
        /// <param name="name">이름 (지금 언어)</param>
        /// <param name="tier">마법의 룬 수</param>
        public static FieldCastSpec FromSpell(SpellSO spell, string name, int tier) =>
            new(spell.FieldEffect, spell.ManaCost, spell.Power, spell.Area, spell.Duration, spell.Status, spell.Color, name, tier, spell.SuccessSound, spell.EffectPrefab, SpellAimCalculator.IsThrown(spell.Runes));
        #endregion

        #region FromRune - 룬 하나를 혼자 던질 때 값으로 만듦 (지속·상태 이상 없음, 효과 기본색. 원소 룬이면 손으로 던짐)
        /// <param name="rune">룬</param>
        /// <param name="name">이름 (지금 언어)</param>
        /// <param name="tier">마법의 룬 수 (룬 주문은 1)</param>
        public static FieldCastSpec FromRune(RuneSO rune, string name, int tier) =>
            new(rune.SoloEffect, rune.SoloManaCost, rune.SoloPower, rune.SoloArea, 0f, FieldStatus.None, Color.clear, name, tier, rune.SuccessSound, rune.EffectPrefab, SpellAimCalculator.IsThrown(new[] { rune }));
        #endregion
    }
}
