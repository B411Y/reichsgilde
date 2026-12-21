// Free Fireflies VFX · ATMOLUX Lite — gennai (MIT)
// https://github.com/kai777123/godot-4-free-fireflies-vfx
// MIT License
// Copyright (c) 2026 gennai
// Reichsgilde, Godot 4.7: Funktionen aus noise, common, motes und box eingebettet, TIME und INSTANCE_ID, gedämpftes Gold.
/* MIT
Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
*/
shader_type spatial;
render_mode blend_premul_alpha, cull_disabled, unshaded, depth_draw_never, shadows_disabled, fog_disabled;

float ax_hash11(float p) {
	p = fract(p * 0.1031);
	p *= p + 33.33;
	return fract(p * (p + p));
}

vec3 ax_hash33(vec3 p) {
	p = fract(p * vec3(0.1031, 0.1030, 0.0973));
	p += dot(p, p.yxz + 33.33);
	return fract((p.xxy + p.yxx) * p.zyx);
}

vec3 ax_wander(float t, float seed) {
	vec3 ph = ax_hash33(vec3(seed, seed * 1.7 + 3.1, seed * 0.3 + 7.7)) * TAU;
	vec3 fr = vec3(0.37, 0.53, 0.29) + ax_hash33(vec3(seed * 2.1, seed, seed * 0.9)) * 0.4;
	return vec3(sin(t * fr.x + ph.x) + 0.5 * sin(t * fr.y * 1.9 + ph.y),
		sin(t * fr.y + ph.y) + 0.5 * sin(t * fr.z * 2.3 + ph.z),
		sin(t * fr.z + ph.z) + 0.5 * sin(t * fr.x * 1.7 + ph.x)) / 1.5;
}

vec3 ax_billboard(vec3 centre, vec2 corner, vec2 size, vec3 right, vec3 up) {
	return centre + right * (corner.x * size.x) + up * (corner.y * size.y);
}

vec3 ax_mote_hash(float i, float seed) {
	return ax_hash33(vec3(i * 0.37 + 1.1 + seed * 0.013, i * 0.91 + 2.3, i * 1.73 + 3.7 + seed * 0.007));
}

vec3 ax_mote_pos(float i, float t, vec3 drift, float wander, float seed) {
	vec3 h = ax_mote_hash(i, seed);
	vec3 p = h - 0.5 + ax_wander(t * (0.6 + 0.8 * h.z), i + seed) * wander + drift * t;
	return fract(p + 0.5) - 0.5;
}

float ax_mote_phase(float i, float seed) {
	return ax_hash11(i * 7.31 + seed * 0.011 + 0.5);
}

float ax_mote_blink(float phase, float t, float period, float duty) {
	float x = fract(t / max(period, 0.1) + phase);
	float d = clamp(duty, 0.02, 0.9);
	if (x > d) {
		return 0.0;
	}
	float u = x / d;
	return u < 0.3 ? smoothstep(0.0, 0.3, u) : 1.0 - smoothstep(0.3, 1.0, u);
}

float ax_box_edge(vec3 p) {
	vec3 f = clamp((0.5 - abs(p)) / max(0.23 * 0.5, 0.001), 0.0, 1.0);
	return f.x * f.y * f.z;
}

// Größe, Blinkdauer und Flugbewegung im Wiesenstück.
uniform float ff_size = 0.12;
uniform float ff_period = 3.0;
uniform float ff_duty = 0.42;
uniform float ff_intensity = 1.0;
uniform float ff_speed = 1.0;
uniform float ff_wander = 0.065;

uniform bool staub = false;
uniform vec3 sonnenweg = vec3(0,-1,-1);
uniform float staerke = 1.0;
varying vec2 ecke;
varying float v_bright;

void vertex() {
	float i = float(INSTANCE_ID);
	vec3 mitte = MODEL_MATRIX[3].xyz;
    float seed = 71.0 + dot(mitte.xz, vec2(0.31,0.57));
    // Eine Fläche des Sculta-Trägers zeigt zur Kamera. Die übrigen Dreiecke fallen auf den Mittelpunkt.
    ecke = NORMAL.z > 0.9 ? VERTEX.xy : vec2(0.0);
	vec3 cam = INV_VIEW_MATRIX[3].xyz;
	vec3 right = INV_VIEW_MATRIX[0].xyz;
	vec3 up = INV_VIEW_MATRIX[1].xyz;
	float t = TIME * ff_speed;
	vec3 h = ax_mote_hash(i, seed);
	vec3 drift = vec3(0.002, 0.0, -0.003);

	vec3 p = ax_mote_pos(i, t, drift, ff_wander, seed);
	p += ax_wander(t * 5.5 + 7.0, i * 1.37 + seed * 0.003) * ff_wander * 0.3;
	p = fract(p + 0.5) - 0.5;
	vec3 world = mitte + p * vec3(12.5, 1.65, 9.0) + vec3(0.0, 1.12, 0.0);
    if (staub) {
        float lauf = p.z + 0.5;
        world = mitte + sonnenweg * (0.08 + lauf * 1.85) + MODEL_MATRIX[0].xyz * (p.x * 0.74) + vec3(0,p.y * 0.9,0);
    }

	float period = ff_period * (0.7 + 0.6 * h.y);
	float blink = ax_mote_blink(ax_mote_phase(i, seed), TIME, period, ff_duty);
	v_bright = (staub ? 0.62 + 0.30 * sin(t + i) : blink) * ax_box_edge(p) * staerke;
	float dist = length(world - cam);
	v_bright *= smoothstep(0.15, 0.5, dist);
	float s = (0.8 + 0.4 * h.z) * (staub ? 0.035 : ff_size) + min(dist,55.0) * (staub ? 0.0 : 0.003);
	vec3 corner = ax_billboard(world, ecke, vec2(s), right, up);

	VERTEX = (inverse(MODEL_MATRIX) * vec4(corner, 1.0)).xyz;
}

void fragment() {
	float r = length(ecke) * 2.0;

	float core = exp(-r * r * 14.0);
	float halo = pow(clamp(1.0 - r, 0.0, 1.0), 2.2) * 0.45;

	float m = sqrt(max(v_bright, 0.0));
	float s = min((core * 1.5 + halo) * ff_intensity * m, 1.0) * m;
	vec3 col = mix(vec3(1.15, 0.65, 0.18), vec3(1.8, 1.35, 0.56), core) * s;
	ALBEDO = staub ? vec3(1.0,0.88,0.61) * s : col;
	ALPHA = s;
}
