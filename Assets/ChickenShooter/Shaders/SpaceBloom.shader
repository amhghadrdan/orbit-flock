Shader "Hidden/OrbitFlock/SpaceBloom"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _BloomTex ("Bloom Texture", 2D) = "black" {}
        _Threshold ("Threshold", Float) = 0.72
        _SoftKnee ("Soft Knee", Float) = 0.28
        _Intensity ("Intensity", Float) = 1.15
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    sampler2D _BloomTex;
    float _Threshold;
    float _SoftKnee;
    float _Intensity;

    struct appdata
    {
        float4 vertex : POSITION;
        float2 uv : TEXCOORD0;
    };

    struct v2f
    {
        float4 pos : SV_POSITION;
        float2 uv : TEXCOORD0;
    };

    v2f vert(appdata v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.uv = v.uv;
        return o;
    }

    half4 fragPrefilter(v2f i) : SV_Target
    {
        half4 col = tex2D(_MainTex, i.uv);
        half lum = max(col.r, max(col.g, col.b));
        half knee = _Threshold * _SoftKnee + 1e-5h;
        half soft = clamp(lum - _Threshold + knee, 0.0h, 2.0h * knee);
        soft = (soft * soft) / (4.0h * knee + 1e-5h);
        half contribution = max(soft, lum - _Threshold) / max(lum, 1e-4h);
        return half4(col.rgb * contribution, 1.0h);
    }

    half4 fragDownsample(v2f i) : SV_Target
    {
        float2 d = _MainTex_TexelSize.xy;
        half3 sum = tex2D(_MainTex, i.uv + float2(-d.x, -d.y)).rgb;
        sum += tex2D(_MainTex, i.uv + float2( d.x, -d.y)).rgb;
        sum += tex2D(_MainTex, i.uv + float2(-d.x,  d.y)).rgb;
        sum += tex2D(_MainTex, i.uv + float2( d.x,  d.y)).rgb;
        return half4(sum * 0.25h, 1.0h);
    }

    half4 fragUpsample(v2f i) : SV_Target
    {
        float2 d = _MainTex_TexelSize.xy * 1.25;
        half3 sum = tex2D(_MainTex, i.uv + float2(-d.x, -d.y)).rgb;
        sum += tex2D(_MainTex, i.uv + float2( d.x, -d.y)).rgb;
        sum += tex2D(_MainTex, i.uv + float2(-d.x,  d.y)).rgb;
        sum += tex2D(_MainTex, i.uv + float2( d.x,  d.y)).rgb;
        sum += tex2D(_MainTex, i.uv + float2(-d.x * 1.8, 0)).rgb * 0.5h;
        sum += tex2D(_MainTex, i.uv + float2( d.x * 1.8, 0)).rgb * 0.5h;
        sum += tex2D(_MainTex, i.uv + float2(0, -d.y * 1.8)).rgb * 0.5h;
        sum += tex2D(_MainTex, i.uv + float2(0,  d.y * 1.8)).rgb * 0.5h;
        return half4(sum / 6.0h, 1.0h);
    }

    half4 fragComposite(v2f i) : SV_Target
    {
        half4 baseCol = tex2D(_MainTex, i.uv);
        half3 bloom = tex2D(_BloomTex, i.uv).rgb;
        return half4(baseCol.rgb + bloom * _Intensity, baseCol.a);
    }
    ENDCG

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragPrefilter
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragDownsample
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragUpsample
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragComposite
            ENDCG
        }
    }
}
