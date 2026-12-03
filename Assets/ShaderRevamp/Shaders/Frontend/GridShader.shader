Shader "Ogxd/Grid"
{
   Properties
   {
      _MainColor("Main Color", Color) = (0.5, 1.0, 1.0)
      _SecondaryColor("Secondary Color", Color) = (0.0, 0.0, 0.0)
      _BackgroundColor("Background Color", Color) = (0.0, 0.0, 0.0, 0.0)
      _MaskTexture("Texture", 2D) = "white" {}

      [Header(Grid)]
      _Scale("Scale", Float) = 1.0
      _GraduationScale("Graduation Scale", Float) = 1.0
      _Thickness("Lines Thickness", Range(0.0001, 0.01)) = 0.005
      _SecondaryFadeInSpeed("Secondary Fade In Speed", Range(0.1, 4)) = 0.5
   }
   SubShader
   {
      Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
      LOD 100

      ZWrite On
      Blend SrcAlpha OneMinusSrcAlpha

      Pass
      {
         CGPROGRAM
         #pragma vertex vert
         #pragma fragment frag
         #pragma multi_compile _ UNITY_SINGLE_PASS_STEREO STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
         #include "UnityCG.cginc"

         struct appdata
         {
            float4 vertex : POSITION;
            float2 uv : TEXCOORD0;
            float2 uv1 : TEXCOORD1;
            UNITY_VERTEX_INPUT_INSTANCE_ID
         };

         struct v2f
         {
            float2 uv : TEXCOORD0;
            float2 uv1 : TEXCOORD1;
            float4 vertex : SV_POSITION;
            float logMappedScale : TEXCOORD2;
            float localScale : TEXCOORD3;
            UNITY_VERTEX_OUTPUT_STEREO
         };

         sampler2D _MaskTexture;
         float4 _MaskTexture_ST;

         float _Scale;
         float _GraduationScale;
         float _Thickness;
         float _SecondaryFadeInSpeed;

         fixed4 _MainColor;
         fixed4 _SecondaryColor;
         fixed4 _BackgroundColor;

         v2f vert (appdata v)
         {
            v2f o;
            UNITY_SETUP_INSTANCE_ID(v);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.vertex = UnityObjectToClipPos(v.vertex);

            o.uv = (v.uv - 0.5f) * _GraduationScale;
            o.uv1 = TRANSFORM_TEX(v.uv1, _MaskTexture);
            
            // Pre-calculate expensive operations in vertex shader
            o.logMappedScale = _Scale / pow(10, ceil(log10(_Scale)));
            o.localScale = 1.0 / o.logMappedScale;
            
            return o;
         }

         // Keep exact original applyScale logic
         float applyScale(float base, float scale) {
            return floor(frac((base - 0.5 * _Thickness) * scale) + _Thickness * scale);
         }

         // Cache the remap calculation
         float remap01(float value) {
            return (value - 0.1) * 11.11111 - 0.00001; // Optimized (1/(1-0.1)) = 11.11111
         }

         fixed4 frag (v2f i) : SV_Target
         {
            fixed4 maskCol = tex2D(_MaskTexture, i.uv1);
            
            // Use pre-calculated values from vertex shader
            float fade = pow(1.0 - saturate(remap01(i.logMappedScale)), _SecondaryFadeInSpeed);

            // Keep exact original logic for grid calculation
            float2 pos;
            pos.x = applyScale(i.uv.x, i.localScale);
            pos.y = applyScale(i.uv.y, i.localScale);

            fixed4 col;
            if (pos.x == 1 || pos.y == 1) {
               col = _MainColor;
            } else {
               float localScale10 = 10.0 * i.localScale;
               pos.x = applyScale(i.uv.x, localScale10);
               pos.y = applyScale(i.uv.y, localScale10);

               if (pos.x == 1 || pos.y == 1) {
                  col = _SecondaryColor;
                  col.a *= 1.0 - fade;
               } else {
                  col = _BackgroundColor;
               }
            }

            col.a *= maskCol.a;
            return col;
         }

         ENDCG
      }
   }
}