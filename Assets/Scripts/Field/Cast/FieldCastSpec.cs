using UnityEngine;

namespace Mage
{
    /// <summary>현장에서 시전할 주문 하나 (완성한 마법을 받을 때 만듦): 룬 조합이 정한 효과, 주문마다 정한 수치(마나·위력·범위·시간·상태 이상·색), 이름(지금 언어), 룬 수(갈무리 초), 성공 사운드·효과 프리팹</summary>
    public readonly struct FieldCastSpec
    {
        /// <summary>좌표 자리에서 닿는 반지름 (m, 임시. 주문에 범위를 안 정했을 때)</summary>
        const float PointRadius = 0.5f;

        /// <summary>범위·내 둘레에서 닿는 반지름 (m, 임시. 주문에 범위를 안 정했을 때)</summary>
        const float AreaRadius = 1.5f;

        /// <summary>몸에서 앞으로 뿜어 닿는 거리 (m, 임시. 주문에 범위를 안 정했을 때)</summary>
        const float SprayRadius = 5f;

        /// <summary>룬 조합이 정한 효과</summary>
        public SpellEffectSpec Effect { get; }

        /// <summary>마나</summary>
        public int ManaCost { get; }

        /// <summary>위력 (뜻은 SpellWork)</summary>
        public float Power { get; }

        /// <summary>범위 (m, 뜻은 SpellWork)</summary>
        public float Area { get; }

        /// <summary>지속 시간 (초)</summary>
        public float Duration { get; }

        /// <summary>맞은 적에 거는 상태 이상 (없으면 None)</summary>
        public FieldStatus Status { get; }

        /// <summary>임시 도형 색 (투명이면 원소 기본색)</summary>
        public Color Color { get; }

        /// <summary>이름 (지금 언어, 조준 글에 씀)</summary>
        public string Name { get; }

        /// <summary>마법의 룬 수 (룬 주문 1, 2룬 마법 2 …. 조준 중 취소하면 이 수 × 1초 갈무리)</summary>
        public int Tier { get; }

        /// <summary>성공 사운드 (없으면 null)</summary>
        public SoundDataSO Sound { get; }

        /// <summary>효과 프리팹 (없으면 null. 투사체·필드·방호막에 입힘)</summary>
        public GameObject EffectPrefab { get; }

        /// <summary>맞은 곳 둘레가 터지는 반지름 (m. 눌러 담은 기체면 범위, 아니면 0)</summary>
        public float Splash => Effect.Matter == SpellMatter.PressedGas ? Area : 0f;

        /// <summary>맞은 적을 밀쳐내는 거리 (m. 물이면 범위, 아니면 0)</summary>
        public float Push => Effect.Matter == SpellMatter.Water ? Area : 0f;

        /// <summary>자리·범위·내 둘레에서 닿는 반지름 (m. 땅 조준 표시도 이 크기): 주문 범위, 안 정했으면 날아가는 법마다 기본값. 자리로 포물선은 떨어져 터지는 반지름</summary>
        public float Radius => Effect.Flight switch
        {
            SpellFlight.Lob => Splash > 0f ? Splash : PointRadius,
            SpellFlight.AtPoint => Area > 0f ? Area : PointRadius,
            SpellFlight.Spray => Area > 0f ? Area : SprayRadius,
            _ => Area > 0f ? Area : AreaRadius,
        };

        #region FieldCastSpec - 값을 받아 만듦
        /// <param name="effect">룬 조합이 정한 효과</param>
        /// <param name="manaCost">마나</param>
        /// <param name="power">위력</param>
        /// <param name="area">범위 (m)</param>
        /// <param name="duration">지속 시간 (초)</param>
        /// <param name="status">맞은 적에 거는 상태 이상</param>
        /// <param name="color">임시 도형 색 (투명이면 원소 기본색)</param>
        /// <param name="name">이름</param>
        /// <param name="tier">마법의 룬 수</param>
        /// <param name="sound">성공 사운드</param>
        /// <param name="effectPrefab">효과 프리팹</param>
        public FieldCastSpec(SpellEffectSpec effect, int manaCost, float power, float area, float duration, FieldStatus status, Color color, string name, int tier, SoundDataSO sound, GameObject effectPrefab)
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
        }
        #endregion

        #region Scaled - 위력에 배율을 곱한 같은 주문 (날씨)
        /// <param name="scale">위력 배율</param>
        public FieldCastSpec Scaled(float scale) => new(Effect, ManaCost, Power * scale, Area, Duration, Status, Color, Name, Tier, Sound, EffectPrefab);
        #endregion

        #region FromSpell - 다중 룬 마법의 현장 값으로 만듦
        /// <param name="spell">마법</param>
        /// <param name="name">이름 (지금 언어)</param>
        /// <param name="tier">마법의 룬 수</param>
        public static FieldCastSpec FromSpell(SpellSO spell, string name, int tier) =>
            new(SpellEffectCalculator.Of(spell.Runes), spell.ManaCost, spell.Power, spell.Area, spell.Duration, spell.Status, spell.Color, name, tier, spell.SuccessSound, spell.EffectPrefab);
        #endregion

        #region FromRune - 룬 하나를 혼자 던질 때 값으로 만듦 (지속·상태 이상 없음, 원소 기본색)
        /// <param name="rune">룬</param>
        /// <param name="name">이름 (지금 언어)</param>
        /// <param name="tier">마법의 룬 수 (룬 주문은 1)</param>
        public static FieldCastSpec FromRune(RuneSO rune, string name, int tier) =>
            new(SpellEffectCalculator.Of(new[] { rune }), rune.SoloManaCost, rune.SoloPower, rune.SoloArea, 0f, FieldStatus.None, Color.clear, name, tier, rune.SuccessSound, rune.EffectPrefab);
        #endregion
    }
}
