using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>동물이 숨는 곳의 종류</summary>
    public enum HideoutKind
    {
        /// <summary>없음 (숨지 않고 달아나기만 함)</summary>
        None,

        /// <summary>굴 (토끼)</summary>
        Burrow,

        /// <summary>절벽 (산양)</summary>
        Cliff,

        /// <summary>연못 (비버)</summary>
        Pond,
    }

    /// <summary>동물이 숨는 곳 하나 (토끼 굴·산양 절벽·비버 연못): 종류, 입구, 입구에서 지나는 곳, 숨는 자리, 숨으면 안 보이는지. 로직 없음</summary>
    public sealed class HideoutView : MonoBehaviour
    {
        /// <summary>종류</summary>
        [SerializeField] HideoutKind _kind;

        /// <summary>입구 (걸어서 닿는 길찾기 바닥 위. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _mouth;

        /// <summary>입구에서 자리까지 차례로 지나는 곳 (절벽 모서리. 없으면 곧게 감. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform[] _path;

        /// <summary>숨는 자리 (무리가 나눠 가짐. 한 곳 이상. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform[] _spots;

        /// <summary>숨으면 안 보이고 안 맞는지 (굴·물속. 절벽은 보임)</summary>
        [SerializeField] bool _covers;

        /// <summary>종류</summary>
        public HideoutKind Kind => _kind;

        /// <summary>입구</summary>
        public Transform Mouth => _mouth;

        /// <summary>입구에서 자리까지 차례로 지나는 곳</summary>
        public IReadOnlyList<Transform> Path => _path;

        /// <summary>숨는 자리</summary>
        public IReadOnlyList<Transform> Spots => _spots;

        /// <summary>숨으면 안 보이고 안 맞는지</summary>
        public bool Covers => _covers;
    }
}
