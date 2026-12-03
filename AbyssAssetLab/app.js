'use strict';

const $ = id => document.getElementById(id);
const morphology = ['body','eyes','mouth','fins','tentacles','mutation','glow'];
const colors = ['shadow','base','light','accent','luminous','eyeColor'];
const ids = ['species','profile','variant','resolution','seed','bloom',...morphology,...colors];
const frameCount = 8;
const frameRate = 8;
const cycles = ['swim','attack'];

const palettes = [
  ['Termal',    ['#372335','#a95459','#dd8e81','#f3bd8c','#adffe5','#79defa']],
  ['Glacial',   ['#1f2d48','#4d7298','#9abfd1','#d8a4aa','#a4f8ee','#ffc27a']],
  ['Lavanda',   ['#2b2444','#775b9a','#b699cd','#a7c8b8','#dbf4b2','#ffdb88']],
  ['Coral',     ['#442c42','#a65c79','#dba1ac','#ecae88','#ffe4a8','#aeeaf1']],
  ['Sargazo',   ['#223a3d','#528476','#9abbaa','#d5b17f','#d6f4b9','#efadd0']],
  ['Nácar',     ['#273040','#667c92','#b7cce0','#ecaf83','#8affef','#f99f43']],
  ['Musgo',     ['#30352c','#718654','#b7c697','#e5a880','#e7f7ac','#f5a4cf']],
  ['Batial',    ['#192635','#38656e','#79aba3','#e6ae6a','#83f6d3','#ff9d56']],
];
let pieces = [];
let galleryBatch = 0;
let frame = 0;
let playback = 0;

function settings() {
  return Object.fromEntries(ids.map(id => [id, id === 'bloom' ? String($(id).checked) : $(id).value]));
}

function paletteSettings(index) {
  return Object.fromEntries(colors.map((id, i) => [id, palettes[index][1][i]]));
}

function updateProfiles(species, selected = 'auto') {
  $('profile').replaceChildren(new Option('Según la semilla', 'auto'),
    ...profiles[species].map((name, i) => new Option(name, String(i))));
  $('profile').value = selected;
}

function applySettings(s) {
  $('species').value = s.species;
  updateProfiles(s.species, s.profile);
  for (const id of ids) {
    if (id === 'bloom') $(id).checked = s[id] === 'true';
    else $(id).value = s[id];
  }
  refreshPreview();
}

function draw(target, s, motion = 'still', pose = 0) {
  renderCreature(target, s, motion, pose / frameCount);
  const ctx = target.getContext('2d');
  ctx.imageSmoothingEnabled = false;
  for (const {img} of pieces) ctx.drawImage(img, 0, 0, target.width, target.height);
}

function drawPreview(s = settings()) {
  const motion = $('motion').value;
  draw($('canvas'),s,motion,frame);
  $('frame').disabled = $('play').disabled = motion === 'still';
  $('frame').value = frame;
  $('frameLabel').textContent = motion === 'still' ? 'Pose fija' : (frame+1) + ' / ' + frameCount;
}

function stopPlayback() {
  clearInterval(playback);
  playback = 0;
  $('play').textContent = '▶ Reproducir';
}

$('motion').onchange = () => {
  stopPlayback();
  frame = 0;
  drawPreview();
};
$('frame').oninput = () => {
  stopPlayback();
  frame = Number($('frame').value);
  drawPreview();
};
$('play').onclick = () => {
  if (playback) return stopPlayback();
  $('play').textContent = 'Ⅱ Pausar';
  playback = setInterval(() => {
    frame = (frame+1) % frameCount;
    drawPreview();
  },1000/frameRate);
};

function refreshPreview() {
  const s = settings();
  drawPreview(s);
  $('infoSpecies').textContent = profiles[s.species][profileOf(s)].toUpperCase();
  $('infoRes').textContent = $('exportRes').textContent = s.resolution + ' × ' + s.resolution + ' PX';
  const preset = palettes.findIndex(([, values]) => colors.every((id, i) => values[i] === s[id]));
  $('palettePreset').value = preset < 0 ? '' : String(preset);
}

function makeVariants() {
  const grid = $('variantGrid');
  const s = settings();
  const random = rng(s.seed + '|' + s.species + '|' + galleryBatch);
  const paletteOffset = Math.floor(random() * palettes.length);
  grid.replaceChildren();
  profiles[s.species].forEach((name, profile) => {
    const palette = (paletteOffset + profile * 3) % palettes.length;
    const seed = s.seed.slice(0, 28) + '-' + galleryBatch.toString(36) + '-' + (profile + 1);
    const variant = {
      ...s, ...paletteSettings(palette), seed, profile: String(profile),
      ...Object.fromEntries(morphology.map(id => [id, String(25 + Math.floor(random() * 71))])),
    };
    const button = document.createElement('button');
    const canvas = document.createElement('canvas');
    const label = document.createElement('span');
    button.type = 'button';
    button.className = 'variant-card';
    button.title = name + ' · ' + palettes[palette][0];
    button.setAttribute('aria-pressed', 'false');
    label.textContent = name;
    draw(canvas, variant);
    button.append(canvas, label);
    button.onclick = () => {
      applySettings(variant);
      for (const card of grid.children) card.setAttribute('aria-pressed', String(card === button));
    };
    grid.append(button);
  });
}

function refresh() {
  refreshPreview();
  makeVariants();
}

for (const id of ids) {
  $(id).addEventListener('input', () => {
    if (id === 'species') updateProfiles($('species').value);
    refreshPreview();
    if (['species','variant','resolution','seed','bloom'].includes(id)) {
      if (id === 'seed' || id === 'species') galleryBatch = 0;
      makeVariants();
    } else {
      for (const card of $('variantGrid').children) card.setAttribute('aria-pressed', 'false');
    }
  });
}
$('variants').onclick = () => { galleryBatch++; makeVariants(); };

function newSeed() {
  return 'abyss-' + Math.random().toString(36).slice(2, 9);
}

$('newSeed').onclick = () => {
  $('seed').value = newSeed();
  $('profile').value = 'auto';
  galleryBatch = 0;
  refresh();
};
$('palettePreset').append(...palettes.map(([name], i) => new Option(name, String(i))));
$('palettePreset').onchange = () => {
  if ($('palettePreset').value === '') return;
  applySettings({...settings(), ...paletteSettings(Number($('palettePreset').value))});
  for (const card of $('variantGrid').children) card.setAttribute('aria-pressed','false');
};
$('random').onclick = () => {
  for (const id of ['species','variant']) {
    const select = $(id);
    select.selectedIndex = Math.floor(Math.random() * select.options.length);
  }
  updateProfiles($('species').value);
  for (const id of morphology) $(id).value = 20 + Math.floor(Math.random() * 81);
  applySettings({...settings(), seed: newSeed(), ...paletteSettings(Math.floor(Math.random() * palettes.length))});
  galleryBatch = 0;
  makeVariants();
};

function pieceList() {
  $('pieceList').textContent = pieces.length ? pieces.map(piece => piece.name).join(' · ') : 'Sin piezas importadas';
}
$('pieces').onchange = async event => {
  const files = Array.from(event.target.files);
  for (const file of files) {
    const url = URL.createObjectURL(file);
    try {
      const img = new Image();
      img.src = url;
      await img.decode();
      pieces.push({name: file.name, img, url});
    } catch {
      URL.revokeObjectURL(url);
      alert('No se pudo cargar ' + file.name);
    }
  }
  event.target.value = '';
  pieceList();
  refresh();
};
$('clearPieces').onclick = () => {
  for (const piece of pieces) URL.revokeObjectURL(piece.url);
  pieces = [];
  pieceList();
  refresh();
};

function save(blob, name) {
  const link = document.createElement('a');
  link.href = URL.createObjectURL(blob);
  link.download = name;
  link.click();
  setTimeout(() => URL.revokeObjectURL(link.href), 1000);
}
function filename() {
  const {species, seed} = settings();
  return 'abyss-' + species + '-' + seed.replace(/[^a-z0-9_-]/gi, '-').slice(0, 40);
}
$('download').onclick = () => {
  const name = filename();
  $('canvas').toBlob(blob => { if (blob) save(blob, name + '.png'); }, 'image/png');
};
$('sheet').onclick = () => {
  const s = settings(), size = Number(s.resolution);
  const sheet = document.createElement('canvas'), cell = document.createElement('canvas');
  sheet.width = size * frameCount;
  sheet.height = size * cycles.length;
  const ctx = sheet.getContext('2d');
  cycles.forEach((motion,row) => {
    for (let col = 0; col < frameCount; col++) {
      draw(cell,s,motion,col);
      ctx.drawImage(cell,col*size,row*size);
    }
  });
  const name = filename() + '-spritesheet.png';
  sheet.toBlob(blob => { if (blob) save(blob,name); },'image/png');
};
$('json').onclick = () => {
  const s = settings();
  const data = {
    version: 3, settings: s, pieces: pieces.map(piece => piece.name),
    spritesheet: {frameSize: Number(s.resolution), framesPerRow: frameCount, fps: frameRate, rows: cycles},
  };
  save(new Blob([JSON.stringify(data, null, 2)], {type: 'application/json'}), filename() + '.json');
};
$('loadJson').onchange = async event => {
  const file = event.target.files[0];
  if (!file) return;
  try {
    const data = JSON.parse(await file.text());
    if (!data.settings || typeof data.settings !== 'object' || Array.isArray(data.settings)) throw Error();
    if (data.settings.species === 'diver') {
      alert('Esta configuración pertenece a un buzo. El editor actual trabaja con criaturas marinas.');
      return;
    }
    const next = {...settings(), profile: 'auto', eyeColor: '#ff9d56', bloom: 'true'};
    for (const id of ids) {
      if (data.settings[id] !== undefined) next[id] = String(data.settings[id]);
    }
    if (!Object.hasOwn(profiles, next.species) || !['auto','0','1','2','3'].includes(next.profile) ||
        !['normal','polluted','elite'].includes(next.variant) || !['32','64','128'].includes(next.resolution) ||
        !['true','false'].includes(next.bloom) ||
        colors.some(id => !/^#[a-f0-9]{6}$/i.test(next[id])) ||
        morphology.some(id => !/^\d{1,3}$/.test(next[id]) || Number(next[id]) > 100)) throw Error();
    applySettings(next);
    galleryBatch = 0;
    makeVariants();
    if (Array.isArray(data.pieces) && data.pieces.length) {
      alert('Configuración cargada. Vuelve a importar las piezas PNG: ' + data.pieces.join(', '));
    }
  } catch {
    alert('No se pudo cargar la configuración JSON.');
  } finally {
    event.target.value = '';
  }
};

updateProfiles($('species').value);
refresh();
