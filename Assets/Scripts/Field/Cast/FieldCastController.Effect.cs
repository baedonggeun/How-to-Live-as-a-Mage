using UnityEngine;

namespace Mage
{
    // 효과: 마나를 쓰고 효과 내기, 방호막 켜고 끄기
    public sealed partial class FieldCastController
    {
        /// <summary>방호막 남은 시간 (초)</summary>
        float _shieldLeft;

        /// <summary>방호막에 입힌 효과 프리팹 (없으면 null)</summary>
        GameObject _shieldFx;

        #region Cast - 마나를 쓰고 효과를 냄: 탄·폭발 탄·물탄·부채꼴 세 발·화염 벽·바로·범위·무기 강화·돌 피부는 효과 서비스가 (고른 목표·자리로), 방호막(마나 방패도)은 여기서. 효과 프리팹이 있으면 입힘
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
    }
}
