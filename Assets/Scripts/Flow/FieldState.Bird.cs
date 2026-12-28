using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    // 새: 새 캡슐과 새 하위 상태를 만들어 잇고, 새가 묻는 것(초식 동물인지, 박쥐가 나오는 어귀)에 답함
    public sealed partial class FieldState
    {
        /// <summary>새 캡슐 (땅마다 앉는 새·독수리·까마귀·박쥐)</summary>
        BirdService _birds;

        /// <summary>새 하위 상태 (까마귀가 모일 곳, 새 떼 예고, 고기 줍기)</summary>
        BirdSubState _birdSubState;

        #region OpenBirds - 새 캡슐과 하위 상태를 만들고, 파티 둘레의 새를 놓음 (시계와 상호작용 하위 상태를 만든 다음에 부름)
        void OpenBirds()
        {
            _service.IsGrazer = IsGrazer;
            _birds = new BirdService(Game.Run.Bird, _view.Birds, _service, () => _view.Clock.Day, () => _view.Clock.Part, () => _weather.Now == Weather.Rain)
            {
                BatsAt = _ecosystem.BatsAt,
                LandAt = _land.LandAt,
            };
            _birds.SetRoosts(FindRoosts());
            _birdSubState = new BirdSubState(_view.Player, _view.Clock, _service, _view.Dens, _birds, _herds, _ecosystem, _party, _expedition);
            _interactSubState.MeatPicked += _birdSubState.Pick;
            _birds.Open(_view.Entry.position);
        }
        #endregion

        #region CloseBirds - 새 하위 상태와 고기 줍기 연결을 끊음 (안 만들었으면 아무 일 없음)
        void CloseBirds()
        {
            if (_birdSubState == null) return;
            _birdSubState.Unbind();
            _interactSubState.MeatPicked -= _birdSubState.Pick;
        }
        #endregion

        #region IsGrazer - 초식 동물인지 (앉아 있는 새가 안 놀람. 사는 자리가 없는 몬스터는 아님)
        /// <param name="enemy">볼 몬스터</param>
        bool IsGrazer(EnemyController enemy)
        {
            // 사는 자리의 지금 모습
            HabitatSpec home = _ecosystem.Look(enemy.SpawnKey);
            return home.IsKnown && EcosystemService.IsGrazer(home.Kind);
        }
        #endregion

        #region FindRoosts - 박쥐가 사는 동굴마다 나오는 어귀 (수정 동굴은 그 판에 열린 차원문, 나머지는 고블린 동굴의 자리)
        IEnumerable<RoostSpec> FindRoosts()
        {
            foreach ((string id, string cave) in _ecosystem.FindRoosts())
            {
                // 어귀 (없으면 null)
                Transform mouth = null;
                foreach (PortalView portal in _view.Portals)
                    if (portal.Id == cave) mouth = portal.transform;
                foreach (SpawnPointView point in _view.SpawnPoints)
                    if (point.Id == cave) mouth = point.transform;
                if (mouth != null) yield return new RoostSpec(id, mouth);
                else Debug.LogWarning($"[Field] 박쥐가 나올 동굴 없음: {id}");
            }
        }
        #endregion
    }
}
