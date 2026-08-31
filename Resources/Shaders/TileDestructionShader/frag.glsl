#version 330 core

in vec2 v_uv;
in vec4 v_color;

uniform float u_time;

out vec4 outColor;

float Rect(vec2 uv, vec2 center, vec2 size)
{
    vec2 halfSize = size * 0.5;
    vec2 min = center - halfSize;
    vec2 max = center + halfSize;

    return float(
        uv.x < max.x && uv.x > min.x &&
        uv.y < max.y && uv.y > min.y
    );
}

void main()
{
    vec2 uv = vec2(1 - v_uv.x, v_uv.y);
    vec4 color = v_color;

    float rect = Rect(uv, vec2(0.5), vec2(0.8));
    float shine = Rect(uv, vec2(0.1, 0.9), vec2(0.1));
    float border = Rect(uv, vec2(0.5), vec2(0.98));

    vec3 color1 = mix(
        color * pow(uv.x * (1.0 - uv.y), 0.4),
        color * pow((1.0 - uv.x) * uv.y, 0.2),
        1.0 - rect
    ).xyz;

    vec3 color2 = mix(
        color1,
        mix(color.xyz, vec3(1.0), 0.65),
        shine
    );

	const vec3 white = vec3(1, 1, 1);

	float t = 1.0 - abs(2.0 * fract(u_time * 4) - 1.0);

	vec3 result = mix(mix(color2, color.xyz * 0.2, 1.0 - border).xyz, white, t);

    outColor = vec4(result, color.a);
}