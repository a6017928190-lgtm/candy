Shader "Squishy/SoftSky"
{
    Properties {
        _Horizon ("Horizon", Color) = (0.73,0.85,0.94,1)
        _Zenith ("Zenith", Color) = (0.33,0.58,0.84,1)
        _Below ("Below", Color) = (0.63,0.75,0.86,1)
    }
    SubShader {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Horizon,_Zenith,_Below;
            struct appdata {float4 vertex:POSITION;};
            struct v2f {float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
            v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.dir=v.vertex.xyz;return o;}
            fixed4 frag(v2f i):SV_Target {
                float y=normalize(i.dir).y;
                float3 c=lerp(_Horizon.rgb,_Zenith.rgb,smoothstep(0.0,0.85,y));
                c=lerp(c,_Below.rgb,smoothstep(0.0,0.85,-y));
                return fixed4(c,1);
            }
            ENDCG
        }
    }
    Fallback Off
}
