// Fake 3D Interior Projection — Lord0Sanz / [PROJEKTSANSSTUDIOS] / AndreaTerenz (MIT)
// https://godotshaders.com/shader/fake-3d-interior-projection-shader-fixed-tuned/
// The shader code and all code snippets in this post are under MIT license and can be used freely. Images and videos, and assets depicted in those, do not fall under this license.
// Reichsgilde, Godot 4.7: Strahl ab Fensterebene, Putz und Dielen aus dem Bestand, warmes Licht ohne Raumatlas. Vergleich nur in den Scheiben. Fensterkoordinaten der Neubau-Scheiben. Direkter Zugriff auf Texturarrays.
// Urheber und Lizenztext folgen.
// Copyright (c) 2026 [PROJEKTSANSSTUDIOS]
// Vorlage: AndreaTerenz, https://godotshaders.com/shader/interior-mapping-shader/ (MIT)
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

uniform int s3_stufe = 0;
uniform sampler2DArray s3_atlas : source_color, repeat_enable, filter_linear_mipmap;
instance uniform int s3_volk = 0;
varying flat int s3_raum;
varying flat int s3_stil;

// Station 5. Auch bei orthografischer Kamera dem tatsächlichen Sichtstrahl folgen.
vec3 s3_innen(vec2 fenster, vec3 strahl, int raum, int stil) {
    vec3 punkt = vec3(fenster, 0.0);
    vec3 halbe = vec3(1.38, 1.24, 2.4);
    if (raum == 1) halbe = vec3(1.18, 1.18, 1.85);
    if (raum == 3) halbe = vec3(1.90, 1.62, 3.25);
    vec3 weg = (halbe - sign(strahl) * punkt) / max(abs(strahl), vec3(0.00001));
    float t = min(min(weg.x, weg.y), weg.z);
    vec3 treffer = punkt + strahl * t;
    bool boden = weg.y <= t;
    bool seite = weg.x <= t;
    vec2 uv = boden ? treffer.xz : vec2(seite ? treffer.z : treffer.x, -treffer.y);
    vec3 holz = texture(s3_atlas, vec3(uv * 0.62, 5.0)).rgb;
    vec3 putz = vec3(0.53, 0.42, 0.31);
    if (s3_stufe == 2) putz = texture(s3_atlas, vec3(uv * 0.5, 2.0)).rgb;
    vec3 ton = vec3(1.14, 0.81, 0.55);
    if (stil == 1) ton = vec3(0.76, 0.85, 0.96);
    if (stil == 2) ton = vec3(0.81, 1.15, 0.83);
    if (stil == 3) ton = vec3(1.24, 1.04, 0.58);
    if (stil == 4) ton = vec3(0.75, 0.91, 0.53);
    if (stil == 5) ton = vec3(1.10, 0.62, 0.48);
    float tiefe = -treffer.z;
    vec3 flaeche = boden || treffer.y < -0.65 ? holz : putz;
    float streifen = step(0.86, fract(uv.x * (1.1 + float(stil) * 0.14)));
    if (raum == 0) { // Wohnstube mit Holzbohlen und gekalkten Gefachen
        flaeche = mix(flaeche, holz * 0.38, streifen);
    } else if (raum == 1) { // Schlafzimmer mit blauem Wandbehang und Läufer
        float saum = smoothstep(0.52, 0.60, abs(uv.x));
        flaeche = mix(vec3(0.12,0.24,0.43) * (1.0 - streifen * 0.45), flaeche, saum);
    } else if (raum == 2) { // Bibliothek mit dunkler Täfelung und Gesims
        flaeche = holz * mix(vec3(0.36,0.27,0.19),vec3(1.12,0.83,0.48),step(0.8,fract(uv.y * 2.3)));
    } else { // Festsaal mit rotem Stoff, Goldborte und Steinboden
        float borte = 1.0 - smoothstep(0.04,0.085,abs(abs(uv.x) - 0.63));
        flaeche = mix(abs(uv.x) < 0.63 ? vec3(0.55,0.078,0.038) : putz, vec3(1.0,0.67,0.20), borte);
    }
    float schein = 1.3 / (0.9 + dot(treffer - vec3(-0.65,0,-2.35),treffer - vec3(-0.65,0,-2.35)));
    return max(vec3(0.025), flaeche) * ton * (0.52 + schein) * (seite ? 0.7 : 1.0) * (1.0 - 0.11 * tiefe);
}
