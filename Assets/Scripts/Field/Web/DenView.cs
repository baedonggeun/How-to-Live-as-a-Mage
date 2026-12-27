using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>거미굴 하나의 씬 참조: 굴 가운데(이 자리)와 크기, 어귀, 끌고 온 사람을 묶어 두는 자리, 거기 사는 무리의 자리, 거미줄 (로직은 현장 규칙과 기믹이, 섬의 거미줄은 DenService가 함)</summary>
    public sealed class DenView : MonoBehaviour
    {
        /// <summary>굴 안으로 칠 반지름 (m, 가운데에서 평면 거리)</summary>
        [SerializeField, Min(0f)] float _radius = 9f;

        /// <summary>굴 어귀 (굴 밖을 봄)</summary>
        [SerializeField] Transform _mouth;

        /// <summary>끌고 온 사람을 묶어 두는 자리</summary>
        [SerializeField] Transform[] _ties;

        /// <summary>이 굴에 사는 무리의 자리 (시험용 평지의 굴이면 비움)</summary>
        [SerializeField] SpawnPointView _point;

        /// <summary>굴 안팎의 거미줄 (날마다 넓어지는 차례 = 안에서 바깥. 시험용 평지의 굴이면 비움)</summary>
        [SerializeField] WebController[] _webs;

        /// <summary>굴 안으로 칠 반지름 (m)</summary>
        public float Radius => _radius;

        /// <summary>굴 어귀 (굴 밖을 봄)</summary>
        public Transform Mouth => _mouth;

        /// <summary>끌고 온 사람을 묶어 두는 자리</summary>
        public IReadOnlyList<Transform> Ties => _ties;

        /// <summary>이 굴에 사는 무리의 자리 (시험용 평지의 굴이면 null)</summary>
        public SpawnPointView Point => _point;

        /// <summary>굴 안팎의 거미줄 (날마다 넓어지는 차례)</summary>
        public IReadOnlyList<WebController> Webs => _webs;

        #region Contains - 그 자리가 굴 안인지 (평면 거리로 봄)
        /// <param name="position">볼 자리 (월드)</param>
        public bool Contains(Vector3 position) => Vector3.ProjectOnPlane(position - transform.position, Vector3.up).sqrMagnitude <= _radius * _radius;
        #endregion
    }
}
