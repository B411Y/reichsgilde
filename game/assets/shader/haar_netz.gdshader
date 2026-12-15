// F08. Eine Lage feiner Fäden über dem Haar, unabhängig von Strähnendichte und Lichtreflexen.
shader_type spatial;
render_mode cull_back, depth_draw_never, blend_mix;
varying vec3 ort;

void vertex() {
    ort = VERTEX;
}

void fragment() {
    // Entzerrte Rauten. Die Pixelbreite glättet auch schräge und fast waagerechte Fäden.
    vec2 g = 6.5 * vec2(UV.x + UV.y, UV.x - UV.y);
    vec2 d = abs(fract(g + 0.5) - 0.5);
    vec2 aa = clamp(0.52 * fwidth(g), vec2(0.002), vec2(0.49));
    vec2 f = (1.0 - smoothstep(vec2(0.025) - aa, vec2(0.025) + aa, d))
        * min(vec2(1.0), vec2(0.075) / aa);
    float t = length(UV);
    float y = UV.y / max(t, 0.001);
    float rand = 1.37 - 0.09 * max(y, 0.0) - 0.31 * max(-y, 0.0) - t;
    float saum = 1.0 - smoothstep(0.011, 0.016 + fwidth(t), abs(rand - 0.023));
    float hinten = smoothstep(0.046, 0.065, -ort.z);
    float loch = length((ort.xy - vec2(0.0, 0.011)) / vec2(0.043, 0.041));
    float frei = mix(1.0, smoothstep(0.94, 1.03, loch), hinten);
    ALBEDO = vec3(0.46, 0.323, 0.153);
    ROUGHNESS = 0.71;
    SPECULAR = 0.17;
    ALPHA = frei * max(max(f.x, f.y), 0.85 * saum) * 0.83;
}
