using UnityEngine;

namespace Mage
{
    // 하늘·날씨: 마법사가 땅속인지, 주문과 적이 받는 날씨, 꽃가루와 반딧불이가 떠다니는 땅, 밤에 검은 윤곽으로 보일 적을 하늘 캡슐에 넘김
    public sealed partial class FieldState
    {
        #region IsUnderground - 마법사가 땅속(고블린 던전 안)이라 바깥 하늘·날씨가 안 닿는지
        bool IsUnderground() => _dungeon.IsInside(_view.Player.transform.position);
        #endregion

        #region WeatherHere - 마법사가 있는 곳의 날씨 (땅속이면 맑음)
        Weather WeatherHere() => IsUnderground() ? Weather.Clear : _weather.Now;
        #endregion

        #region HasMotes - 꽃가루와 반딧불이가 떠다니는 땅인지 (바다·물·뜨거운 땅·용암과 눈 덮인 하늘섬 산에는 없음. 임시)
        /// <param name="at">자리</param>
        bool HasMotes(Vector3 at) => _land.IsLand(at) && !_land.IsMountain(at) && _land.GroundAt(at) is GroundKind.Solid or GroundKind.Mud;
        #endregion

        #region OnEnemyRegistered - 적을 놓음 (현장 규칙 알림): 밤에 검은 윤곽으로 보이게 함
        /// <param name="enemy">놓은 적</param>
        void OnEnemyRegistered(EnemyController enemy) => _view.Sky.AddSilhouette(enemy);
        #endregion

        #region OnCorpseSpawned - 시체를 놓음 (숲 적 캡슐 알림): 시체도 밤에 검은 윤곽으로 보이게 함
        /// <param name="corpse">시체</param>
        void OnCorpseSpawned(EnemyController corpse) => _view.Sky.AddSilhouette(corpse);
        #endregion
    }
}
