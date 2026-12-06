using System;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    internal static class SpriteNoise
    {
        private const string Png =
            "iVBORw0KGgoAAAANSUhEUgAAABAAAAAQCAYAAAAf8/9hAAAABWZkRUNSJJPjAOWrYpkAAALvSURBVHgB5cRjtCVn2oDh+3mravPY57RtxLYzM0" +
            "kGydi2bdu2EYxi22bbPH2szap6n2/Vj7PWXr06mWimZ773x3Xx+c9+Xt/21rfp5z/7eU388Xd/1O9+57ua+NSnPqWvf+3r9VOf/pS+/rWv1099" +
            "+lP6ox/+SD/y0Y/oy175Mv3IRz+iZnfvbgB29+6mu7sbgMTg0CCDw4PUN9bT0NjAlOlTaGhsACBx9OFHA2C6u7pJ9Pb2snv3bgAGhwYZHB4EYH" +
            "x0nLHRMQASM6bNYPrU6QAkDMCk7u5uACa1NreyaNkiABoaGwC45Y5bANi2YxsApq2jjcSKFSvYuWsnwxPDGGMwscEYw9o1a9m9ezdNbU1MFCfY" +
            "tmUbNrZkUhkS5tGHHyUBkBjoG6Cto43WjlbWPbaOndt3AnDXrXdx9213M3/+fADaWtsYHBzEAHR0dgDQt6ePdY+tY+2jawGYv2Q+AJOmTJtCW2" +
            "sba9etBSBhOjo7WLp8KR2dHSRa21sBmDRl2hSmTJ/CYUcfxpTpUwBobW3l9jtuB8D0Dfbx6COP0tfXx9LFS1mwdAGhDent7SVRGC9QF9SRJUtd" +
            "UEdzWzPzFswjm8lSLBQxHW0dJAAeXf0ofXv66OjsAGDp8qV0d3Wzu3c3u3fvZnfvbvr29PHow4+ydPlSEqajrYOO9g462jroG+ijb08fjz78KA" +
            "CJAw84kO6ubgD2xTy65lH6+vvoG+ijo62Djs4OTjzlRJYuXwrA7t272d27G4BE354+Ojo76NvTR8KUy2U2b93MlO4pbNuxjdjGeOpRGC+QKFVL" +
            "LFq0iE3bN7Fo0SKq1SpBOiBXl6NvTx+mtbkVgMQRhxzB1K6pjE2MAdBQ1wDA7j27Abj/4fsB2LxhMyNDI8ycMxPT2tIKwODQIImxiTEa6hqY2j" +
            "0VgO7ObgB69/SSAGhqaQIgYQAGhwdZt3Edg0ODTO2eCkBiR+8O7n/4fnbv2Q3AAcsPoKmlCYCR4RFGhkb4P6pJKxPXvNu3AAAAAElFTkSuQmCC";

        private static Texture2D texture;

        public static void Bind()
        {
            if (texture == null)
            {
                texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                texture.LoadImage(Convert.FromBase64String(Png));
                texture.filterMode = FilterMode.Bilinear;
                texture.wrapMode = TextureWrapMode.Repeat;
            }
            Shader.SetGlobalTexture("_NoiseTex", texture);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
