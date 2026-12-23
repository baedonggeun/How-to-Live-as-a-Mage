using UnityEngine;

namespace Mage
{
    // 효과: 마나를 쓰고 효과 내기, 방호막 켜고 끄기, 지속 마나 회복
    public sealed partial class FieldCastController
    {
        /// <summary>방호막 남은 시간 (초)</summary>
        float _shieldLeft;

        /// <summary>방호막에 입힌 효과 프리팹 (없으면 null)</summary>
        GameObject _shieldFx;

        /// <summary>지속 마나 회복 남은 시간 (초)</summary>
        float _regenLeft;

        /// <summary>지속 마나 회복이 초당 채우는 마나</summary>
        float _regenPerSecond;

        #region Cast - 마나를 쓰고 효과를 냄: 맞히기·필드·무기 강화·돌 피부는 효과 서비스가 (고른 목표·자리로), 방호막(마나 방패도)·지속 마나 회복은 여기서 (다시 쓰면 시간은 처음부터), 순간이동은 옮겨 갈 자리를 알림. 효과 프리팹이 있으면 입힘
        /// <param name="cast">쓸 주문</param>
        /// <param name="aim">조준해서 고른 목표·자리</param>
        void Cast(FieldCastSpec cast, FieldAimSpec aim)
        {
            _mana.Spend(cast.ManaCost);
            switch (cast.Effect.Work)
            {
                case SpellWork.Shield:
                    _shieldLeft = cast.Duration;
                    ShieldChanged?.Invoke(cast.Power);
                    ShowShield(cast.EffectPrefab);
                    break;
                case SpellWork.SustainedManaRecovery:
                    _regenLeft = cast.Duration;
                    _regenPerSecond = cast.Power;
                    break;
                case SpellWork.Teleport:
                    if (aim.Point.HasValue) Teleported?.Invoke(aim.Point.Value);
                    break;
                default:
                    _effects.Apply(cast, aim);
                    break;
            }
        }
        #endregion

        #region UpdateRegen - 지속 마나 회복이 남았으면 초당 위력만큼 채움 (움직이거나 다른 주문을 써도 이어짐)
        /// <param name="dt">프레임 시간 (초)</param>
        void UpdateRegen(float dt)
        {
            if (_regenLeft <= 0f) return;
            _mana.Gain(_regenPerSecond * Mathf.Min(dt, _regenLeft));
            _regenLeft -= dt;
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
