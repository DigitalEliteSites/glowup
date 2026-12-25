// GlowUp, Liquid Glass sur la carte graphique. Memes calculs que Lentille.cs. Apres une modification : compiler-verre.ps1 refait Nuanceur.cs.
sampler2D image : register(s0);    // en haut, l'ecran derriere la plaque ; dessous, le meme, flou et reduit
float4 taille : register(c0);      // haut de l'image (la plaque et sa marge), puis plaque
float4 forme : register(c1);       // rayon, largeur du biseau, ombre, marge
float4 lieu : register(c2);        // decalage du flou, sa reduction, hauteur totale de l'image
float4 reglage : register(c3);     // saturation, clarte maximale, puis place de la plaque dans l'image
float force : register(c4);        // 0 : verre plat, 1 : verre courbe
float tour : register(c5);         // angle de la lumiere
float teinte : register(c6);       // opacite de la teinte
float4 doigt : register(c7);       // lueur sous la souris : x, y, force, rayon

float bord(float2 a, out float2 n)
{
    float2 q = abs(a) - (taille.zw / 2 - forme.x), m = max(q, 0); float l = length(m);
    n = (l > .001 ? m / max(l, .001) : (q.x > q.y ? float2(1, 0) : float2(0, 1))) * (a < 0 ? -1 : 1);
    return l + min(max(q.x, q.y), 0) - forme.x;
}
float3 net(float2 p) { return tex2D(image, clamp(p, .5, taille.xy - 1) / float2(taille.x, lieu.w)).rgb; }
float3 flou(float2 p) { p = (p + lieu.xy) / lieu.z; p.y = clamp(p.y + taille.y, taille.y + 1, lieu.w - .5); p.x = clamp(p.x, .5, taille.x - .5); return tex2D(image, p / float2(taille.x, lieu.w)).rgb; }

float4 main(float2 uv : TEXCOORD) : COLOR
{
    float2 p = uv * float2(taille.x, lieu.w), a = p - forme.w - reglage.zw - taille.zw / 2, n, n2; float dist = bord(a, n), d = -dist, plein = saturate(d + .5);
    // l'ombre, un peu plus bas que la plaque
    float e = saturate(1 - (bord(a - float2(0, 4), n2) / (forme.w - 4) + .35) / 1.35), noir = e * e * (3 - 2 * e) * forme.z + (dist > 0 ? .16 * saturate((1.4 - dist) / 1.4) : 0);
    // le bord bombe en carre arrondi, indice 1,5, loi de Snell
    float x = clamp(d / forme.y, .002, 1), r = 1 - x, c = 1 - r * r * r * r, haut = pow(c, .25), pente = r * r * r * haut / c * .9, s = pente / sqrt(1 + pente * pente) / 1.5, tb = s / sqrt(1 - s * s), dev = d < forme.y ? (pente - tb) / (1 + pente * tb) * (.9 * haut + .9) * forme.y * force : 0;
    float t = saturate(1 - d / forme.y), t3 = t * t * t; float2 q = p - n * dev, ecart = n * dev * .05;
    float3 v = flou(q), w = float3(net(q + ecart).r, net(q).g, net(q - ecart).b); v = lerp(v, w, saturate(t * t * 1.5));
    // couleurs avivees, teinte sombre, fond trop clair retenu pour que le texte blanc se lise
    float g = dot(v, float3(.299, .587, .114)), reste = 1 - .88 * teinte, gt = g * (1 - teinte) + (g * .22 + .055) * teinte, frein = gt > reglage.y ? (reglage.y + (gt - reglage.y) * .3) / gt : 1;
    v = max(0, v * reglage.x * reste + g * ((1 - reglage.x) * reste + .10 * teinte) + .055 * teinte + .0196) * frein * (1 + t3 * .30);
    // deux lumieres opposees font briller le bord ; la lueur part de la souris
    float cote = n.x * cos(tour - 1.06) + n.y * sin(tour - 1.06), lum = cote * cote * (cote < 0 ? .72 : 1), filet = saturate(1 - abs(d - .85) / .95); float2 u = (p - doigt.xy) / max(1, doigt.w);
    float blanc = min(.93, filet * (.13 + .74 * lum) + t3 * (.05 + .17 * lum) + .05 * (1 - (p.y - forme.w) / taille.w) + doigt.z * exp(-dot(u, u) * 2.2) * (.26 + .6 * t * t));
    v = saturate(v + (1 - v) * blanc + (frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453) - .5) / 255);
    return p.y < taille.y ? float4(v * plein, plein + (1 - plein) * saturate(noir)) : 0;
}
