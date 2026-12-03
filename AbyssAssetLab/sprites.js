'use strict';

const profiles = {
  fish: ['Rape', 'Víbora', 'Pez hacha', 'Pez sapo'],
  eel: ['Látigo', 'Bobina', 'Cinta', 'Engullidora'],
  jelly: ['Campana', 'Corona', 'Cometa', 'Farol'],
  crab: ['Pinza gigante', 'Corredor', 'Blindado', 'Espinoso'],
  aberration: ['Pulpo', 'Calamar', 'Sepia', 'Nautilo'],
};

function hash(seed) {
  let value = 2166136261;
  for (const char of seed) value = Math.imul(value ^ char.codePointAt(0), 16777619);
  return value >>> 0;
}

function rng(seed) {
  let state = hash(seed);
  return () => {
    state = (state + 0x6D2B79F5) | 0;
    let value = Math.imul(state ^ state >>> 15, state | 1);
    value ^= value + Math.imul(value ^ value >>> 7, value | 61);
    return ((value ^ value >>> 14) >>> 0) / 4294967296;
  };
}

function profileOf(s) {
  return s.profile === 'auto' ? hash(s.seed + '|' + s.species) % 4 : Number(s.profile);
}

function mix(a, b, amount) {
  const channel = offset => {
    const left = parseInt(a.slice(offset, offset + 2), 16);
    const right = parseInt(b.slice(offset, offset + 2), 16);
    return Math.round(left + (right - left) * amount).toString(16).padStart(2, '0');
  };
  return '#' + channel(1) + channel(3) + channel(5);
}

// All parts share this drawing space. Only the final pass samples the pixel grid.
const geometry = document.createElement('canvas');
geometry.width = geometry.height = 256;
const pen = geometry.getContext('2d');

function renderCreature(canvas, s, motion = 'still', phase = 0) {
  const size = Number(s.resolution);
  const [body, eyes, mouth, fins, tentacles, mutation, glow] =
    ['body','eyes','mouth','fins','tentacles','mutation','glow'].map(id => Number(s[id]) / 100);
  const form = profileOf(s);
  const random = rng(s.seed + '|' + s.species);
  const shapeNoise = random() - .5;
  const clock = phase * Math.PI * 2;
  const swimming = motion === 'swim';
  const attacking = motion === 'attack';
  const wave = swimming ? Math.sin(clock) : 0;
  const strike = attacking ? Math.max(0, Math.sin(clock)) : 0;
  const approach = attacking ? Math.max(0, -Math.sin(clock)) : 0;
  const ink = mix(s.shadow, '#090b18', .53);
  const base = s.variant === 'polluted' ? mix(s.base, '#8a9e57', .27) : s.base;
  const shade = mix(base, s.shadow, .42);
  const light = s.light;
  const accent = s.variant === 'elite' ? mix(s.accent, '#ffdc96', .32) : s.accent;
  const lamp = s.luminous;
  const white = '#fff1d9';
  const emitters = [];
  const ctx = pen;
  ctx.setTransform(4,0,0,4,0,0);
  ctx.clearRect(0,0,64,64);
  ctx.save();
  ctx.translate(strike * 2.5 - approach, swimming ? wave * 1.2 : 0);
  ctx.lineCap = ctx.lineJoin = 'round';

  function finish(fill, edge) {
    ctx.fillStyle = fill;
    ctx.fill();
    if (!edge) return;
    ctx.lineWidth = edge;
    ctx.strokeStyle = ink;
    ctx.stroke();
  }
  function path(draw, fill, edge = 0) {
    ctx.beginPath();
    draw(ctx);
    ctx.closePath();
    finish(fill, edge);
  }
  function oval(x, y, rx, ry, fill, edge = 0, tilt = 0) {
    path(p => p.ellipse(x,y,rx,ry,tilt,0,Math.PI*2), fill, edge);
  }
  function line(points, color, width) {
    ctx.beginPath();
    ctx.moveTo(...points[0]);
    for (const point of points.slice(1)) ctx.lineTo(...point);
    ctx.strokeStyle = color;
    ctx.lineWidth = width;
    ctx.stroke();
  }
  function limb(points, width, color) {
    line(points, ink, width + 2.3);
    line(points, color, width);
  }
  function eye(x,y,scale = 1) {
    const radius = (2.2 + eyes * 1.8) * scale;
    oval(x,y,radius+1,radius+.7,ink);
    oval(x,y,radius,radius*.82,white);
    oval(x+.5,y,radius*.68,radius*.67,s.eyeColor);
    oval(x+.9,y,radius*.28,radius*.54,'#141021');
    oval(x-radius*.48,y-radius*.24,.62,.62,'#fffdf4');
  }
  function glowDot(x, y, radius) {
    if (!glow) return;
    emitters.push([x,y,radius]);
    oval(x,y,radius+.55,radius+.55,shade);
    oval(x,y,radius,radius,mix(lamp,white,.22));
  }
  function fin(x,y,length,angle,color,arched = false) {
    ctx.save();
    ctx.translate(x,y);
    ctx.rotate(angle);
    path(p => {
      p.moveTo(5,-2);
      p.quadraticCurveTo(-2,-4,-length,-length*(arched ? .56 : .34));
      p.quadraticCurveTo(-length*.92,length*.44,-2,5);
      p.quadraticCurveTo(1,5,5,2);
    },color,1.8);
    ctx.restore();
  }
  function jaw(x,y,length,tall) {
    const gape = .7 + mouth*1.4 + strike*(4.5 + mouth*tall);
    path(p => {
      p.moveTo(x-1,y-1);
      p.lineTo(x+length,y-1);
      p.quadraticCurveTo(x+length-1,y+gape+3,x+length*.54,y+gape+2);
      p.quadraticCurveTo(x+1,y+gape,x-1,y-1);
    }, shade, 1.5);
    path(p => {
      p.moveTo(x,y);
      p.lineTo(x+length,y-.4);
      p.quadraticCurveTo(x+length*.65,y+gape+1,x,y);
    },ink);
    if (gape > 2.6) {
      for (let i=3;i<length-1;i+=4) {
        path(p => { p.moveTo(x+i-1,y); p.lineTo(x+i+1,y); p.lineTo(x+i,y+2.6); },white);
      }
    }
  }
  function markings(x,y,count,gap = 3.6) {
    for (let i=0;i<count;i++) {
      if (s.variant === 'polluted') oval(x+i*gap,y-.8*(i%2),1.4,1.5,accent);
      glowDot(x+i*gap,y+.6*(i%2),s.variant === 'elite' ? 1.34 : .98);
    }
  }

  if (s.species === 'fish') {
    const rx = [16,18,13,17][form] + body*2;
    const ry = [12,7.5,15,10][form] + body*2 + shapeNoise*1.4;
    const x = 36, y = 32;
    const tail = x-rx+4;
    const tip = Math.max(4,tail-(9+fins*5)*(1+wave*.12));
    const swing = wave*(3+fins*2);
    path(p => {
      p.moveTo(tail+6,y-3);
      p.quadraticCurveTo(tail-3,y-3,tip,y-8+swing);
      p.quadraticCurveTo(tip+4,y+swing,tip-1,y+8+swing);
      p.quadraticCurveTo(tail-2,y+4,tail+6,y+3);
    },accent,2);
    fin(32,y-ry+5,6+fins*5,.84+wave*.22,shade,true);
    oval(x,y,rx,ry,base,2);
    oval(x-3,y-ry*.45,rx*.63,ry*.28,light,0,-.12);
    oval(x-2,y+ry*.6,rx*.6,ry*.26,shade,0,.08);
    fin(x-2,y+3,(6+fins*5)*(1+wave*.15),-.52+wave*.24,accent);
    if (form === 0) {
      limb([[43,y-ry+2],[45,13],[50,10],[54,13]],1.8,base);
      oval(54,13,2.5,2.5,accent,1.1);
      glowDot(54,13,1.65);
    } else if (mutation > .5) {
      fin(x+3,y-ry+4,5+mutation*4,1.05,accent,true);
    }
    if (tentacles > .54) limb([[46,y+5],[50,y+9],[49+wave,y+12]],1.2,shade);
    markings(24,y+2,3);
    jaw(42,y+3,rx-6,7);
    eye(44,y-3);
  }

  if (s.species === 'eel') {
    const y = 30 + [0,-2,2,0][form];
    const height = 4 + body*3 + (form === 3 ? 1.6 : 0);
    const bend = [9,16,-13,5][form] + shapeNoise*4;
    const tail = [];
    for (let i=0;i<=12;i++) {
      const t = i/12;
      const sway = swimming ? Math.sin(clock-t*4)*t*5 : 0;
      tail.push([48-t*42,y+Math.sin(t*Math.PI*1.25)*bend+sway]);
    }
    for (let i=tail.length-2;i>=0;i--) {
      const width = (height*1.64) * (1-i/13);
      limb(tail.slice(i,i+2),Math.max(1,width),shade);
    }
    for (let i=tail.length-2;i>=0;i--) {
      const width = (height*1.5) * (1-i/13);
      line(tail.slice(i,i+2),light,Math.max(.7,width*.58));
    }
    fin(39,y-1,5+fins*5,.65+wave*.28,accent);
    oval(47,y,9+body*2,height,base,2);
    oval(44,y-height*.45,4.4,1.5,light);
    if (mutation > .55) fin(46,y-height+1,4+mutation*3,.95,accent);
    if (tentacles > .52) limb([[49,y+2],[54,y+7],[52+wave,y+10]],1.1,shade);
    for (const i of [2,3,4]) glowDot(tail[i][0],tail[i][1],.9);
    jaw(47,y+1,8,form === 3 ? 8 : 4);
    eye(49,y-2,.85);
  }

  if (s.species === 'jelly' || s.species === 'aberration') {
    const jelly = s.species === 'jelly';
    const x = 31 + shapeNoise*3;
    const y = jelly ? 26 : 25;
    const pulse = swimming ? wave*.1 : -strike*.12;
    const bodyWidth = (jelly ? [14,18,11,13] : [13,9,16,12])[form];
    const rx = (bodyWidth+body*3)*(1+pulse);
    const ry = ((jelly ? [10,7,13,11] : [11,17,9,13])[form]+body*2)*(1-pulse);
    const count = 4 + Math.round(tentacles*3);
    for (let i=0;i<count;i++) {
      const offset = i/(count-1)-.5;
      const root = x+offset*rx*1.4;
      const end = Math.min(58,y+ry*.5+13+random()*6+tentacles*5+strike*6);
      limb([[root,y+ry*.39],[root+offset*4+wave*2,end-8],[root+offset*(6+strike*11)+wave*4,end]],jelly ? 1.5+fins : 2.6+fins,i%2 ? accent : shade);
    }
    if (!jelly && fins > .2) {
      fin(x-rx*.65,y+2,6+fins*5,-.48+wave*.31,accent);
      fin(x+rx*.65,y+2,6+fins*5,3.55-wave*.31,accent);
    }
    if (jelly) {
      path(p => {
        p.moveTo(x-rx,y+ry*.38);
        p.bezierCurveTo(x-rx,y-ry*1.38,x+rx,y-ry*1.38,x+rx,y+ry*.38);
        p.quadraticCurveTo(x,y+ry*1.13,x-rx,y+ry*.38);
      },base,2);
      oval(x-3,y-ry*.42,rx*.58,ry*.21,light,0,-.07);
      line([[x-rx*.72,y+ry*.4],[x,y+ry*.64],[x+rx*.72,y+ry*.4]],accent,2.2);
    } else {
      oval(x,y,rx,ry,base,2,form===1 ? -.25 : .15);
      oval(x-3,y-ry*.47,rx*.58,ry*.25,light,0,-.17);
      jaw(x+3,y+4,Math.max(5,rx-4),4);
      eye(x+rx*.34,y-1);
    }
    if (mutation > .58) oval(x-6,y+1,1.55,1.55,accent);
    markings(x-rx*.52,y+ry*.38,3,rx*.35);
  }

  if (s.species === 'crab') {
    const x = 29, y = 35;
    const rx = [13,11,15,13][form] + body*2;
    const ry = 8+body*3;
    for (let i=0;i<3;i++) {
      const root = x-8+i*6;
      const kick = Math.sin(clock+i*2)*(swimming ? 2+fins*2 : 0);
      limb([[root,y+3],[root-6,y+9],[root-3+kick,y+15+fins*3]],2.8,shade);
    }
    function claw(rootX,rootY,tipX,tipY,scale) {
      limb([[rootX,rootY],[tipX-7,tipY+6],[tipX,tipY]],3.5*scale,shade);
      const separation = 1+mouth*2+approach*5-strike*.65;
      for (const sign of [-1,1]) {
        path(p => {
          p.moveTo(tipX-3*scale,tipY);
          p.quadraticCurveTo(tipX+2*scale,tipY+sign*5*scale,tipX+6*scale,tipY+sign*separation);
          p.quadraticCurveTo(tipX+2*scale,tipY+sign*.8,tipX-3*scale,tipY);
        },accent,1.3);
      }
      oval(tipX-1,tipY,3.2*scale,2.8*scale,accent,1.2);
    }
    claw(27,y+2,43+strike*3+shapeNoise*3,y+5,.67);
    if (mutation > .5 || form === 3) {
      for (let i=0;i<3;i++) fin(x-7+i*6,y-ry+3,4+mutation*3,1.1,accent,true);
    }
    oval(x,y,rx,ry,base,2);
    oval(x-3,y-ry*.45,rx*.67,ry*.29,light,0,-.1);
    limb([[35,y-4],[38,y-9]],1.8,shade);
    eye(39,y-9,.82);
    if (tentacles > .55) limb([[38,y-4],[43,y-12],[46+wave,y-13]],1,shade);
    markings(21,y+2,3);
    claw(36,y+3,49+strike*2,y-[6,2,4,8][form],1+fins*.36);
  }

  if (s.bloom === 'true') {
    for (const [x,y,radius] of emitters) {
      const spread = radius+1.5+glow*2.5;
      const gradient = ctx.createRadialGradient(x,y,radius*.55,x,y,spread);
      gradient.addColorStop(0,lamp+Math.round(glow*103).toString(16).padStart(2,'0'));
      gradient.addColorStop(1,lamp+'00');
      ctx.globalCompositeOperation = 'source-atop';
      ctx.fillStyle = gradient;
      ctx.fillRect(x-spread,y-spread,spread*2,spread*2);
    }
  }
  ctx.restore();
  canvas.width = canvas.height = size;
  const output = canvas.getContext('2d');
  const map = size / 64;
  if (s.bloom === 'true' && emitters.length) {
    output.save();
    output.scale(map,map);
    output.translate(strike*2.5-approach,swimming ? wave*1.2 : 0);
    for (const [x,y,radius] of emitters) {
      const halo = radius+2+glow*4;
      const gradient = output.createRadialGradient(x,y,0,x,y,halo);
      const alpha = value => Math.round(value*255).toString(16).padStart(2,'0');
      gradient.addColorStop(0,lamp+alpha(glow*.72));
      gradient.addColorStop(.36,lamp+alpha(glow*.34));
      gradient.addColorStop(1,lamp+'00');
      output.fillStyle = gradient;
      output.fillRect(x-halo,y-halo,halo*2,halo*2);
    }
    output.restore();
  }
  output.imageSmoothingEnabled = false;
  output.drawImage(geometry,0,0,size,size);
}
