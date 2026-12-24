using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Mage
{
    // 무대의 것을 눈 화면에 끼워 그리는 단계 (URP 렌더 그래프). 손이 원래 그려지던 차례에 그대로 그려서 겉모습이 안 바뀜
    public sealed partial class HandsStageController
    {
        /// <summary>무엇을 그리는 단계인지</summary>
        enum Kind
        {
            /// <summary>손과 판의 깊이·면 방향 (주변 그늘·안개·물이 손을 눈앞의 것으로 앎)</summary>
            Depth,

            /// <summary>손과 판</summary>
            Solid,

            /// <summary>코덱스의 그림·글자와 지팡이 보석</summary>
            Page,
        }

        /// <summary>그리기 단계 하나</summary>
        sealed class Pass : ScriptableRenderPass
        {
            /// <summary>재질에서 고르는 갈래: 깊이·면 방향, 빛 받은 색, 빛을 안 받는 것 (UI)</summary>
            static readonly ShaderTagId DepthTag = new("DepthNormals"), LitTag = new("UniversalForward"), PlainTag = new("SRPDefaultUnlit");

            /// <summary>셰이더 값: 보는 눈의 자리</summary>
            static readonly int EyeId = Shader.PropertyToID("_WorldSpaceCameraPos");

            /// <summary>그릴 때 넘겨받는 값</summary>
            sealed class Data
            {
                /// <summary>그릴 것들</summary>
                public RendererListHandle List;

                /// <summary>그려 넣을 화면</summary>
                public TextureHandle Screen;

                /// <summary>무대 → 눈, 섬 → 눈, 눈 → 화면</summary>
                public Matrix4x4 Stage, Island, Lens;

                /// <summary>무대의 눈 자리, 섬의 눈 자리</summary>
                public Vector3 StageEye, IslandEye;
            }

            /// <summary>무엇을 그리는지</summary>
            readonly Kind _kind;

            /// <summary>무대의 렌즈</summary>
            readonly Camera _lens;

            /// <summary>손과 판의 재질에 대신 넣는 셰이더 (첫째 갈래 = 빛 받은 색, 둘째 = 깊이·면 방향)</summary>
            readonly Shader _shader;

            /// <summary>이 화면에서 무대에 보이는 것 (그리기 직전에 넣음)</summary>
            public CullingResults Seen { private get; set; }

            #region Pass - 그리는 차례를 정함: 깊이는 섬의 깊이 바로 다음, 손과 판은 섬보다 먼저 (가려지는 땅을 안 칠함), 책 그림은 섬의 비치는 것 다음
            /// <param name="kind">무엇을 그리는지</param>
            /// <param name="lens">무대의 렌즈</param>
            /// <param name="shader">손과 판의 재질에 대신 넣는 셰이더</param>
            public Pass(Kind kind, Camera lens, Shader shader)
            {
                _kind = kind;
                _lens = lens;
                _shader = shader;
                renderPassEvent = kind switch
                {
                    Kind.Depth => RenderPassEvent.AfterRenderingPrePasses,
                    Kind.Solid => RenderPassEvent.BeforeRenderingOpaques,
                    _ => RenderPassEvent.AfterRenderingTransparents,
                };
                profilingSampler = new ProfilingSampler("Hands" + kind);
            }
            #endregion

            #region RecordRenderGraph - 그릴 것과 그려 넣을 화면을 정함 (URP가 화면마다 부름)
            /// <param name="graph">URP의 그리기 차례표</param>
            /// <param name="frame">이 화면의 URP 값</param>
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                // 화면의 그림들
                var screen = frame.Get<UniversalResourceData>();
                // 그려 넣을 색(깊이 단계에서는 면 방향)과 깊이. 깊이를 미리 안 그리는 설정이면 깊이 단계는 할 일이 없음
                TextureHandle color = _kind == Kind.Depth ? screen.cameraNormalsTexture : screen.activeColorTexture;
                TextureHandle depth = _kind == Kind.Depth ? screen.cameraDepthTexture : screen.activeDepthTexture;
                if (!color.IsValid() || !depth.IsValid()) return;
                using IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass(passName, out Data data, profilingSampler);
                // 책 그림인지 (비치는 것이라 먼 것부터 그리고, 저마다의 재질을 씀)
                bool page = _kind == Kind.Page;
                var how = new DrawingSettings(_kind == Kind.Depth ? DepthTag : LitTag, new SortingSettings(_lens) { criteria = page ? SortingCriteria.CommonTransparent : SortingCriteria.CommonOpaque })
                {
                    perObjectData = frame.Get<UniversalRenderingData>().perObjectData,
                };
                if (page) how.SetShaderPassName(1, PlainTag);
                else
                {
                    how.overrideShader = _shader;
                    how.overrideShaderPassIndex = _kind == Kind.Depth ? 1 : 0;
                }
                data.List = graph.CreateRendererList(new RendererListParams(Seen, how, new FilteringSettings(page ? RenderQueueRange.transparent : RenderQueueRange.opaque)));
                builder.UseRendererList(data.List);
                builder.SetRenderAttachment(color, 0);
                builder.SetRenderAttachmentDepth(depth, AccessFlags.ReadWrite);
                if (!page)
                {
                    // 그림자·주변 그늘·구름 그늘을 읽음
                    if (_kind == Kind.Solid) builder.UseAllGlobalTextures(true);
                    builder.SetRenderFunc(static (Data data, RasterGraphContext context) => context.cmd.DrawRendererList(data.List));
                    return;
                }
                // 눈의 URP 값
                var eye = frame.Get<UniversalCameraData>();
                data.Screen = color;
                data.Stage = _lens.worldToCameraMatrix;
                data.Island = eye.GetViewMatrix();
                data.Lens = eye.GetProjectionMatrix();
                data.StageEye = _lens.transform.position;
                data.IslandEye = eye.worldSpaceCameraPos;
                builder.AllowGlobalStateModification(true);
                builder.SetRenderFunc(static (Data data, RasterGraphContext context) =>
                {
                    // 그래픽카드에 맞춘 눈 → 화면
                    Matrix4x4 lens = GL.GetGPUProjectionMatrix(data.Lens, context.GetTextureUVOrigin(data.Screen) == TextureUVOrigin.BottomLeft);
                    // UI와 글자는 셰이더를 안 바꾸고, 눈이 무대에 있는 것처럼 하고 그림
                    RenderingUtils.SetViewAndProjectionMatrices(context.cmd, data.Stage, lens, false);
                    context.cmd.SetGlobalVector(EyeId, data.StageEye);
                    context.cmd.DrawRendererList(data.List);
                    // 뒤에 그리는 것을 위해 되돌림
                    RenderingUtils.SetViewAndProjectionMatrices(context.cmd, data.Island, lens, false);
                    context.cmd.SetGlobalVector(EyeId, data.IslandEye);
                });
            }
            #endregion
        }
    }
}
