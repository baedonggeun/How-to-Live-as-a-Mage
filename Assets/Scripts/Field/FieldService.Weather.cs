using System;
using System.Collections.Generic;

namespace Mage
{
    // 날씨: 지금 날씨가 주문 위력과 적이 알아채는 거리에 주는 배율, 비에 젖은 적에게 번지는 전기
    public sealed partial class FieldService
    {
        /// <summary>맞은 적 하나의 둘레 적 (번질 때마다 다시 씀)</summary>
        readonly List<FieldUnitController> _near = new();

        /// <summary>전기가 번진 적 (번질 때마다 다시 씀)</summary>
        readonly List<FieldUnitController> _shocked = new();

        /// <summary>마법사가 있는 곳의 지금 날씨를 묻는 함수 (상태가 넣음. 던전 안이면 맑음)</summary>
        public Func<Weather> WeatherNow { get; set; } = () => Weather.Clear;

        /// <summary>지금 날씨에서 적이 알아채는 거리 배율 (안개면 짧아짐)</summary>
        public float NoticeScale => WeatherCalculator.NoticeScale(WeatherNow());

        /// <summary>비에 젖은 몸에 전기가 번짐 (번진 몸)</summary>
        public event Action<FieldUnitController> ShockSpread;

        #region PowerScale - 지금 날씨에서 그 원소 주문의 위력 배율
        /// <param name="element">주문 원소</param>
        public float PowerScale(SpellElement element) => WeatherCalculator.PowerScale(WeatherNow(), element);
        #endregion

        #region SpreadShock - 비가 오고 전기 주문이면, 맞은 몸들 둘레의 안 맞은 같은 편에게 한 번씩 번짐 (맞은 피해의 절반, 상태 이상은 안 번짐, 번진 몸에서 또 번지지는 않음)
        /// <param name="hit">주문에 바로 맞은 몸들 (맞고 죽은 몸도 넣음)</param>
        /// <param name="damage">맞은 피해</param>
        /// <param name="element">주문 원소</param>
        /// <param name="source">때린 몸</param>
        public void SpreadShock(List<FieldUnitController> hit, float damage, SpellElement element, FieldUnitController source)
        {
            if (hit == null) throw new ArgumentNullException(nameof(hit));
            if (!WeatherCalculator.SpreadsShock(WeatherNow(), element)) return;
            _shocked.Clear();
            foreach (FieldUnitController unit in hit)
            {
                FindInRadius(unit.Team, unit.transform.position, WeatherCalculator.ShockRadius, _near);
                foreach (FieldUnitController other in _near)
                    if (!hit.Contains(other) && !_shocked.Contains(other)) _shocked.Add(other);
            }
            foreach (FieldUnitController other in _shocked)
            {
                other.TakeSpell(damage * WeatherCalculator.ShockScale, FieldStatus.None, element, source);
                ShockSpread?.Invoke(other);
            }
        }
        #endregion
    }
}
