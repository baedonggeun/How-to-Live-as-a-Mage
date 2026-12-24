using UnityEngine;

namespace Mage
{
    // 셰이더에 넣는 하늘 값 (Sky.hlsl의 전역 값): 하늘(Sky), 거리에 따른 어둠·안개와 젖은 땅과 밝기 곡선·색 보정(SkyScreen, PC_Renderer의 SkyFog·SkyTone), 스스로 빛나는 재질(Glow)이 같이 읽음
    public sealed partial class SkyController
    {
        /// <summary>지평선 하늘색을 나눈 칸 수 (Sky.hlsl의 SKY_HORIZON_STEPS와 같음)</summary>
        const int HorizonSteps = 8;

        /// <summary>전역 셰이더 값: 바깥 하늘이 켜졌는지</summary>
        static readonly int SkyOnId = Shader.PropertyToID("_SkyOn");

        /// <summary>전역 셰이더 값: 빛이 있는 쪽, 공기가 흩뿌리는 빛의 세기</summary>
        static readonly int SkyLightId = Shader.PropertyToID("_SkyLight");

        /// <summary>전역 셰이더 값: 해·달빛, 먼지 배율</summary>
        static readonly int SkyLightColorId = Shader.PropertyToID("_SkyLightColor");

        /// <summary>전역 셰이더 값: 하늘에서 내려오는 빛, 그 밝기</summary>
        static readonly int SkyAmbientId = Shader.PropertyToID("_SkyAmbient");

        /// <summary>전역 셰이더 값: 해가 있는 쪽, 화면 밝기 배율</summary>
        static readonly int SkySunId = Shader.PropertyToID("_SkySun");

        /// <summary>전역 셰이더 값: 밤하늘 빛, 밤의 어둠이 짙어지는 정도</summary>
        static readonly int SkyGlowId = Shader.PropertyToID("_SkyGlow");

        /// <summary>전역 셰이더 값: 비, 안개, 밤, 눈부심</summary>
        static readonly int SkyWeatherId = Shader.PropertyToID("_SkyWeather");

        /// <summary>전역 셰이더 값: 지평선 하늘색</summary>
        static readonly int SkyHorizonId = Shader.PropertyToID("_SkyHorizonColors");

        /// <summary>전역 셰이더 값: 색 보정 (어두운 데의 색과 색의 짙기, 밝은 데의 색과 또렷함)</summary>
        static readonly int SkyGradeLowId = Shader.PropertyToID("_SkyGradeLow"), SkyGradeHighId = Shader.PropertyToID("_SkyGradeHigh");

        /// <summary>전역 셰이더 값: 별 하늘이 돈 정도</summary>
        static readonly int SkySpinId = Shader.PropertyToID("_SkySpin");

        /// <summary>밤에 횃불 없이 보이는 거리 (m, 기획 시작값. 여기서 6%만 보임)</summary>
        [SerializeField, Min(1f)] float _nightSight = 30f;

        /// <summary>색 보정의 세기 (0 = 끔, 1 = 정한 만큼)</summary>
        [SerializeField, Min(0f)] float _gradeStrength = 1f;

        /// <summary>지평선 하늘색 (매 프레임 다시 씀)</summary>
        readonly Vector4[] _horizon = new Vector4[HorizonSteps];

        #region ApplyScreen - 하늘 값을 셰이더에 넣음
        /// <param name="look">하늘과 빛</param>
        void ApplyScreen(in SkySpec look)
        {
            SkyCalculator.Horizon(look, _horizon);
            Shader.SetGlobalFloat(SkyOnId, 1f);
            Shader.SetGlobalVector(SkyLightId, With(look.LightFrom, look.Scatter));
            Shader.SetGlobalVector(SkyLightColorId, With(look.Light, look.Dust));
            Shader.SetGlobalVector(SkyAmbientId, With(look.Sky, look.SkyLevel));
            Shader.SetGlobalVector(SkySunId, With(look.Sun, look.Exposure));
            Shader.SetGlobalVector(SkyGlowId, With(look.Glow, SkyCalculator.NightDensity(_nightSight, look.Night)));
            Shader.SetGlobalVector(SkyWeatherId, new Vector4(look.Rain, look.Fog, look.Night, _glare));
            Shader.SetGlobalVectorArray(SkyHorizonId, _horizon);
            Shader.SetGlobalVector(SkyGradeLowId, Vector4.LerpUnclamped(SkyCalculator.PlainLow, look.GradeLow, _gradeStrength));
            Shader.SetGlobalVector(SkyGradeHighId, Vector4.LerpUnclamped(SkyCalculator.PlainHigh, look.GradeHigh, _gradeStrength));
            Shader.SetGlobalMatrix(SkySpinId, SkyCalculator.Spin(look));
        }
        #endregion

        #region ClearScreen - 화면 마무리를 끔 (전역 값이라 다음 씬에 남지 않게. 땅속에서도 끔)
        static void ClearScreen() => Shader.SetGlobalFloat(SkyOnId, 0f);
        #endregion

        #region With - 방향이나 색에 값 하나를 붙임 (선형 값 그대로 넣으려고 벡터로)
        /// <param name="vector">방향</param>
        /// <param name="w">붙일 값</param>
        static Vector4 With(Vector3 vector, float w) => new(vector.x, vector.y, vector.z, w);

        /// <param name="color">색 (선형)</param>
        /// <param name="w">붙일 값</param>
        static Vector4 With(Color color, float w) => new(color.r, color.g, color.b, w);
        #endregion
    }
}
