using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Mage
{
    // 구름 그림자: 조명에 무늬(light cookie)를 붙여 땅·나무·사람이 다 구름 그늘을 받게 함. 무늬를 조명에 그냥 붙이면 해가 도는 만큼 땅 위를 미끄러지므로, 매 프레임 땅의 자리로 다시 그림 (Mage/CloudMap). 무늬는 눈 둘레만 덮고 그 너머는 해가 드는 것으로 봄 (먼 곳 안개에 잠겨 안 보임)
    public sealed partial class SkyController
    {
        /// <summary>무늬가 덮는 네모의 너비 (m. 눈이 가운데)</summary>
        const float CloudWidth = 4096f;

        /// <summary>무늬 그림의 한 변 (점)</summary>
        const int CloudTexels = 512;

        /// <summary>무늬를 맞추는 땅의 높이 (m. 섬 땅의 가운데 값). 눈높이에 맞추면 언덕을 오르내리는 만큼 무늬가 밀림</summary>
        const float CloudGround = 100f;

        /// <summary>구름이 흘러가는 쪽 (동쪽, 북쪽). 하늘의 구름과 같음 (Sky 셰이더)</summary>
        static readonly Vector2 CloudFlow = new Vector2(-0.006f, -0.0035f).normalized;

        /// <summary>구름 무늬 셰이더 값: 가운데 자리(동쪽, 북쪽)·너비·그늘이 지는 정도, 그림의 가로·세로가 땅에서 향하는 쪽, 흘러온 거리(동쪽, 북쪽)·덩어리 크기</summary>
        static readonly int CloudPlaceId = Shader.PropertyToID("_CloudPlace"), CloudAxesId = Shader.PropertyToID("_CloudAxes"), CloudDriftId = Shader.PropertyToID("_CloudDrift");

        /// <summary>구름 무늬를 그리는 재질 (Mage/CloudMap. 인스펙터에서만 연결)</summary>
        [SerializeField] Material _cloudMaterial;

        /// <summary>구름 덩어리의 크기 (m, 임시)</summary>
        [SerializeField, Min(1f)] float _cloudSize = 200f;

        /// <summary>구름이 흐르는 빠르기 (초속 m, 임시)</summary>
        [SerializeField, Min(0f)] float _cloudSpeed = 8f;

        /// <summary>구름 그림자의 세기 (0 = 끔, 1 = 정한 만큼)</summary>
        [SerializeField, Range(0f, 1f)] float _cloudStrength = 1f;

        /// <summary>조명에 붙인 무늬 (흰색 = 해가 듦)</summary>
        RenderTexture _cloudMap;

        /// <summary>조명의 URP 값 (무늬 크기)</summary>
        UniversalAdditionalLightData _lightData;

        /// <summary>마지막으로 그린 그늘의 정도</summary>
        float _cloudAmount;

        #region InitClouds - 빈 무늬(다 해가 듦)를 만들어 조명에 붙임. 그늘이 없을 때도 떼지 않음 (붙이고 뗄 때마다 셰이더 갈래가 바뀌어 끊김)
        void InitClouds()
        {
            _cloudMap = new RenderTexture(CloudTexels, CloudTexels, 0, RenderTextureFormat.R8, RenderTextureReadWrite.Linear) { name = "CloudMap", wrapMode = TextureWrapMode.Clamp };
            _lightData = _light.GetUniversalAdditionalLightData();
            _light.cookie = _cloudMap;
            DrawClouds(0f);
        }
        #endregion

        #region ApplyClouds - 그늘이 지는 만큼 무늬를 다시 그림 (없으면 한 번만 지움). 조명을 눈 자리에 두고, 그림이 땅에서 늘 같은 네모를 덮게 크기를 맞춤
        /// <param name="look">하늘과 빛 (조명을 이미 돌려 둠)</param>
        void ApplyClouds(in SkySpec look)
        {
            // 이번에 지는 그늘
            float amount = look.Cloudy * _cloudStrength;
            _light.transform.position = _eye.position;
            _lightData.lightCookieSize = new Vector2(CloudWidth, CloudWidth * look.LampFrom.y);
            if (amount > 0f || _cloudAmount > 0f || !_cloudMap.IsCreated()) DrawClouds(amount);
        }
        #endregion

        #region DrawClouds - 무늬를 그림 (그늘이 없으면 다 해가 드는 흰색)
        /// <param name="amount">그늘이 지는 정도 (0 = 다 해가 듦)</param>
        void DrawClouds(float amount)
        {
            _cloudAmount = amount;
            // 그리던 데
            RenderTexture before = RenderTexture.active;
            Graphics.SetRenderTarget(_cloudMap);
            if (amount > 0f)
            {
                // 그림의 가운데 = 조명이 눈을 지나 땅에 닿는 자리
                Vector3 ray = _light.transform.forward, center = _eye.position + ray * ((CloudGround - _eye.position.y) / ray.y);
                // 그림의 가로와 세로가 땅에서 향하는 쪽, 흘러온 거리
                Vector3 right = _light.transform.right, up = Vector3.ProjectOnPlane(_light.transform.up, Vector3.up).normalized;
                Vector2 drift = CloudFlow * (_cloudSpeed * Time.time);
                _cloudMaterial.SetVector(CloudPlaceId, new Vector4(center.x, center.z, CloudWidth, amount));
                _cloudMaterial.SetVector(CloudAxesId, new Vector4(right.x, right.z, up.x, up.z));
                _cloudMaterial.SetVector(CloudDriftId, new Vector4(drift.x, drift.y, _cloudSize));
                _cloudMaterial.SetPass(0);
                Graphics.DrawProceduralNow(MeshTopology.Triangles, 3);
            }
            else GL.Clear(false, true, Color.white);
            RenderTexture.active = before;
        }
        #endregion
    }
}
