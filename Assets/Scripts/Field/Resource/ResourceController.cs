using System;
using UnityEngine;

namespace Mage
{
    /// <summary>자원 군락 캡슐 (씬의 ResourceSites 오브젝트): 차원문에 딸린 군락은 그 판에 열린 후보의 것만 보이고, 낮과 밤에 모습이 다른 것(달맞이꽃·벼락 맞은 나무·별똥돌)은 해가 뜨고 질 때 바뀜. 모양만 있고 아직 못 주움</summary>
    public sealed partial class ResourceController : MonoBehaviour
    {
        /// <summary>군락 (자식. 섬 만들기 창이 놓으면서 채움)</summary>
        [SerializeField] ResourceView[] _sites;

        /// <summary>그 차원문의 몇째 후보가 열렸는지 묻는 함수</summary>
        Func<string, int> _openedSite;

        /// <summary>해가 떠 있는지 묻는 함수 (Init 전엔 null: 아무것도 안 함)</summary>
        Func<bool> _isSunUp;

        /// <summary>지금 낮 모습인지</summary>
        bool _isDay;

        #region Init - 차원문과 해를 묻는 함수를 받고 지금에 맞게 보임
        /// <param name="openedSite">그 차원문의 몇째 후보가 열렸는지 묻는 함수 (차원문 id → 0부터)</param>
        /// <param name="isSunUp">해가 떠 있는지 묻는 함수</param>
        public void Init(Func<string, int> openedSite, Func<bool> isSunUp)
        {
            _openedSite = openedSite ?? throw new ArgumentNullException(nameof(openedSite));
            _isSunUp = isSunUp ?? throw new ArgumentNullException(nameof(isSunUp));
            Open();
            Dress(_isSunUp());
        }
        #endregion

        #region Update - 해가 뜨고 지면 모습을 바꿈
        void Update()
        {
            if (_isSunUp != null && _isSunUp() != _isDay) Dress(!_isDay);
        }
        #endregion

        #region Open - 차원문에 딸린 군락은 열린 후보의 것만 보임
        void Open()
        {
            foreach (ResourceView site in _sites)
                site.gameObject.SetActive(string.IsNullOrEmpty(site.Portal) || _openedSite(site.Portal) == site.Candidate);
        }
        #endregion

        #region Dress - 낮과 밤에 모습이 다른 것을 그때의 모습으로
        /// <param name="isDay">해가 떠 있는지</param>
        void Dress(bool isDay)
        {
            _isDay = isDay;
            foreach (ResourceView site in _sites)
            foreach (ResourceLookView look in site.Looks)
            {
                if (look.Day != null) look.Day.SetActive(isDay);
                if (look.Night != null) look.Night.SetActive(!isDay);
            }
        }
        #endregion
    }
}
