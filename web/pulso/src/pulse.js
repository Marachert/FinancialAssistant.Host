import { WebGLRenderer, OrthographicCamera, Scene, Mesh, PlaneGeometry, ShaderMaterial, Vector2, Vector3 } from 'three';

// Three concentric capsules. Evaluate the surface normal of the rounded tube
// and its tips against a recessed track, using the same light for all three.
const shader=`
varying vec2 p;
uniform vec3 values;
uniform vec2 tilt;
uniform float time, kick;
uniform bool negative;
const float TAU=6.283185307;
float gauss(float x){return exp(-x*x);}
float sat(float x){return clamp(x,0.,1.);}
float bell(float x,float center,float width){return gauss((x-center)/width);}
vec2 polar(float a){return vec2(sin(a*TAU),cos(a*TAU));}
float fraction(vec2 v){return fract(atan(v.x,v.y)/TAU+1.);}
vec3 capsule(vec3 bg, vec2 pos, float radius,float amount, vec3 head,vec3 tail,float id){
 float distanceToCircle=length(pos)-radius;
 if(abs(distanceToCircle)>.153)return bg;
 float w=.0615;
 vec2 v=pos-tilt*(.02+id*.009);
 float r=length(v);
 vec2 unit=v/r;
 float a=fraction(v);
 float track=distanceToCircle/w;
 float fac=dot(unit,normalize(vec2(-.55,.86)+tilt*.83));
 // Concave gunmetal channels and a reflected edge.
 float ridge=bell(abs(track),.965,.047)*(.15-.105*fac);
 vec3 channel=mix(vec3(.013,.027,.045),vec3(.125,.167,.205),.45+.30*fac+.2*sin(track*3.));
 channel*=.42+.59*sat(1.-track*track);
 channel+=head*.04;
 channel+=vec3(.76,.87,1.)*(ridge+bell(track,-.78,.14)*max(fac,0.)*.102);
 bg=mix(bg,channel,1.-smoothstep(.98,1.05,abs(track)));
 if(amount<.0001)return bg;
 float f=a>amount ? (a-amount<1.-a?amount:0.) : a;
 vec2 axis=polar(f);
 vec2 local=(v-radius*axis)/w;
 float d=length(local);
 float along=f/max(amount,.00001);
 float s=dot(axis,local);
 float z=sqrt(max(.0001,1.-d*d));
 vec3 normal=vec3(local,z);
 vec3 base=mix(head,tail,smoothstep(.06,.97,along));
 float top=dot(local,normalize(vec2(-.43,.90)+tilt*.83));
 float shadow=length(local+vec2(.12,.34));
 float traveling=fract((time/5.6)-.16*id);
 float sweep=bell(along,traveling*1.45-.18,.106);
 float bright=bell(along,traveling*1.45-.18,.024);
 float flow=.5+.5*cos(3.*f*TAU-time*1.122+id);
 float pulse=.5+.5*cos(time*2.244-id*.51);
 float caustic=sin(2.*TAU*f+time*1.122+id*2.)*.17;
 float cap=length(v-radius*polar(amount))/w;
 float halo=exp(-max(0.,d-1.)*1.95)*.15+exp(-cap*1.3)*(.35+.20*pulse);
 bg=bg*(1.-.89*(1.-smoothstep(.86,1.37,shadow)))+base*halo*(.82+sweep+kick);
 if(d>1.04)return bg;
 // Dark refracted core along the underside, with a strip light in the glass.
 float u=dot(normal,normalize(vec3(-.4+tilt.x,.72+tilt.y,.54)));
 float diffuse=.50+.23*z+.24*top+.09*flow;
 float band=bell(top,-.43,.25);
 vec3 surface=base*(diffuse-.31*band+.13*caustic);
 surface+=base*(.33*bell(top,-.79,.12)+.27*bell(top,.11,.36));
 surface+=pow(base,vec3(.57))*.35*bell(top,.57+caustic,.22)*z;
 surface+=vec3(.85,.96,1.)*(.61*bell(top,.55+caustic,.064)*z*(.42+.58*flow)+.13*pow(max(0.,u),12.));
 surface+=mix(base,vec3(1.),.54)*(.54*bell(d,.91,.055)+.27*bell(top,-.79,.053));
 surface*=.58+.42*smoothstep(.02,.30,z);
 // A narrow moving highlight rides over a broader reflection.
 float spec=.14*bell(s,.15+.23*sin(f*TAU*3.+id),.19);
 spec+=sweep*(.25+.49*bell(top,.27,.47))+.30*bright*bell(top,.12,.18);
 spec+=kick*.2+(.25+.5*pulse)*bell(cap,.0,.44);
 surface+=mix(base,vec3(1.),.72)*spec*z;
 surface+=vec3(.88,.96,1.)*bell(cap,.49,.19)*max(.0,top)*1.1;
 return mix(bg,surface,1.-smoothstep(.947,1.035,d));
}
void main(){
 vec2 v=p+tilt*dot(p,tilt)*.36;
 float r=length(v);
 float a=fraction(v+vec2(.00001));
 float light=.5+.5*cos(TAU*a+.85+tilt.x);
 vec3 bg=vec3(.015,.027,.041);
 // The center sits lower than the three glossy gauges.
 float center=1.-smoothstep(.515,.54,r);
 bg+=center*vec3(.047,.078,.105)*(.44+light*.22+.34*r);
 bg+=vec3(.078,.16,.18)*bell(r,.473,.053)*(.27+.33*light);
 bg+=vec3(.20,.32,.36)*bell(r,.51,.004)*(.26+.57*light);
 bg+=vec3(.08,.14,.19)*bell(r,.526,.013)*(.34+.32*(1.-light));
 bg+=vec3(.02,.16,.16)*bell(r,.883,.113)*(.47+.26*sin(a*TAU*3.+time*1.122));
 vec3 outerHead=negative?vec3(1.,.42,.48):vec3(.01,1.,.87);
 vec3 outerTail=negative?vec3(.89,.10,.34):vec3(.0,.78,.74);
 bg=capsule(bg,v,.881,values.x,outerHead,outerTail,0.);
 bg=capsule(bg,v,.738,values.y,vec3(.11,.72,1.),vec3(.28,.32,1.),1.);
 bg=capsule(bg,v,.595,values.z,vec3(1.,.80,.12),vec3(1.,.36,.055),2.);
 gl_FragColor=vec4(bg,1.-smoothstep(.951,.999,length(p)));
}`;

export function paintPulse(canvas, ratios, negative = false) {
  const context = canvas.getContext('webgl2', { alpha: true });
  if (!context) {
    const flat = canvas.getContext('2d');
    if (!flat) return;
    canvas.width = canvas.height = 800;
    flat.lineWidth = 46;
    flat.lineCap = 'round';
    const colors = [negative ? '#ff687c' : '#35efd0', '#549fff', '#ffb13d'];
    ratios.forEach((amount, index) => {
      const radius = [352, 295, 238][index];
      function arc(fraction, color) {
        flat.beginPath();
        flat.arc(400, 400, radius, -Math.PI / 2, (2 * fraction - 0.5) * Math.PI);
        flat.strokeStyle = color;
        flat.stroke();
      }
      arc(1, '#243242');
      if (amount > 0) arc(amount, colors[index]);
    });
    return;
  }
  const renderer = new WebGLRenderer({ canvas, context, alpha: true });
  const camera = new OrthographicCamera(-1, 1, 1, -1, 0.1, 10);
  camera.position.z = 1;
  const scene = new Scene();
  const uniforms = {
    negative: { value: negative }, time: { value: 0 }, values: { value: new Vector3() },
    tilt: { value: new Vector2() }, kick: { value: 0 }
  };
  const material = new ShaderMaterial({
    uniforms,
    vertexShader: 'varying vec2 p;void main(){p=position.xy;gl_Position=vec4(position,1.);}',
    fragmentShader: shader, transparent: true
  });
  const mesh = new Mesh(new PlaneGeometry(2, 2), material);
  scene.add(mesh);
  const motion = matchMedia('(prefers-reduced-motion: reduce)');
  const cursor = new Vector2();
  const start = performance.now();
  let last = 0, hit = -10000, frame;
  function draw(ms) {
    const t = motion.matches ? 0 : (ms - start) / 1000;
    uniforms.time.value = t;
    if (motion.matches) uniforms.tilt.value.set(0, 0);
    else uniforms.tilt.value.lerp(new Vector2(0.071 * Math.sin(t * 1.122), 0.061 * Math.cos(t * 1.122)).add(cursor), 0.13);
    uniforms.kick.value = motion.matches ? 0 : Math.exp(-Math.max(0, ms - hit) / 255);
    ratios.forEach((value, i) => {
      const f = motion.matches ? 1 : Math.min(1, Math.max(0, (ms - start - i * 100) / 1250));
      uniforms.values.value.setComponent(i, value * f * f * (3 - 2 * f));
    });
    renderer.render(scene, camera);
  }
  function animate(ms) {
    if (ms - last >= 1000 / 45) {
      last = ms;
      draw(ms);
    }
    frame = requestAnimationFrame(animate);
  }
  function restart() {
    cancelAnimationFrame(frame);
    draw(performance.now());
    if (!motion.matches && !document.hidden) frame = requestAnimationFrame(animate);
  }
  const resize = new ResizeObserver(() => {
    const size = Math.min(920, Math.ceil(canvas.clientWidth * Math.max(1.6, devicePixelRatio)));
    if (size) renderer.setSize(size, size, false);
    restart();
  });
  const listeners = new AbortController();
  const options = { signal: listeners.signal };
  canvas.addEventListener('pointermove', e => {
    const rect = canvas.getBoundingClientRect();
    cursor.set((e.clientX - rect.left) / rect.width - 0.5, 0.5 - (e.clientY - rect.top) / rect.height).multiplyScalar(0.55);
  }, options);
  canvas.addEventListener('pointerleave', () => cursor.set(0, 0), options);
  canvas.addEventListener('pointerdown', () => { hit = performance.now(); }, options);
  motion.addEventListener('change', restart, options);
  document.addEventListener('visibilitychange', restart, options);
  resize.observe(canvas);
  canvas.classList.add('rendered');
  return () => {
    resize.disconnect();
    listeners.abort();
    cancelAnimationFrame(frame);
    mesh.geometry.dispose();
    material.dispose();
    renderer.dispose();
    canvas.classList.remove('rendered');
  };
}
