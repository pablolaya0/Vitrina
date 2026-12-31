/* Vitrina - Copyright (C) 2026 pablolaya_
   SPDX-License-Identifier: GPL-3.0-only */
'use strict';
/* Fondo de cristal líquido en blanco y negro y lentes que refractan lo que tienen detrás. */
const liquido = (() => {
  const lienzo = document.getElementById('fondo'); lienzo.width = AN; lienzo.height = AL;
  const g = lienzo.getContext('webgl', { antialias: false, preserveDrawingBuffer: true });
  const sh = (t, s) => { const x = g.createShader(t); g.shaderSource(x, s); g.compileShader(x); if (!g.getShaderParameter(x, g.COMPILE_STATUS)) throw new Error(g.getShaderInfoLog(x)); return x; };
  const p = g.createProgram();
  g.attachShader(p, sh(g.VERTEX_SHADER, 'attribute vec2 a;void main(){gl_Position=vec4(a,0.,1.);}'));
  g.attachShader(p, sh(g.FRAGMENT_SHADER, `precision highp float;uniform float t,claro,pulso,agita,iris;
    float alto(vec2 p){for(float i=1.;i<6.;i++){p+=(.62+agita*.25)/i*sin(i*1.35*p.yx+t*(.32+.05*i)+vec2(i*1.7,i*2.9));}return sin(p.x*1.1+p.y*.9)*.5+.5;}
    float azar(vec2 p){return fract(sin(dot(p,vec2(12.9898,78.233)))*43758.5453);}
    void main(){vec2 q=(gl_FragCoord.xy-vec2(${AN / 2}.,${AL / 2}.))/${hv(540, 760)}.;q*=1.15-pulso*.05;float e=.012,h=alto(q);
      vec3 n=normalize(vec3(h-alto(q+vec2(e,0.)),h-alto(q+vec2(0.,e)),e*1.9));
      vec3 l=normalize(vec3(.5,.75,.55)),r=reflect(vec3(0.,0.,-1.),n);
      float d=max(dot(n,l),0.),s=pow(max(dot(r,l),1e-4),26.),borde=pow(max(1.-n.z,1e-4),2.2),banda=smoothstep(.35,.95,sin(r.y*5.+r.x*3.+h*4.)*.5+.5);
      float negro=.012+.05*d*h+.2*banda*borde+.75*s*(.45+.35*pulso);
      float blanco=.97-.2*borde*(1.-banda*.6)-.12*(1.-d)+.2*s;
      float c=mix(negro,blanco,claro);if(!(c>claro*.5))c=claro*.88;float v=length(q*vec2(${hv('.62,.4', '.44,.6')}));c*=mix(1.-.5*v*v,1.-.07*v*v,claro);
      float m=.5+.5*sin(h*5.+q.y*1.2+t*.2),k=.5+.5*sin(h*3.-q.x*1.6+1.);
      vec3 col=mix(vec3(1.),mix(mix(vec3(.74,.67,.98),vec3(.62,.86,.98),m),vec3(1.,.8,.7),k*k*.8),(.2+.5*borde)*iris);
      gl_FragColor=vec4(col*clamp(c,0.,1.)+(azar(gl_FragCoord.xy+t)-.5)*.012,1.);}`));
  g.linkProgram(p); g.useProgram(p);
  g.bindBuffer(g.ARRAY_BUFFER, g.createBuffer()); g.bufferData(g.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), g.STATIC_DRAW); g.enableVertexAttribArray(0); g.bindAttribLocation(p, 0, 'a'); g.vertexAttribPointer(g.getAttribLocation(p, 'a'), 2, g.FLOAT, false, 0, 0);
  const u = Object.fromEntries(['t', 'claro', 'pulso', 'agita', 'iris'].map(n => [n, g.getUniformLocation(p, n)]));
  return v => { for (const k in u) g.uniform1f(u[k], v[k] ?? 0); g.drawArrays(g.TRIANGLES, 0, 3); };
})();
/* Filtro de refracción para una pieza de w×h con esquinas de radio r y un bisel de ancho b */
let nFiltro = 0;
function refracta(el, w, h, r, b, fuerza, blur = 0, suaviza = 0) {
  const k = .5, W = Math.round(w * k), H = Math.round(h * k), c = document.createElement('canvas'); c.width = W; c.height = H; const x = c.getContext('2d'), im = x.createImageData(W, H), d = im.data;
  for (let j = 0, i4 = 0; j < H; j++) for (let i = 0; i < W; i++, i4 += 4) {
    const X = (i + .5) / k - w / 2, Y = (j + .5) / k - h / 2, qx = Math.abs(X) - (w / 2 - r), qy = Math.abs(Y) - (h / 2 - r); let D, nx = 0, ny = 0;
    if (qx > 0 && qy > 0) { const l = Math.hypot(qx, qy) || 1; D = r - l; nx = qx / l; ny = qy / l; } else if (qx > qy) { D = w / 2 - Math.abs(X); nx = 1; } else { D = h / 2 - Math.abs(Y); ny = 1; }
    const m = (1 - Math.min(1, Math.max(0, D / b))) ** 2; d[i4] = 128 - Math.sign(X) * nx * m * 127; d[i4 + 1] = 128 - Math.sign(Y) * ny * m * 127; d[i4 + 2] = 128; d[i4 + 3] = 255;
  }
  x.putImageData(im, 0, 0); const id = 'rf' + ++nFiltro;
  document.getElementById('defs').insertAdjacentHTML('beforeend', `<filter id="${id}" x="0" y="0" width="${w}" height="${h}" filterUnits="userSpaceOnUse" primitiveUnits="userSpaceOnUse" color-interpolation-filters="sRGB"><feImage href="${c.toDataURL()}" x="0" y="0" width="${w}" height="${h}" preserveAspectRatio="none" result="m"/><feDisplacementMap in="SourceGraphic" in2="m" scale="${fuerza}" xChannelSelector="R" yChannelSelector="G"/>${suaviza ? `<feGaussianBlur stdDeviation="${suaviza}"/>` : ''}</filter>`);
  const f = `${blur ? `blur(${blur}px) ` : ''}url(#${id})`; if (el) el.style.backdropFilter = f; return f;
}
