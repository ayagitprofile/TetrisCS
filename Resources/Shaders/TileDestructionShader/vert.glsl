#version 330 core

in vec3 vertexPosition;
in vec4 vertexColor;

uniform mat4 mvp;

out vec2 v_uv;
out vec4 v_color;

void main()
{
    gl_Position = mvp * vec4(vertexPosition, 1.0);

    int corner = gl_VertexID % 4;

    v_uv = vec2(
        float(corner == 0 || corner == 1),
        float(corner == 0 || corner == 3)
    );

    v_color = vertexColor;
}