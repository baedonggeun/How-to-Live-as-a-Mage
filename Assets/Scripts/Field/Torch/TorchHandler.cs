using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mage
{
    /// <summary>횃불 캡슐 (MonoBehaviour 아님. FieldState가 만들고 이음): 횃불 판 데이터·프리팹을 받아, 가진 횃불을 켜서 내주고 돌려받음. 든 용병이 쓰러지면 그 자리에 떨어뜨리고, 바닥의 횃불을 주우면 가진 횃불로 돌아옴. 켜진 횃불 목록은 밤에 둘레를 제 색으로 보일 때 쓰고, 빛의 세기는 받은 화면 밝기를 따라감. 횃불은 닳지 않고, 바닥에 두고 숲을 나가면 잃음 (임시)</summary>
    public sealed partial class TorchHandler
    {
        /// <summary>바닥에 떨어진 횃불이 기운 각도 (도. 땅에 비스듬히 꽂힘)</summary>
        const float GroundTilt = 20f;

        /// <summary>횃불 판 데이터</summary>
        readonly TorchEntry _data;

        /// <summary>횃불 프리팹 (Torch.prefab)</summary>
        readonly TorchView _prefab;

        /// <summary>켜진 횃불 (용병이 들고 있는 것, 바닥에 떨어진 것)</summary>
        readonly List<TorchView> _lit = new();

        /// <summary>횃불 빛에 곱하는 화면 밝기 (1 = 프리팹에 적힌 세기)</summary>
        float _exposure = 1f;

        /// <summary>가진 횃불 수 (들고 있거나 바닥에 떨어진 것은 빼고)</summary>
        public int Owned => _data.Owned;

        /// <summary>켜진 횃불 (목록이 바뀌면 그대로 따라감)</summary>
        public IReadOnlyList<TorchView> Lit => _lit;

        /// <summary>가진 횃불 수가 바뀜</summary>
        public event Action OwnedChanged;

        #region TorchHandler - 횃불 판 데이터·프리팹을 받음
        /// <param name="data">횃불 판 데이터</param>
        /// <param name="prefab">횃불 프리팹</param>
        public TorchHandler(TorchEntry data, TorchView prefab)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _prefab = prefab != null ? prefab : throw new ArgumentNullException(nameof(prefab));
        }
        #endregion

        #region Take - 가진 횃불 하나를 켜서 내줌 (없으면 null)
        public TorchView Take()
        {
            if (_data.Owned <= 0) return null;
            // 켠 횃불
            TorchView torch = Object.Instantiate(_prefab);
            _lit.Add(torch);
            Shine(torch);
            SetOwned(_data.Owned - 1);
            return torch;
        }
        #endregion

        #region Return - 횃불을 가진 횃불로 돌려받음 (용병이 들던 것, 바닥에서 주운 것)
        /// <param name="torch">켜진 횃불</param>
        public void Return(TorchView torch)
        {
            if (torch == null) throw new ArgumentNullException(nameof(torch));
            _lit.Remove(torch);
            Object.Destroy(torch.gameObject);
            SetOwned(_data.Owned + 1);
        }
        #endregion

        #region Drop - 횃불을 그 자리 바닥에 떨어뜨림 (켜져 있던 것은 켜진 채로 남고, 바라보고 주울 수 있음)
        /// <param name="torch">켜진 횃불</param>
        /// <param name="at">떨어질 자리</param>
        public void Drop(TorchView torch, Vector3 at)
        {
            if (torch == null) throw new ArgumentNullException(nameof(torch));
            torch.transform.SetPositionAndRotation(FieldService.Sample(at), Quaternion.Euler(0f, 0f, GroundTilt));
            torch.Collider.enabled = true;
        }
        #endregion

        #region BlowOut - 그 거리 안(같은 층)의 켜진 횃불을 다 끔 (포효. 손에 든 것도 바닥의 것도). 꺼진 것은 든 용병이 다시 붙이거나 주워야 함
        /// <param name="from">포효한 자리</param>
        /// <param name="radius">닿는 거리 (m)</param>
        public void BlowOut(Vector3 from, float radius)
        {
            for (int i = _lit.Count - 1; i >= 0; i--)
            {
                // 이 횃불
                TorchView torch = _lit[i];
                if (!FieldService.SameLevel(torch.transform.position, from) || FieldService.Distance(from, torch.transform.position) > radius) continue;
                torch.SetLit(false);
                _lit.RemoveAt(i);
            }
        }
        #endregion

        #region Relight - 꺼진 횃불을 다시 켬 (든 용병이 불을 붙임. 이미 켜져 있으면 아무 일 없음)
        /// <param name="torch">꺼진 횃불</param>
        public void Relight(TorchView torch)
        {
            if (torch == null) throw new ArgumentNullException(nameof(torch));
            if (torch.IsLit) return;
            torch.SetLit(true);
            _lit.Add(torch);
            Shine(torch);
        }
        #endregion

        #region SetExposure - 화면 밝기가 바뀜: 켜진 횃불 빛을 거기에 맞춤 (어두워서 눈이 익으면 횃불도 그만큼 밝게 보임)
        /// <param name="exposure">화면 밝기 배율</param>
        public void SetExposure(float exposure)
        {
            _exposure = exposure;
            foreach (TorchView torch in _lit) Shine(torch);
        }
        #endregion

        #region Shine - 횃불 하나의 빛을 지금 화면 밝기에 맞춤
        /// <param name="torch">켜진 횃불</param>
        void Shine(TorchView torch) => torch.Light.intensity = _prefab.Light.intensity * _exposure;
        #endregion

        #region SetOwned - 가진 횃불 수를 바꾸고 알림
        /// <param name="count">가진 횃불 수</param>
        void SetOwned(int count)
        {
            _data.Owned = count;
            OwnedChanged?.Invoke();
        }
        #endregion
    }
}
