using System;
using UnityEngine;

namespace Mage
{
    // 횃불: 손에 들고 놓기. 든 동안 활을 쏘는 직업(레인저)도 소검으로 붙어서 싸움 (Fight가 Shoots로 물음)
    public sealed partial class MercenaryController
    {
        /// <summary>횃불을 드는 손 (도형 묶음 안. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _torchHand;

        /// <summary>F로 횃불을 건네고 돌려받는 지점 (같은 오브젝트, 지점 id mercenary. 인스펙터에서만 연결)</summary>
        [SerializeField] InteractPointView _point;

        /// <summary>F로 횃불을 건네고 돌려받는 지점 (안내 글은 상호작용 하위 상태가 바꿈)</summary>
        public InteractPointView Point => _point;

        /// <summary>들고 있는 횃불 (없으면 null)</summary>
        public TorchView Torch { get; private set; }

        /// <summary>떨어져서 활을 쏘는지 (횃불을 들면 활을 못 씀)</summary>
        bool Shoots => Entry.Job.Ranged && Torch == null;

        #region HoldTorch - 횃불을 손에 듦
        /// <param name="torch">켜진 횃불</param>
        public void HoldTorch(TorchView torch)
        {
            if (torch == null) throw new ArgumentNullException(nameof(torch));
            Torch = torch;
            torch.transform.SetParent(_torchHand, false);
        }
        #endregion

        #region ReleaseTorch - 들고 있던 횃불을 손에서 놓아 내줌 (없으면 null)
        public TorchView ReleaseTorch()
        {
            // 들고 있던 횃불
            TorchView torch = Torch;
            Torch = null;
            if (torch != null) torch.transform.SetParent(null, true);
            return torch;
        }
        #endregion
    }
}
