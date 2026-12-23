using UnityEngine;

namespace Mage
{
    /// <summary>땅속에서 다가오는 연출 (크리스탈 웜): 땅 위에 솟은 흙 둔덕과 지나간 자취, 솟을 자리에서 튀는 흙덩이. 어디에 얼마나 세게 보일지는 기믹(BurrowGimmick)이 정함</summary>
    public sealed class BurrowSequence : MonoBehaviour
    {
        /// <summary>둔덕이 들썩이는 빠르기 (라디안/초)</summary>
        const float HeaveSpeed = 18f;

        /// <summary>둔덕 높이 (넓이 대비)</summary>
        const float MoundHeight = 0.3f;

        /// <summary>둔덕이 들썩이는 폭 (높이 대비)</summary>
        const float HeaveAmount = 0.35f;

        /// <summary>다가올 때 둔덕 지름 (m)</summary>
        const float CrawlSize = 1.3f;

        /// <summary>흙덩이가 튀는 빠르기 (라디안/초). 덩이마다 조금씩 다름</summary>
        const float HopSpeed = 9f;

        /// <summary>흙덩이마다 더 빨리 튀는 몫 (라디안/초)</summary>
        const float HopSpread = 1.7f;

        /// <summary>흙덩이가 튀는 높이 (m, 세기 1)</summary>
        const float HopHeight = 1.5f;

        /// <summary>안쪽 흙덩이가 있는 곳 (솟을 자리 반지름 대비)</summary>
        const float InnerRing = 0.45f;

        /// <summary>흙 둔덕 (넓이와 높이가 1인 도형. 인스펙터에서만 연결)</summary>
        [SerializeField] Transform _mound;

        /// <summary>지나간 자취 (인스펙터에서만 연결)</summary>
        [SerializeField] TrailRenderer _trail;

        /// <summary>튀는 흙덩이 (인스펙터에서만 연결)</summary>
        [SerializeField] Transform[] _clods;

        /// <summary>들썩인 시간 (초)</summary>
        float _time;

        #region Crawl - 땅속으로 다가옴: 그 자리에 들썩이는 둔덕을 보이고 자취를 남김 (다가오는 동안 매 프레임 부름)
        /// <param name="ground">지금 있는 땅 자리</param>
        /// <param name="dt">흐를 시간 (초)</param>
        public void Crawl(Vector3 ground, float dt)
        {
            ShowMound(ground, CrawlSize, dt);
            ShowClods(false);
            _trail.transform.position = ground;
            if (_trail.emitting) return;
            _trail.Clear();
            _trail.emitting = true;
        }
        #endregion

        #region Shake - 솟을 자리가 흔들림: 둔덕이 넓어지고 흙덩이가 튐 (흔들리는 동안 매 프레임 부름)
        /// <param name="ground">솟을 땅 자리</param>
        /// <param name="radius">흔들리는 반지름 (m)</param>
        /// <param name="strength">세기 (0~1)</param>
        /// <param name="dt">흐를 시간 (초)</param>
        public void Shake(Vector3 ground, float radius, float strength, float dt)
        {
            ShowMound(ground, Mathf.Lerp(CrawlSize, radius * 2f, strength), dt);
            ShowClods(true);
            _trail.emitting = false;
            for (int i = 0; i < _clods.Length; i++)
            {
                // 덩이가 있는 둘레 (안쪽과 바깥쪽을 번갈아)
                float ring = i % 2 == 0 ? radius : radius * InnerRing;
                // 튄 높이 (m)
                float hop = Mathf.Abs(Mathf.Sin(_time * (HopSpeed + i % 3 * HopSpread) + i)) * HopHeight * strength;
                _clods[i].position = GimmickCalculator.OnRing(ground, GimmickCalculator.RingSlot(0f, i, _clods.Length), ring) + Vector3.up * hop;
            }
        }
        #endregion

        #region Hide - 다 감춤 (지나간 자취는 저절로 옅어짐)
        public void Hide()
        {
            _mound.gameObject.SetActive(false);
            _trail.emitting = false;
            ShowClods(false);
        }
        #endregion

        #region ShowMound - 그 자리에 그 넓이로 들썩이는 둔덕을 보임
        /// <param name="ground">땅 자리</param>
        /// <param name="size">지름 (m)</param>
        /// <param name="dt">흐를 시간 (초)</param>
        void ShowMound(Vector3 ground, float size, float dt)
        {
            _time += dt;
            if (!_mound.gameObject.activeSelf) _mound.gameObject.SetActive(true);
            _mound.position = ground;
            _mound.localScale = new Vector3(size, size * MoundHeight * (1f + Mathf.Sin(_time * HeaveSpeed) * HeaveAmount), size);
        }
        #endregion

        #region ShowClods - 흙덩이를 켜거나 끔 (바뀔 때만)
        /// <param name="on">켤지</param>
        void ShowClods(bool on)
        {
            if (_clods.Length == 0 || _clods[0].gameObject.activeSelf == on) return;
            foreach (Transform clod in _clods) clod.gameObject.SetActive(on);
        }
        #endregion
    }
}
