// OoT26 Autosplitter. Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only
// After Effects: the moving banner from the layers of gold.jsx, a loop of four seconds. @OUT@ = working folder
(function () { var D = "@OUT@/", r = [], T = 4, FPS = 15, W = 1920, H = 600, SUN = [1490, 90];
function say() { var f = new File(D + "anim.txt"); f.encoding = "UTF-8"; f.open("w"); f.write(r.join("\n")); f.close(); }
try {
app.beginSuppressDialogs(); app.project.close(CloseOptions.DO_NOT_SAVE_CHANGES); app.newProject(); var P = app.project, c = P.items.addComp("banner", W, H, 1, T, FPS);
function add(n) { var f = new File(D + n + ".png"); if (!f.exists) { r.push("missing " + n); return null; } var l = c.layers.add(P.importFile(new ImportOptions(f))); l.name = n; return l; }
function fx(l, m) { return l.property("ADBE Effect Parade").addProperty(m); }
var tr = function (l, m) { return l.property("ADBE Transform Group").property(m); }, wave = function (n, p) { return "Math.sin((time/" + T + "*" + n + "+" + p + ")*2*Math.PI)"; };
var e, l, base = add("l-forest") || add("forest");
// Shafts of light: the bright parts of the forest pulled away from the sun, broken up by slowly changing noise
var m = c.layers.addSolid([1, 1, 1], "noise", W, H, 1); e = fx(m, "ADBE Fractal Noise"); e.property(4).setValue(260); e.property(5).setValue(-20); e.property(9).setValue(0); e.property(11).setValue(60); e.property(12).setValue(60); e.property(26).setValue(1); e.property(24).setValuesAtTimes([0, T], [0, 360]);
m.blendingMode = BlendingMode.MULTIPLY; var pre = c.layers.precompose([base.index, m.index], "rays", true), rays = c.layer("rays"); 
base = add("l-forest") || add("forest"); base.moveToEnd();

e = fx(rays, "CC Light Burst 2.5"); e.property(1).setValue(SUN); e.property(2).setValue(110); e.property(3).setValue(72); e = fx(rays, "ADBE Gaussian Blur 2"); e.property(1).setValue(5); 
rays.blendingMode = BlendingMode.SCREEN; tr(rays, "ADBE Opacity").setValue(20);
// Mist over the ground
m = c.layers.addSolid([1, 1, 1], "mist", W, H, 1); e = fx(m, "ADBE Fractal Noise"); e.property(1).setValue(1); e.property(4).setValue(140); e.property(5).setValue(-28); e.property(9).setValue(0); e.property(11).setValue(520); e.property(12).setValue(130); e.property(16).setValue(4); e.property(26).setValue(1); e.property(24).setValuesAtTimes([0, T], [0, 360]);
e = fx(m, "ADBE Tint"); e.property(1).setValue([0, 0, 0]); e.property(2).setValue([.66, .86, .62]); m.blendingMode = BlendingMode.SCREEN; tr(m, "ADBE Opacity").setValue(34);
var k = m.property("ADBE Mask Parade").addProperty("ADBE Mask Atom"), s = new Shape(); s.vertices = [[-300, 330], [2200, 300], [2200, 900], [-300, 900]]; s.closed = true; k.property("ADBE Mask Shape").setValue(s); k.property("ADBE Mask Feather").setValue([240, 240]);
// Fireflies: every one on its own closed path, so the loop has no seam
var seed = 7; function rnd() { seed = (seed * 16807) % 2147483647; return seed / 2147483647; }
function fly(i, front) { var z = rnd(), d = Math.round(front ? 10 + z * 12 : 5 + z * 7), n = d * 6, l = c.layers.addSolid(rnd() < .75 ? [.93, 1, .52] : [.70, 1, .60], "fly " + i, n, n, 1);
  var mk = function (R, f) { var a = l.property("ADBE Mask Parade").addProperty("ADBE Mask Atom"), s = new Shape(), q = n / 2, t = R * .5523; s.vertices = [[q, q - R], [q + R, q], [q, q + R], [q - R, q]]; s.inTangents = [[-t, 0], [0, -t], [t, 0], [0, t]]; s.outTangents = [[t, 0], [0, t], [-t, 0], [0, -t]]; s.closed = true; a.property("ADBE Mask Shape").setValue(s); a.property("ADBE Mask Feather").setValue([f, f]); return a; };
  mk(d * .30, d * .28); var h = mk(d * 1.25, d * 2.2); h.property("ADBE Mask Opacity").setValue(38);
  var x = Math.round(rnd() * W), y = Math.round(70 + rnd() * (H - 110)), a = 12 + rnd() * 34, b = 8 + rnd() * 26, p = rnd().toFixed(3), q = rnd().toFixed(3), o = rnd().toFixed(3), f2 = rnd() < .5 ? 1 : 2;
  tr(l, "ADBE Position").expression = "[" + x + "+" + a.toFixed(1) + "*" + wave(1, p) + "+" + (a * .35).toFixed(1) + "*" + wave(2, q) + "," + y + "+" + b.toFixed(1) + "*" + wave(1, q) + "+" + (b * .4).toFixed(1) + "*" + wave(2, p) + "]";
  tr(l, "ADBE Opacity").expression = "Math.max(0,55+45*" + wave(f2, o) + ")"; l.blendingMode = BlendingMode.ADD; }
// A soft light, brightest in its middle
function light(name, x, y, R, soft, col, op) { var n = Math.round((R + soft) * 2 + 40), g = c.layers.addSolid(col, name, n, n, 1), a = g.property("ADBE Mask Parade").addProperty("ADBE Mask Atom"), q = n / 2, t = R * .5523, s = new Shape(); s.vertices = [[q, q - R], [q + R, q], [q, q + R], [q - R, q]]; s.inTangents = [[-t, 0], [0, -t], [t, 0], [0, t]]; s.outTangents = [[t, 0], [0, t], [-t, 0], [0, -t]]; s.closed = true; a.property("ADBE Mask Shape").setValue(s); a.property("ADBE Mask Feather").setValue([soft, soft]); tr(g, "ADBE Position").setValue([x, y]); g.blendingMode = BlendingMode.SCREEN; tr(g, "ADBE Opacity").expression = op; }
light("sun wide", 1410, 40, 170, 330, [.80, .82, .36], "40+5*" + wave(1, .2)); light("sun", 1440, 60, 70, 200, [1, .95, .72], "58+8*" + wave(1, .2));
for (var i = 0; i < 26; i++) fly(i, false);
if (add("l-frame")) r.push("frame");
var w = add("l-watch"); if (w) { var g = c.layers.addSolid([.30, 1, .52], "gem light", 460, 460, 1); var a = g.property("ADBE Mask Parade").addProperty("ADBE Mask Atom"), q = 230, R = 70, t = R * .5523; s = new Shape(); s.vertices = [[q, q - R], [q + R, q], [q, q + R], [q - R, q]]; s.inTangents = [[-t, 0], [0, -t], [t, 0], [0, t]]; s.outTangents = [[t, 0], [0, t], [-t, 0], [0, -t]]; s.closed = true; a.property("ADBE Mask Shape").setValue(s); a.property("ADBE Mask Feather").setValue([210, 210]); tr(g, "ADBE Position").setValue([314, 313]); g.blendingMode = BlendingMode.SCREEN; tr(g, "ADBE Opacity").expression = "34+30*" + wave(2, 0); }
// Light runs over the watch first, then over the letters
function sweep(l, from, to, a, b, y, wide, power) { if (!l) return; var e = fx(l, "CC Light Sweep"); e.property(2).setValue(-24); e.property(4).setValue(wide); e.property(5).setValue(power); e.property(6).setValue(power * 1.6); e.property(7).setValue(3); e.property(8).setValue([1, .97, .82]); e.property(1).setValuesAtTimes([0, a, b, T], [[from, y], [from, y], [to, y], [to, y]]); }
sweep(w, -300, 1100, .3, 1.5, 300, 70, 34); add("l-line"); sweep(add("l-title"), 100, 2500, .8, 2.9, 220, 80, 40);
for (i = 26; i < 33; i++) fly(i, true);

var q0 = P.renderQueue.items.add(c), om = q0.outputModule(1), pick = ""; for (i = 0; i < om.templates.length; i++) if (/^(lossless|verlustfrei)$/i.test(om.templates[i])) pick = om.templates[i]; r.push("templates: " + om.templates.join(", ")); if (pick) om.applyTemplate(pick);
var old = new File(D + "banner.avi"); if (old.exists) old.remove(); om.file = old; P.save(new File(D + "banner.aep")); r.push("queued, status " + q0.status);
} catch (x) { r.push("ERROR line " + x.line + ": " + x.message); }
say(); app.project.close(CloseOptions.DO_NOT_SAVE_CHANGES); })();
