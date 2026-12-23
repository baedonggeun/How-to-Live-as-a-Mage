namespace Mage
{
    // 날씨: 비 오는 날 약해지는 불 주문, 젖은 적에게 번진 전기 표시 (번지는 피해는 현장 규칙이 줌)
    public sealed partial class SpellEffectService
    {
        #region InWeather - 지금 날씨에서 나가는 위력으로 바꾼 주문 (비 오는 날 불 주문은 약해짐)
        /// <param name="cast">주문</param>
        FieldCastSpec InWeather(FieldCastSpec cast) => cast.Scaled(_field.PowerScale(cast.Effect.Element));
        #endregion

        #region ShowShock - 전기가 번진 몸에 기본 크기의 전기색 터짐을 보임
        /// <param name="unit">번진 몸</param>
        void ShowShock(FieldUnitController unit) => Flash(unit.AimPoint, 0f, ElementColors[SpellElement.Electric]);
        #endregion
    }
}
