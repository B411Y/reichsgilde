// Moving gradient noise fog — alghost / Inigo Quilez (MIT)
// https://godotshaders.com/shader/moving-gradient-noise-fog-mist-for-godot-4/
// The shader code and all code snippets in this post are under MIT license and can be used freely. Images and videos, and assets depicted in those, do not fall under this license.
// alghost (2023), an die Geländeschichten der Stadtansicht angepasst.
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
// Gradientenrauschen, Copyright © 2013 Inigo Quilez (MIT).
vec3 gradient(vec3 p) {
	p = vec3(dot(p,vec3(127.1,311.7, 74.7)),
			 dot(p,vec3(269.5,183.3,246.1)),
			 dot(p,vec3(113.5,271.9,124.6)));

	return -1.0 + 2.0 * fract(sin(p) * 43758.5453123);
}

float rauschen(vec3 p) {
	vec3 i = floor(p);
	vec3 f = fract(p);

	vec3 u = f*f*(3.0-2.0*f);

    return mix( mix( mix( dot( gradient( i + vec3(0.0,0.0,0.0) ), f - vec3(0.0,0.0,0.0) ),
                          dot( gradient( i + vec3(1.0,0.0,0.0) ), f - vec3(1.0,0.0,0.0) ), u.x),
                     mix( dot( gradient( i + vec3(0.0,1.0,0.0) ), f - vec3(0.0,1.0,0.0) ),
                          dot( gradient( i + vec3(1.0,1.0,0.0) ), f - vec3(1.0,1.0,0.0) ), u.x), u.y),
                mix( mix( dot( gradient( i + vec3(0.0,0.0,1.0) ), f - vec3(0.0,0.0,1.0) ),
                          dot( gradient( i + vec3(1.0,0.0,1.0) ), f - vec3(1.0,0.0,1.0) ), u.x),
                     mix( dot( gradient( i + vec3(0.0,1.0,1.0) ), f - vec3(0.0,1.0,1.0) ),
                          dot( gradient( i + vec3(1.0,1.0,1.0) ), f - vec3(1.0,1.0,1.0) ), u.x), u.y), u.z );
}


uniform float daemmerung = 0.0;

uniform bool feine_schwaden = false;

// Wind und Faltung kommen vom Bodennebel. Gedrehte, gleichmäßig skalierte
// Rauschfelder lösen die Streifen auf. Die weiche Flanke bleibt durchscheinend.
float schwaden(vec2 ort, float schicht, float zeit) {
    vec2 p = ort * 0.083;
    mat2 drehen = mat2(vec2(0.6, 0.8), vec2(-0.8, 0.6));
    float h = 0.41 + schicht * 0.37;
    float grob = rauschen(vec3(p, h + zeit * 0.014));
    float mittel = rauschen(vec3(drehen * p * 2.13 + 5.7, h - zeit * 0.023));
    float n = grob * 0.64 + mittel * 0.36;
    if (feine_schwaden) {
        n += 0.12 * rauschen(vec3(drehen * drehen * p * 4.31, h + zeit * 0.038));
    }
    float schleier = smoothstep(-0.24, 0.42, n);
    return schleier * (0.65 + 0.35 * schleier);
}
