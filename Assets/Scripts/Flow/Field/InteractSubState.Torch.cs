using UnityEngine.Localization;

namespace Mage
{
    // 횃불: 용병 앞에서 F로 건네고 돌려받기, 용병 앞 안내 글
    public sealed partial class InteractSubState
    {
        /// <summary>용병 지점 id (횃불 건네기·돌려받기)</summary>
        const string MercenaryId = "mercenary";

        /// <summary>떨어진 횃불 지점 id (줍기)</summary>
        const string TorchId = "torch";

        /// <summary>횃불을 안 든 용병 앞 안내 글 키 ({0} 가진 횃불 수)</summary>
        const string TorchGiveKey = "field.torch_give";

        /// <summary>횃불을 든 용병 앞 안내 글 키</summary>
        const string TorchTakeKey = "field.torch_take";

        /// <summary>건넬 횃불이 없을 때 토스트 키</summary>
        const string TorchNoneKey = "field.torch_none";

        #region HandTorch - 용병이 횃불을 들고 있으면 돌려받고, 아니면 가진 횃불 하나를 켜서 건넴 (없으면 토스트)
        /// <param name="merc">바라본 용병</param>
        void HandTorch(MercenaryController merc)
        {
            if (merc.Torch != null)
            {
                _torch.Return(merc.ReleaseTorch());
                return;
            }
            if (_torch.Owned <= 0)
            {
                UIManager.Instance.ShowToast(Table, TorchNoneKey);
                return;
            }
            merc.HoldTorch(_torch.Take());
            UpdateTorchLabels();
        }
        #endregion

        #region UpdateTorchLabels - 용병마다 앞 안내 글을 건네기(가진 수)·돌려받기로 바꾸고, 바라보는 중이면 안내를 다시 보임
        void UpdateTorchLabels()
        {
            foreach (MercenaryController merc in _party.Mercenaries)
            {
                if (merc == null) continue;
                // 이 용병 앞 안내 글 (값을 먼저 넣고 문구를 바꿈)
                LocalizedString label = merc.Point.Label;
                label.Arguments = new object[] { _torch.Owned };
                label.SetReference(Table, merc.Torch != null ? TorchTakeKey : TorchGiveKey);
            }
            _detector.Refresh();
        }
        #endregion
    }
}
