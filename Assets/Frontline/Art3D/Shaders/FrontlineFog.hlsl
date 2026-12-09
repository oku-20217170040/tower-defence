// Frontline ortak sis yardimcisi. URP 17'de sis anahtarlari dinamik dal
// (if (FOG_LINEAR)) oldu; sis KAPALIYKEN (RenderSettings.fog = false) bazi
// suruculerde toon yuzeyler duz camgobegi cikiyordu. MapCamera /
// FrontlineFogState her karede _FL_NoFog'u yazar: 1 ise sis hic hesaplanmaz,
// renk oldugu gibi kalir. Atanmamissa (0) URP'nin kendi yolu calisir.
#ifndef FRONTLINE_FOG_INCLUDED
#define FRONTLINE_FOG_INCLUDED

float _FL_NoFog;

float FL_FogFactor(float clipZ)
{
    return _FL_NoFog > 0.5 ? 1.0 : ComputeFogFactor(clipZ);
}

float3 FL_MixFog(float3 color, float fogFactor)
{
    return _FL_NoFog > 0.5 ? color : MixFog(color, fogFactor);
}

#endif
