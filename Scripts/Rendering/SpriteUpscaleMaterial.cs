using Godot;

namespace BabyMonkey;

public static class SpriteUpscaleMaterial
{
    private const string ShaderCode = @"
shader_type canvas_item;

uniform float sharpness : hint_range(0.0, 1.0) = 0.55;
varying vec4 v_modulate;

void vertex() {
    v_modulate = COLOR;
}

vec4 sample_premul(sampler2D tex, vec2 uv, vec2 min_uv, vec2 max_uv) {
    vec4 c = texture(tex, clamp(uv, min_uv, max_uv));
    return vec4(c.rgb * c.a, c.a);
}

float catmull_rom(float x) {
    float ax = abs(x);
    if (ax < 1.0) {
        return (1.5 * ax - 2.5) * ax * ax + 1.0;
    } else if (ax < 2.0) {
        return ((-0.5 * ax + 2.5) * ax - 4.0) * ax + 2.0;
    }
    return 0.0;
}

void fragment() {
    if (TEXTURE_PIXEL_SIZE.x > 0.25 || TEXTURE_PIXEL_SIZE.y > 0.25) {
        COLOR = COLOR;
    } else {
        vec2 tex_size = 1.0 / TEXTURE_PIXEL_SIZE;
        vec2 min_uv = TEXTURE_PIXEL_SIZE * 0.5;
        vec2 max_uv = vec2(1.0) - min_uv;

        vec2 texel_pos = UV * tex_size - 0.5;
        vec2 base_texel = floor(texel_pos);
        vec2 f = texel_pos - base_texel;

        vec4 sum = vec4(0.0);
        float w_sum = 0.0;
        vec4 min_local = vec4(1.0);
        vec4 max_local = vec4(0.0);

        for (int j = -1; j <= 2; j++) {
            float wy = catmull_rom(float(j) - f.y);
            for (int i = -1; i <= 2; i++) {
                float wx = catmull_rom(float(i) - f.x);
                float w = wx * wy;
                vec2 sample_uv = (base_texel + vec2(float(i), float(j)) + 0.5) * TEXTURE_PIXEL_SIZE;
                vec4 s = sample_premul(TEXTURE, sample_uv, min_uv, max_uv);
                sum += s * w;
                w_sum += w;
                if (i >= 0 && i <= 1 && j >= 0 && j <= 1) {
                    min_local = min(min_local, s);
                    max_local = max(max_local, s);
                }
            }
        }

        vec4 bicubic = w_sum > 0.0001 ? (sum / w_sum) : sample_premul(TEXTURE, UV, min_uv, max_uv);
        bicubic = clamp(bicubic, min_local, max_local);

        vec4 n = sample_premul(TEXTURE, UV + vec2(0.0, -TEXTURE_PIXEL_SIZE.y), min_uv, max_uv);
        vec4 s_tap = sample_premul(TEXTURE, UV + vec2(0.0, TEXTURE_PIXEL_SIZE.y), min_uv, max_uv);
        vec4 e = sample_premul(TEXTURE, UV + vec2(TEXTURE_PIXEL_SIZE.x, 0.0), min_uv, max_uv);
        vec4 w_tap = sample_premul(TEXTURE, UV + vec2(-TEXTURE_PIXEL_SIZE.x, 0.0), min_uv, max_uv);

        vec4 avg_cross = (n + s_tap + e + w_tap) * 0.25;
        vec4 sharpened = bicubic + (bicubic - avg_cross) * sharpness;
        vec4 min_cross = min(bicubic, min(min(n, s_tap), min(e, w_tap)));
        vec4 max_cross = max(bicubic, max(max(n, s_tap), max(e, w_tap)));
        sharpened = clamp(sharpened, min_cross, max_cross);

        float out_a = clamp(sharpened.a, 0.0, 1.0);
        vec3 out_rgb = out_a > 0.001 ? clamp(sharpened.rgb / out_a, 0.0, 1.0) : vec3(0.0);
        COLOR = vec4(out_rgb, out_a) * v_modulate;
    }
}
";

    public static ShaderMaterial Create(float sharpness = 0.55f)
    {
        Shader shader = new Shader
        {
            Code = ShaderCode
        };
        ShaderMaterial material = new ShaderMaterial
        {
            Shader = shader
        };
        material.SetShaderParameter("sharpness", sharpness);
        return material;
    }
}
