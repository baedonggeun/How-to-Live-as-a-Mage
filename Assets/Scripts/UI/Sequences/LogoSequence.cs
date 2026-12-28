using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Mage
{
    /// <summary>게임을 켤 때 회사 로고 영상을 한 번 트는 연출 (Boot CoverCanvas/Logo에 붙음). 검은 바탕은 그대로 둠. Skip이 오면 바로 끝. 엔진 로고는 없음 (유니티 시작 화면도 꺼 둠, Player Settings > Splash Image)</summary>
    public sealed class LogoSequence : MonoBehaviour
    {
        /// <summary>영상을 기다려 주는 최대 시간 (초). 이만큼 지나도 준비가 안 되거나 영상 길이보다 이만큼 더 지나도 안 끝나면, 에러를 남기고 그냥 진행 (로고에 갇히지 않게)</summary>
        const float VideoTimeoutSeconds = 4f;

        /// <summary>회사 로고 영상 재생기 (CompanyLogo. Play On Awake·Loop 끔, 로고 밑에서 로딩하는 동안 게임 시간이 0이라 Time Update Mode = Unscaled Game Time. 인스펙터에서만 연결)</summary>
        [SerializeField] VideoPlayer _video;

        /// <summary>영상이 보이는 그림 (CompanyLogo, 꺼 둔 채 시작). 첫 장이 나오면 켜고 끝나면 끔 (인스펙터에서만 연결)</summary>
        [SerializeField] RawImage _videoImage;

        /// <summary>넘기기 요청이 왔는지. 켜지면 영상이 바로 끝남</summary>
        bool _skipped;

        #region Play - 영상을 준비해서 끝까지 틂. 끝나면 로고는 안 보이고 바탕만 남음. Skip이 오면 다음 프레임에 끝남
        public IEnumerator Play()
        {
            _skipped = false;
            if (!PrepareVideo()) yield break;
            yield return PlayVideo();
            ReleaseVideo();
        }
        #endregion

        #region Skip - 로고 연출을 끊음 (로고 화면은 TransitionManager가 끔)
        public void Skip() => _skipped = true;
        #endregion

        #region PrepareVideo - 재생기가 그릴 텍스처와 화면에 보일 텍스처를 영상 크기로 만들고 영상을 엶. 연결이 빠졌으면 에러를 남기고 false (로고 없이 진행)
        bool PrepareVideo()
        {
            if (_video == null || _video.clip == null || _videoImage == null)
            {
                Debug.LogError("[Logo] 회사 로고 영상 연결 안 됨", this);
                return false;
            }
            // 영상 크기 (픽셀)
            int width = (int)_video.clip.width, height = (int)_video.clip.height;
            // 유니티가 영상 색을 선형으로 바꾸는 식은 어림이라 어두운 번짐이 뭉개짐. 그래서 영상 가져오기 설정의 sRGB를 끄고,
            // 재생기가 적은 색 값을 바꾸지 않은 채 sRGB 텍스처로 옮겨 담아 그래픽카드가 정확한 식으로 읽게 함
            _video.targetTexture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { name = "CompanyLogo Raw" };
            _videoImage.texture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "CompanyLogo" };
            _video.Prepare();
            return true;
        }
        #endregion

        #region PlayVideo - 영상이 준비되면 끝까지 틂. 영상을 못 열었거나 준비·재생이 늦으면 에러만 남기고 끝. 넘기면 바로 끝
        IEnumerator PlayVideo()
        {
            // waited: 준비를 기다린 시간 (초)
            for (float waited = 0f; !_video.isPrepared && waited < VideoTimeoutSeconds && !_skipped; waited += Time.unscaledDeltaTime)
            {
                yield return null;
            }
            if (_skipped) yield break;
            if (!_video.isPrepared)
            {
                Debug.LogError("[Logo] 회사 로고 영상을 제때 못 엶. 건너뜀", this);
                yield break;
            }
            _video.Play();
            // elapsed: 틀기 시작한 뒤 지난 시간 (초)
            for (float elapsed = 0f; _video.isPlaying && !_skipped; elapsed += Time.unscaledDeltaTime)
            {
                if (elapsed > _video.length + VideoTimeoutSeconds)
                {
                    Debug.LogError("[Logo] 회사 로고 영상이 제때 안 끝남. 건너뜀", this);
                    yield break;
                }
                // 첫 장이 그려진 뒤부터 보임 (빈 텍스처가 번쩍이지 않게)
                if (_video.frame >= 0)
                {
                    Graphics.CopyTexture(_video.targetTexture, _videoImage.texture);
                    _videoImage.enabled = true;
                }
                yield return null;
            }
        }
        #endregion

        #region ReleaseVideo - 영상을 숨기고 멈춘 뒤 텍스처 둘을 놓아줌
        void ReleaseVideo()
        {
            _videoImage.enabled = false;
            _video.Stop();
            Destroy(_video.targetTexture);
            Destroy(_videoImage.texture);
        }
        #endregion
    }
}
