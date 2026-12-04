// Head-locked overlay: red "hit" vignette + black fade. Drawn on a quad parented to the XR camera.
Shader "Kawneer/ScreenFX"
{
    Properties
    {
        _VigColor ("Vignette Color", Color) = (1, 0, 0, 1)
        _Vignette ("Vignette Amount", Range(0, 1)) = 0
        _Fade ("Fade To Black", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Overlay+100" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            float4 _VigColor;
            float _Vignette;
            float _Fade;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 d = (i.uv - 0.5) * 2.0;
                float r = length(d);
                // vignette: clear in the middle, strong at the edges of the view
                float edge = smoothstep(0.12, 0.55, r);
                float vig = saturate(edge * _Vignette * 1.6);
                float3 col = _VigColor.rgb;
                float a = vig;
                // fade to black on top
                col = lerp(col, float3(0, 0, 0), _Fade);
                a = saturate(a + _Fade);
                return float4(col, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
