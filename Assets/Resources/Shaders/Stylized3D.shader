// Stylizowane cieniowanie 3D dla projektu 2D (URP Renderer2D).
// Renderer 2D nie przekazuje świateł 3D, dlatego kierunek słońca, kolory
// otoczenia i mgła są ustawiane globalnie przez ArtLibrary.ApplyLighting().
Shader "FlappyBird/Stylized3D"
{
  Properties
  {
    _BaseColor ("Color", Color) = (1, 1, 1, 1)
    _BaseMap ("Texture", 2D) = "white" {}
    _RimStrength ("Rim strength", Range(0, 1)) = 0.3
    _FogAmount ("Fog amount", Range(0, 1)) = 1
    _SeasonAmount ("Season amount", Range(0, 1)) = 1
  }

  SubShader
  {
    Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

    Pass
    {
      Name "Stylized"
      ZWrite On
      ZTest LEqual
      Cull Back

      HLSLPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

      TEXTURE2D(_BaseMap);
      SAMPLER(sampler_BaseMap);

      CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;
        half4 _BaseColor;
        half _RimStrength;
        half _FogAmount;
        half _SeasonAmount;
      CBUFFER_END

      float4 _FB_LightDir;
      half4 _FB_LightColor;
      half4 _FB_SkyColor;
      half4 _FB_GroundColor;
      half4 _FB_FogColor;
      float4 _FB_FogParams; // x = start, y = end
      half4 _FB_FoliageTint; // rgb: mnożnik koloru zieleni (pora roku)
      half4 _FB_Season;      // x = pokrywa śnieżna, y = odbarwienie liści, z = przebarwienie wg jasności

      struct Attributes
      {
        float4 positionOS : POSITION;
        float3 normalOS : NORMAL;
        float2 uv : TEXCOORD0;
      };

      struct Varyings
      {
        float4 positionCS : SV_POSITION;
        float2 uv : TEXCOORD0;
        float3 normalWS : TEXCOORD1;
        float3 positionWS : TEXCOORD2;
      };

      Varyings vert(Attributes input)
      {
        Varyings output;
        output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
        output.positionCS = TransformWorldToHClip(output.positionWS);
        output.normalWS = TransformObjectToWorldNormal(input.normalOS);
        output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
        return output;
      }

      half4 frag(Varyings input) : SV_Target
      {
        half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
        float3 n = normalize(input.normalWS);
        float3 l = normalize(_FB_LightDir.xyz);

        // Pora roku: zieleń (liście, trawa) zmienia barwę, powierzchnie zwrócone w górę pokrywa śnieg.
        half3 baseRgb = albedo.rgb;
        // Maska "zieleni": g wyraźnie ponad r i nie ustępujące b (łapie też zielenie z domieszką turkusu).
        half foliage = saturate((baseRgb.g - baseRgb.r) * 6.0h) * saturate((baseRgb.g - (baseRgb.b * 0.9h)) * 20.0h);
        half baseLum = dot(baseRgb, half3(0.3h, 0.59h, 0.11h));
        // z = przebarwienie: kolor liści powstaje z jasności zieleni (jesień — zero zieleni), inaczej zwykły mnożnik.
        half3 tinted = lerp(baseRgb * _FB_FoliageTint.rgb, baseLum * _FB_FoliageTint.rgb, _FB_Season.z);
        half lum = dot(tinted, half3(0.3h, 0.59h, 0.11h));
        tinted = lerp(tinted, half3(lum, lum, lum), _FB_Season.y);
        half3 seasonal = lerp(baseRgb, tinted, foliage);
        half snow = _FB_Season.x * smoothstep(0.45h, 0.8h, n.y);
        seasonal = lerp(seasonal, half3(0.94h, 0.96h, 1.0h), snow);
        albedo.rgb = lerp(baseRgb, seasonal, _SeasonAmount);

        // Miękki "toon": szybkie przejście światło/cień.
        half ndl = saturate(dot(n, l));
        half diffuse = smoothstep(0.0h, 0.55h, ndl);
        half3 ambient = lerp(_FB_GroundColor.rgb, _FB_SkyColor.rgb, n.y * 0.5h + 0.5h);

        float3 cameraPos = GetCameraPositionWS();
        float3 v = normalize(cameraPos - input.positionWS);
        half rim = pow(1.0h - saturate(dot(n, v)), 3.0h) * _RimStrength;

        half3 color = albedo.rgb * (ambient + _FB_LightColor.rgb * diffuse) + rim * _FB_SkyColor.rgb;

        float dist = distance(cameraPos, input.positionWS);
        half fog = saturate((dist - _FB_FogParams.x) / max(0.001, _FB_FogParams.y - _FB_FogParams.x)) * _FogAmount;
        color = lerp(color, _FB_FogColor.rgb, fog);
        return half4(color, 1.0h);
      }
      ENDHLSL
    }
  }
}
