// OoT26 Autosplitter. Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only
// Photoshop: gold for the drawings of ornaments.jsx, the watch, the banner and the parts of the settings page. @OUT@ = working folder
(function () {
app.displayDialogs = DialogModes.NO;
var c2 = charIDToTypeID, s2 = stringIDToTypeID;
function rgb(h) { var d = new ActionDescriptor(); d.putDouble(c2('Rd  '), parseInt(h.substr(0, 2), 16)); d.putDouble(c2('Grn '), parseInt(h.substr(2, 2), 16)); d.putDouble(c2('Bl  '), parseInt(h.substr(4, 2), 16)); return d; }
function contour(name, pts) { var d = new ActionDescriptor(), l = new ActionList(); d.putString(c2('Nm  '), name); for (var i = 0; i < pts.length; i++) { var q = new ActionDescriptor(); q.putDouble(c2('Hrzn'), pts[i][0]); q.putDouble(c2('Vrtc'), pts[i][1]); l.putObject(c2('CrPt'), q); } d.putList(c2('Crv '), l); return d; }
function gradient(stops) { var g = new ActionDescriptor(), cl = new ActionList(), tl = new ActionList(); g.putString(c2('Nm  '), 'own'); g.putEnumerated(c2('GrdF'), c2('GrdF'), c2('CstS')); g.putDouble(c2('Intr'), 4096);
  for (var i = 0; i < stops.length; i++) { var s = new ActionDescriptor(); s.putObject(c2('Clr '), c2('RGBC'), rgb(stops[i][1])); s.putEnumerated(c2('Type'), c2('Clry'), c2('UsrS')); s.putInteger(c2('Lctn'), Math.round(stops[i][0] * 40.96)); s.putInteger(c2('Mdpn'), 50); cl.putObject(c2('Clrt'), s); }
  for (i = 0; i < 2; i++) { var t = new ActionDescriptor(); t.putUnitDouble(c2('Opct'), c2('#Prc'), 100); t.putInteger(c2('Lctn'), i * 4096); t.putInteger(c2('Mdpn'), 50); tl.putObject(c2('TrnS'), t); }
  g.putList(c2('Clrs'), cl); g.putList(c2('Trns'), tl); return g; }
function mode(d, key, m) { d.putEnumerated(c2(key), c2('BlnM'), m.length == 4 ? c2(m) : s2(m)); }
var pc = function (d, k, v) { d.putUnitDouble(c2(k), c2('#Prc'), v); }, px = function (d, k, v) { d.putUnitDouble(c2(k), c2('#Pxl'), v); }, an = function (d, k, v) { d.putUnitDouble(c2(k), c2('#Ang'), v); };
// effects of the active layer
function fx(o) { var fxs = new ActionDescriptor(), e; fxs.putUnitDouble(c2('Scl '), c2('#Prc'), 100);
  if (o.drop) { e = new ActionDescriptor(); e.putBoolean(c2('enab'), true); mode(e, 'Md  ', 'Mltp'); e.putObject(c2('Clr '), c2('RGBC'), rgb(o.drop.c || '000000')); pc(e, 'Opct', o.drop.o); e.putBoolean(c2('uglg'), false); an(e, 'lagl', o.drop.a || 100); px(e, 'Dstn', o.drop.d); pc(e, 'Ckmt', o.drop.s || 0); px(e, 'blur', o.drop.b); pc(e, 'Nose', 0); e.putBoolean(c2('AntA'), false); e.putObject(c2('TrnS'), c2('ShpC'), contour('l', [[0, 0], [255, 255]])); e.putBoolean(s2('layerConceals'), true); fxs.putObject(c2('DrSh'), c2('DrSh'), e); }
  if (o.inner) { e = new ActionDescriptor(); e.putBoolean(c2('enab'), true); mode(e, 'Md  ', o.inner.m || 'Mltp'); e.putObject(c2('Clr '), c2('RGBC'), rgb(o.inner.c)); pc(e, 'Opct', o.inner.o); e.putBoolean(c2('uglg'), false); an(e, 'lagl', o.inner.a); px(e, 'Dstn', o.inner.d); pc(e, 'Ckmt', 0); px(e, 'blur', o.inner.b); pc(e, 'Nose', 0); e.putBoolean(c2('AntA'), false); e.putObject(c2('TrnS'), c2('ShpC'), contour('l', [[0, 0], [255, 255]])); fxs.putObject(c2('IrSh'), c2('IrSh'), e); }
  if (o.glow) { e = new ActionDescriptor(); e.putBoolean(c2('enab'), true); mode(e, 'Md  ', 'Scrn'); pc(e, 'Opct', o.glow.o); pc(e, 'Nose', 0); e.putObject(c2('Clr '), c2('RGBC'), rgb(o.glow.c)); e.putEnumerated(c2('GlwT'), c2('BETE'), c2('SfBL')); pc(e, 'Ckmt', o.glow.s || 0); px(e, 'blur', o.glow.b); pc(e, 'ShdN', 0); e.putBoolean(c2('AntA'), false); e.putObject(c2('TrnS'), c2('ShpC'), contour('l', [[0, 0], [255, 255]])); pc(e, 'Inpr', 50); fxs.putObject(c2('OrGl'), c2('OrGl'), e); }
  if (o.bevel) { var b = o.bevel; e = new ActionDescriptor(); e.putBoolean(c2('enab'), true); mode(e, 'hglM', 'Scrn'); e.putObject(c2('hglC'), c2('RGBC'), rgb(b.hc)); pc(e, 'hglO', b.ho); mode(e, 'sdwM', 'Mltp'); e.putObject(c2('sdwC'), c2('RGBC'), rgb(b.sc)); pc(e, 'sdwO', b.so); e.putEnumerated(c2('bvlT'), c2('bvlT'), c2(b.hard ? 'PrBL' : 'SfBL')); e.putEnumerated(c2('bvlS'), c2('BESl'), c2('InrB')); e.putBoolean(c2('uglg'), false); an(e, 'lagl', b.a || 118); an(e, 'Lald', b.alt || 32); pc(e, 'srgR', b.depth); px(e, 'blur', b.size); e.putEnumerated(c2('bvlD'), c2('BESs'), c2('In  ')); e.putObject(c2('TrnS'), c2('ShpC'), contour('g', b.gloss || [[0, 0], [255, 255]])); e.putBoolean(s2('antialiasGloss'), true); px(e, 'Sftn', b.soft || 0); e.putBoolean(s2('useShape'), false); e.putBoolean(s2('useTexture'), false); fxs.putObject(c2('ebbl'), c2('ebbl'), e); }
  if (o.satin) { e = new ActionDescriptor(); e.putBoolean(c2('enab'), true); mode(e, 'Md  ', o.satin.m); e.putObject(c2('Clr '), c2('RGBC'), rgb(o.satin.c)); e.putBoolean(c2('AntA'), true); e.putBoolean(c2('Invr'), true); pc(e, 'Opct', o.satin.o); an(e, 'lagl', o.satin.a); px(e, 'Dstn', o.satin.d); px(e, 'blur', o.satin.b); e.putObject(c2('MpgS'), c2('ShpC'), contour('s', [[0, 0], [128, 255], [255, 0]])); fxs.putObject(c2('ChFX'), c2('ChFX'), e); }
  if (o.grad) { e = new ActionDescriptor(); e.putBoolean(c2('enab'), true); mode(e, 'Md  ', o.grad.m || 'Nrml'); pc(e, 'Opct', o.grad.o || 100); e.putObject(c2('Grad'), c2('Grdn'), gradient(o.grad.stops)); an(e, 'Angl', o.grad.a || 90); e.putEnumerated(c2('Type'), c2('GrdT'), c2('Lnr ')); e.putBoolean(c2('Rvrs'), false); e.putBoolean(c2('Algn'), true); pc(e, 'Scl ', 100); fxs.putObject(c2('GrFl'), c2('GrFl'), e); }
  if (o.stroke) { e = new ActionDescriptor(); e.putBoolean(c2('enab'), true); e.putEnumerated(c2('Styl'), c2('FStl'), c2('OutF')); e.putEnumerated(c2('PntT'), c2('FrFl'), c2('SClr')); mode(e, 'Md  ', 'Nrml'); pc(e, 'Opct', o.stroke.o || 100); px(e, 'Sz  ', o.stroke.w); e.putObject(c2('Clr '), c2('RGBC'), rgb(o.stroke.c)); fxs.putObject(c2('FrFX'), c2('FrFX'), e); }
  var r = new ActionReference(); r.putProperty(c2('Prpr'), c2('Lefx')); r.putEnumerated(c2('Lyr '), c2('Ordn'), c2('Trgt')); var d = new ActionDescriptor(); d.putReference(c2('null'), r); d.putObject(c2('T   '), c2('Lefx'), fxs); executeAction(c2('setd'), d, DialogModes.NO); }
// worn gold, k = size of the letters compared to 170 points
var GLOSS = [[0, 0], [62, 150], [118, 88], [176, 235], [218, 170], [255, 255]];
function gold(k, dark) { fx({ stroke: { w: Math.max(1, Math.round(3 * k)), c: '1d0f05', o: 100 }, drop: { o: 88, a: 104, d: 7 * k, b: 16 * k, s: 12, c: '050301' },
  bevel: { hard: true, hc: 'fff3c4', ho: 92, sc: '3a1a04', so: 82, depth: 210, size: 11 * k, soft: 1.2 * k, a: 118, alt: 34, gloss: GLOSS },
  inner: { c: 'ffe7a0', m: 'Scrn', o: 38, a: 90, d: 2 * k, b: 4 * k }, satin: { m: 'Ovrl', c: 'fff0b8', o: 26, a: 20, d: 14 * k, b: 16 * k },
  grad: { stops: dark ? [[0, '4e2c0c'], [38, '8f6122'], [52, 'c89a45'], [66, '7e5219'], [100, 'd6ae5c']] : [[0, '8a520f'], [30, 'd79a34'], [47, 'ffe9a6'], [53, 'b87722'], [74, 'eebf5a'], [100, 'fff2c0']] } }); }
// A picture as a new layer: file, place, width (height follows)
function bring(doc, file, x, y, w, name) { var f = app.open(new File(file)); if (f.mode != DocumentMode.RGB) f.changeMode(ChangeMode.RGB); var l = f.activeLayer; if (l.isBackgroundLayer) l.isBackgroundLayer = false; var fw = f.width.as('px'), fh = f.height.as('px'); if (w && w != fw) f.resizeImage(UnitValue(w, 'px'), UnitValue(Math.round(fh * w / fw), 'px'), 72, ResampleMethod.BICUBICSHARPER);
  // keep the empty edge: two faint pixels would be lost, so the place is worked out from the bounds
  var b = l.bounds, ox = b[0].as('px'), oy = b[1].as('px'); var n = l.duplicate(doc, ElementPlacement.PLACEATBEGINNING); f.close(SaveOptions.DONOTSAVECHANGES); app.activeDocument = doc; doc.activeLayer = n; n.name = name; b = n.bounds; n.translate(UnitValue(x + ox - b[0].as('px'), 'px'), UnitValue(y + oy - b[1].as('px'), 'px')); return n; }
function png(doc, file) { var o = new PNGSaveOptions(); o.compression = 6; o.interlaced = false; doc.saveAs(new File(file), o, true, Extension.LOWERCASE); }
function own(w, h, name) { return app.documents.add(UnitValue(w, 'px'), UnitValue(h, 'px'), 72, 'oot26-' + name, NewDocumentMode.RGB, DocumentFill.TRANSPARENT); }
var D = "@OUT@/", log = [], t0 = new Date().getTime(); function did(n) { log.push(n + " " + Math.round((new Date().getTime() - t0) / 100) / 10 + " s"); }
var units = app.preferences.rulerUnits; app.preferences.rulerUnits = Units.PIXELS; var made = [];
function solid(r, g, b) { var c = new SolidColor(); c.rgb.red = r; c.rgb.green = g; c.rgb.blue = b; return c; }
function fresh(doc, name) { var l = doc.artLayers.add(); l.name = name; return l; }
function ellipse(doc, x, y, w, h, feather) { var d = new ActionDescriptor(), r = new ActionReference(), e = new ActionDescriptor(); r.putProperty(c2('Chnl'), c2('fsel')); d.putReference(c2('null'), r); px(e, 'Top ', y); px(e, 'Left', x); px(e, 'Btom', y + h); px(e, 'Rght', x + w); d.putObject(c2('T   '), c2('Elps'), e); d.putBoolean(c2('AntA'), true); executeAction(c2('setd'), d, DialogModes.NO); if (feather) doc.selection.feather(feather); }
function fill(doc, c, o) { doc.selection.fill(c, ColorBlendMode.NORMAL, o || 100); doc.selection.deselect(); }
// a small four pointed star of light
function sparkle(doc, x, y, r, o) { var l = fresh(doc, "sparkle"), k = r * .07; for (var n = 0; n < 2; n++) { var q = n ? r * .45 : r, m = n ? k * .9 : k, a = n ? Math.PI / 4 : 0, p = []; for (var i = 0; i < 8; i++) { var u = i % 2 ? m : q, w = a + i * Math.PI / 4; p.push([x + u * Math.cos(w), y + u * Math.sin(w)]); } doc.selection.select(p, SelectionType.REPLACE, 0, true); fill(doc, solid(255, 255, 255)); }
  l.applyGaussianBlur(Math.max(.4, r * .012)); fx({ glow: { o: 80, c: 'eaffd8', b: Math.max(2, r * .45) } }); l.opacity = o || 100; return l; }
function only(doc, names) { for (var i = 0; i < doc.artLayers.length; i++) { var l = doc.artLayers[i], on = false; for (var k = 0; k < names.length; k++) if (l.name.indexOf(names[k]) == 0) on = true; l.visible = on; } }
try {
// --- Watch with the green gem inside
function watch(doc, x, y, w, gem) { var k = w / 1000, cx = x + 500 * k, cy = y + 540 * k, r = 226 * k, l;
  l = fresh(doc, "watch face"); ellipse(doc, cx - r, cy - r, 2 * r, 2 * r, 0); fill(doc, solid(8, 24, 17)); l.opacity = 94; fx({ inner: { c: '000000', o: 92, a: 110, d: 12 * k, b: 60 * k } });
  l = fresh(doc, "watch light"); ellipse(doc, cx - r * .62, cy - r * .62, r * 1.24, r * 1.24, 60 * k); fill(doc, solid(46, 210, 96), 52); l.blendMode = BlendMode.SCREEN;
  l = bring(doc, D + "gem0.png", cx - 78 * k, cy - 130 * k, Math.round(156 * k), "watch gem"); l.adjustCurves([[0, 0], [70, 52], [180, 206], [255, 255]]); fx({ glow: { o: 70, c: '5cff8a', b: 46 * k }, drop: { o: 80, a: 100, d: 8 * k, b: 14 * k } });
  l = bring(doc, D + "emblem.png", x, y, w, "watch gold"); gold(1.55 * k); 
  l = fresh(doc, "watch glass"); ellipse(doc, cx - r * .80, cy - r * .92, r * 1.60, r * 1.02, 26 * k); fill(doc, solid(255, 255, 255), 13); l.blendMode = BlendMode.SCREEN;
  l = sparkle(doc, cx - 34 * k, cy - 84 * k, 60 * k); l.name = "watch sparkle"; }
var b = own(1920, 600, "banner"); made.push(b); var first = b.activeLayer;
var f = bring(b, D + "forest.png", 0, 0, 1920, "wood"); f.adjustCurves([[0, 0], [60, 38], [140, 138], [225, 242], [255, 255]]); f.adjustColorBalance([-4, 4, 0], [-10, 8, -14], [6, 4, -10], true); f.applyUnSharpMask(70, 1.2, 2);
var v = fresh(b, "wood shade left"); b.selection.select([[-200, -200], [900, -200], [640, 800], [-200, 800]], SelectionType.REPLACE, 0, true); b.selection.feather(230); fill(b, solid(3, 12, 8), 66);
v = fresh(b, "wood shade right"); b.selection.select([[860, 150], [1900, 150], [1900, 470], [860, 470]], SelectionType.REPLACE, 0, true); b.selection.feather(120); fill(b, solid(46, 78, 40), 62); v.blendMode = BlendMode.MULTIPLY;
v = fresh(b, "wood edge"); b.selection.selectAll(); b.selection.selectBorder(200); b.selection.feather(90); fill(b, solid(0, 5, 3), 62); did("forest");
watch(b, 24, 0, 580); did("watch");
var l = bring(b, D + "title.png", 578, 168, 1290, "title"); gold(.70); did("title");
l = bring(b, D + "divider.png", 810, 296, 826, "line ornament"); gold(.42);
l = bring(b, D + "gem0.png", 1211, 322, 24, "line gem"); fx({ glow: { o: 75, c: '5cff8a', b: 12 } });
l = bring(b, D + "line.png", 640, 402, 1166, "line text"); fx({ grad: { stops: [[0, 'dccb9a'], [100, 'fffaea']] }, drop: { o: 95, a: 100, d: 2, b: 9, s: 30 } }); did("line");
// frame corners
var ps = [[0, 0, 0, 0], [1, 0, 1920 - 150, 0], [0, 1, 0, 600 - 150], [1, 1, 1920 - 150, 600 - 150]];
for (var i = 0; i < 4; i++) { l = bring(b, D + "corner.png", 0, 0, 150, "frame " + i); var q = l.bounds; if (ps[i][0]) l.resize(-100, 100, AnchorPosition.MIDDLECENTER); if (ps[i][1]) l.resize(100, -100, AnchorPosition.MIDDLECENTER); var x0 = q[0].as('px'), x1 = q[2].as('px'), n = l.bounds; l.translate(ps[i][0] ? 1920 - x0 - n[2].as('px') : x0 - n[0].as('px'), ps[i][1] ? 600 - q[1].as('px') - n[3].as('px') : q[1].as('px') - n[1].as('px')); gold(.40); }
first.remove(); did("frame");
png(b, D + "p-banner.png");
only(b, ["wood"]); png(b, D + "l-forest.png"); only(b, ["watch"]); png(b, D + "l-watch.png"); only(b, ["title"]); png(b, D + "l-title.png"); only(b, ["line"]); png(b, D + "l-line.png"); only(b, ["frame"]); png(b, D + "l-frame.png");
only(b, ["wood", "watch", "title", "line", "frame"]); b.saveAs(new File(D + "banner.psd"), new PhotoshopSaveOptions(), true); did("banner saved");
// --- Emblem alone
var e = own(1024, 1024, "emblem"); made.push(e); first = e.activeLayer; watch(e, 12, -10, 1000); first.remove(); png(e, D + "p-emblem.png"); did("emblem");
// --- Parts of the settings page
var t = own(900, 144, "title"); made.push(t); first = t.activeLayer; bring(t, D + "small.png", 6, 33, 888, "title"); gold(.60); first.remove(); png(t, D + "p-title.png");
for (i = 1; i < 4; i += 2) { var c = own(150, 150, "corner"); made.push(c); first = c.activeLayer; l = bring(c, D + "corner.png", 0, 0, 150, "corner"); l.resize(-100, i > 1 ? -100 : 100, AnchorPosition.MIDDLECENTER); n = l.bounds; l.translate(141 - n[2].as('px'), i > 1 ? 141 - n[3].as('px') : 9 - n[1].as('px')); gold(.40); first.remove(); png(c, D + "p-corner" + i + ".png"); }
for (i = 0; i < 3; i++) { var g = own(468, 780, "gem"); made.push(g); first = g.activeLayer; l = bring(g, D + "gem" + i + ".png", 0, 0, 468, "gem"); l.adjustCurves([[0, 0], [64, 46], [170, 194], [255, 255]]); l.applyUnSharpMask(60, 2, 2); first.remove(); g.resizeImage(UnitValue(144, 'px'), UnitValue(240, 'px'), 72, ResampleMethod.BICUBICSHARPER); sparkle(g, 47, 62, 30, 92); png(g, D + "p-gem" + i + ".png"); }
did("parts");
} catch (x) { log.push("ERROR line " + x.line + ": " + x.message); }
for (i = made.length - 1; i >= 0; i--) try { made[i].close(SaveOptions.DONOTSAVECHANGES); } catch (x) {}
app.preferences.rulerUnits = units; log.push("open documents: " + app.documents.length); return log.join("\n");
})();
