// GlowUp, verre liquide : jusqu'a huit plaques dans une seule surface. Quand elles se touchent elles se fondent, comme deux gouttes. Meme verre que verre.hlsl. compiler-verre.ps1 refait Nuanceur.cs.
sampler2D image : register(s0);    // en haut, l'ecran derriere ; dessous, le meme, flou et reduit
float4 taille : register(c0);      // largeur, hauteur nette, hauteur totale, reduction du flou
float4 lieu : register(c1);        // decalage du flou, opacite, force de la courbure
float4 reglage : register(c2);     // saturation, clarte maximale, fusion, ombre
float4 doigt : register(c3);       // lueur sous la souris : x, y, force, rayon
float4 cxa : register(c4); float4 cxb : register(c5); float4 cya : register(c6); float4 cyb : register(c7);     // milieux
float4 hxa : register(c8); float4 hxb : register(c9); float4 hya : register(c10); float4 hyb : register(c11);   // demi-tailles
float4 ra : register(c12); float4 rb : register(c13); float4 ba : register(c14); float4 bb : register(c15);     // arrondis, biseaux
float4 ta : register(c16); float4 tb : register(c17);                                                           // teintes

float4 quatre(float2 p, float4 cx, float4 cy, float4 hx, float4 hy, float4 r, out float4 nx, out float4 ny)
{
    float4 ax = p.x - cx, ay = p.y - cy, qx = abs(ax) - hx + r, qy = abs(ay) - hy + r, mx = max(qx, 0), my = max(qy, 0), l = sqrt(mx * mx + my * my + 1e-6), i = 1 / l, coin = saturate(l * 1000 - 2), droit = qx > qy ? 1 : 0;
    nx = lerp(droit, mx * i, coin) * (ax < 0 ? -1 : 1); ny = lerp(1 - droit, my * i, coin) * (ay < 0 ? -1 : 1);
    return l + min(max(qx, qy), 0) - r;
}
float3 net(float2 p) { return tex2D(image, clamp(p, .5, taille.xy - 1) / taille.xz).rgb; }
float3 flou(float2 p) { p = (p + lieu.xy) / taille.w; p.y = clamp(p.y + taille.y, taille.y + 1, taille.z - .5); p.x = clamp(p.x, .5, taille.x - .5); return tex2D(image, p / taille.xz).rgb; }

float4 main(float2 uv : TEXCOORD) : COLOR
{
    float2 p = uv * taille.xz; float4 nxa, nya, nxb, nyb, da = quatre(p, cxa, cya, hxa, hya, ra, nxa, nya), db = quatre(p, cxb, cyb, hxb, hyb, rb, nxb, nyb);
    // la fusion : une moyenne qui penche vers la plaque la plus proche ; entre deux plaques voisines elle deborde et les relie
    float4 m4 = min(da, db); float m = min(min(m4.x, m4.y), min(m4.z, m4.w)); float4 wa = exp((m - da) / reglage.z), wb = exp((m - db) / reglage.z); float so = dot(wa + wb, 1); wa /= so; wb /= so;
    float d = -(m - reglage.z * log(so)), dist = -d, plein = saturate(d + .5); float2 n = float2(dot(wa, nxa) + dot(wb, nxb), dot(wa, nya) + dot(wb, nyb)); n /= max(length(n), .001);
    float biseau = dot(wa, ba) + dot(wb, bb), teinte = dot(wa, ta) + dot(wb, tb), bas = saturate(dot(wa, .5 + (p.y - cya) / (2 * hya)) + dot(wb, .5 + (p.y - cyb) / (2 * hyb)));
    float e = saturate(1 - ((dist - 4 * n.y) / 12 + .35) / 1.35), noir = e * e * (3 - 2 * e) * reglage.w + (dist > 0 ? .16 * saturate((1.4 - dist) / 1.4) : 0);
    // le bord bombe, indice 1,5
    float x = clamp(d / biseau, .002, 1), r = 1 - x, c = 1 - r * r * r * r, haut = pow(c, .25), pente = r * r * r * haut / c * .9, s = pente / sqrt(1 + pente * pente) / 1.5, tg = s / sqrt(1 - s * s), dev = d < biseau ? (pente - tg) / (1 + pente * tg) * (.9 * haut + .9) * biseau * lieu.w : 0;
    float t = saturate(1 - d / biseau), t3 = t * t * t; float2 q = p - n * dev, ecart = n * dev * .05;
    float3 v = flou(q), w = float3(net(q + ecart).r, net(q).g, net(q - ecart).b); v = lerp(v, w, saturate(t * t * 1.5));
    float g = dot(v, float3(.299, .587, .114)), reste = 1 - .88 * teinte, gt = g * (1 - teinte) + (g * .22 + .055) * teinte, frein = gt > reglage.y ? (reglage.y + (gt - reglage.y) * .3) / gt : 1;
    v = max(0, v * reglage.x * reste + g * ((1 - reglage.x) * reste + .10 * teinte) + .055 * teinte + .0196) * frein * (1 + t3 * .30);
    float cote = n.x * .4889 - n.y * .8724, lum = cote * cote * (cote < 0 ? .72 : 1), filet = saturate(1 - abs(d - .85) / .95); float2 u = (p - doigt.xy) / max(1, doigt.w);
    float blanc = min(.93, filet * (.13 + .74 * lum) + t3 * (.05 + .17 * lum) + .05 * (1 - bas) + doigt.z * exp(-dot(u, u) * 2.2) * (.26 + .6 * t * t));
    v = saturate(v + (1 - v) * blanc + (frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453) - .5) / 255);
    return p.y < taille.y ? float4(v * plein, plein + (1 - plein) * saturate(noir)) * lieu.z : 0;
}
