using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>드라이어드 숲 캡슐 (MonoBehaviour 아님. FieldState가 만들고 이음): 드라이어드 숲과 거미굴 둘레의 나무 묶음을 현장 규칙에 잇고, 타거나 트렌트로 깨서 없어진 나무를 다음 날 파티가 안 볼 때 다시 세움. 숲의 싸움은 GroveController가, 거기 사는 몬스터가 나오고 들어가는 것은 무리 캡슐이 함</summary>
    public sealed partial class GroveService
    {
        /// <summary>파티가 이보다 떨어져 등지고 있어야 나무를 다시 세움 (m)</summary>
        const float GrowDistance = 100f;

        /// <summary>다시 세울 숲이 있는지 보는 간격 (초)</summary>
        const float CheckSeconds = 0.5f;

        /// <summary>드라이어드 숲과 거미굴 둘레의 나무 묶음</summary>
        readonly IReadOnlyList<GroveController> _groves;

        /// <summary>하루가 지나 나무를 다시 세울 숲</summary>
        readonly List<GroveController> _due = new();

        /// <summary>다음에 볼 때까지 (초)</summary>
        float _wait;

        #region GroveService - 숲과 현장 규칙을 받고, 숲과 나무를 현장 규칙에 이음
        /// <param name="groves">드라이어드 숲과 거미굴 둘레의 나무 묶음</param>
        /// <param name="field">현장 규칙</param>
        public GroveService(IReadOnlyList<GroveController> groves, FieldService field)
        {
            _groves = groves ?? throw new ArgumentNullException(nameof(groves));
            if (field == null) throw new ArgumentNullException(nameof(field));
            foreach (GroveController grove in _groves)
            {
                grove.Init(field, field.NewPack());
                field.RegisterGrove(grove);
                foreach (GroveTreeController tree in grove.Trees) field.RegisterTree(tree.Shade);
            }
        }
        #endregion

        #region PassDay - 하루가 지남: 안 서 있는 나무가 있는 숲을 다시 세울 차례로 적음
        public void PassDay()
        {
            foreach (GroveController grove in _groves)
                if (grove.IsDamaged && !_due.Contains(grove)) _due.Add(grove);
        }
        #endregion

        #region Step - 매 프레임: 0.5초마다, 다시 세울 숲 가운데 싸움이 없고 파티가 등지고 떨어져 있는 숲의 나무를 다 다시 세움
        /// <param name="eye">파티의 눈 (자리와 보는 쪽)</param>
        /// <param name="dt">프레임 시간 (초)</param>
        public void Step(Transform eye, float dt)
        {
            _wait -= dt;
            if (_wait > 0f) return;
            _wait = CheckSeconds;
            for (int i = _due.Count - 1; i >= 0; i--)
            {
                // 눈에서 숲까지
                Vector3 to = _due[i].transform.position - eye.position;
                if (_due[i].IsHarmed || to.sqrMagnitude < GrowDistance * GrowDistance || Vector3.Dot(to, eye.forward) > 0f) continue;
                _due[i].Regrow();
                _due.RemoveAt(i);
            }
        }
        #endregion
    }
}
