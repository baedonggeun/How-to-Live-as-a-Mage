using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>무리의 건물 캡슐 (MonoBehaviour 아님. FieldState가 만들고 이음): 건물과 그 자리의 지금 모습을 묻는 함수를 받아, 누가 살면 무리의 단계만큼 세우고, 부순 초소와 야영지는 불탄 모습으로 바꿈. 눈앞에서 솟거나 사라지지 않게, 파티가 옮겨졌거나 등지고 떨어져 있을 때만 바꿈</summary>
    public sealed partial class CampService
    {
        /// <summary>이보다 떨어져 있어야 바꿈 (m)</summary>
        const float ChangeDistance = 100f;

        /// <summary>지금 모습에 맞추는 간격 (초)</summary>
        const float CheckSeconds = 0.5f;

        /// <summary>건물 조각 위아래로 땅을 찾는 거리 (m)</summary>
        const float GroundReach = 10f;

        /// <summary>건물</summary>
        readonly IReadOnlyList<CampView> _camps;

        /// <summary>자리 id로 지금 모습을 묻는 함수</summary>
        readonly Func<string, HabitatSpec> _look;

        /// <summary>마지막으로 본 파티 자리</summary>
        Vector3 _party;

        /// <summary>다음에 맞출 때까지 (초)</summary>
        float _wait;

        #region CampService - 건물과 자리의 지금 모습을 묻는 함수를 받고, 건물 조각을 하나씩 땅에 맞춤 (땅이 고르지 않아서)
        /// <param name="camps">건물</param>
        /// <param name="look">자리 id로 지금 모습을 묻는 함수</param>
        public CampService(IReadOnlyList<CampView> camps, Func<string, HabitatSpec> look)
        {
            _camps = camps ?? throw new ArgumentNullException(nameof(camps));
            _look = look ?? throw new ArgumentNullException(nameof(look));
            foreach (CampView camp in _camps)
            {
                foreach (GameObject stage in camp.Stages) Ground(stage);
                Ground(camp.Ruin);
            }
        }
        #endregion

        #region Open - 건물을 다 지금 모습으로 (들어올 때, 파티가 옮겨졌을 때. 화면이 덮여 있는 동안)
        /// <param name="party">파티 자리</param>
        public void Open(Vector3 party)
        {
            _party = party;
            _wait = CheckSeconds;
            foreach (CampView camp in _camps) Show(camp);
        }
        #endregion

        #region Step - 매 프레임: 0.5초마다 파티가 등지고 떨어져 있는 건물을 지금 모습으로. 파티가 한 번에 멀리 옮겨졌으면 다 바꿈
        /// <param name="eye">파티의 눈 (자리와 보는 쪽)</param>
        /// <param name="dt">프레임 시간 (초)</param>
        public void Step(Transform eye, float dt)
        {
            if (HerdCalculator.FlatDistance(eye.position, _party) > HerdService.JumpDistance)
            {
                Open(eye.position);
                return;
            }
            _party = eye.position;
            _wait -= dt;
            if (_wait > 0f) return;
            _wait = CheckSeconds;
            foreach (CampView camp in _camps)
            {
                // 눈에서 건물까지
                Vector3 to = camp.transform.position - _party;
                if (to.sqrMagnitude > ChangeDistance * ChangeDistance && Vector3.Dot(to, eye.forward) < 0f) Show(camp);
            }
        }
        #endregion

        #region Show - 건물 하나를 지금 모습으로: 누가 살면 무리의 단계까지 선 것을 켜고, 부순 자리면 불탄 것을 켬. 아무도 산 적이 없으면 다 끔
        /// <param name="camp">건물</param>
        void Show(CampView camp)
        {
            // 그 자리의 지금 모습, 누가 사는지, 불탔는지
            HabitatSpec habitat = _look(camp.Point.Id);
            bool stands = habitat.Count > 0;
            bool burnt = !stands && habitat.IsRuined;
            for (int stage = 0; stage < camp.Stages.Length; stage++)
                if (camp.Stages[stage] != null) camp.Stages[stage].SetActive(stands && habitat.Stage >= stage);
            if (camp.Ruin != null) camp.Ruin.SetActive(burnt);
            if (camp.Hearth != null) camp.Hearth.SetActive(stands || burnt);
        }
        #endregion

        #region Ground - 묶음의 조각을 하나씩 바로 아래(위) 땅에 맞춤. 나무나 바위는 땅으로 안 침
        /// <param name="pieces">묶음 (없으면 null)</param>
        static void Ground(GameObject pieces)
        {
            if (pieces == null) return;
            foreach (Transform piece in pieces.transform)
                foreach (RaycastHit hit in Physics.RaycastAll(piece.position + Vector3.up * GroundReach, Vector3.down, GroundReach * 2f))
                    if (hit.collider is TerrainCollider) piece.position = hit.point;
        }
        #endregion
    }
}
