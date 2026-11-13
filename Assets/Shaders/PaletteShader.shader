// Applied to the RawImage material that displays the pixel render texture.
// Quantizes colors to a limited palette for the 8-bit look.
Shader "Custom/PaletteShader"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Colors ("Palette Colors", Int) = 8
        _GreenTint ("Green Tint Strength", Range(0, 1)) = 0.3
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZTest Always ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            int _Colors;
            float _GreenTint;

            fixed4 frag(v2f_img i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv);

                // Quantize each channel to _Colors steps
                float step = 1.0 / _Colors;
                col.r = floor(col.r / step + 0.5) * step;
                col.g = floor(col.g / step + 0.5) * step;
                col.b = floor(col.b / step + 0.5) * step;

                // Slight green tint for pixel world feel
                col.g = saturate(col.g + _GreenTint * 0.15);

                return col;
            }
            ENDCG
        }
    }
}
