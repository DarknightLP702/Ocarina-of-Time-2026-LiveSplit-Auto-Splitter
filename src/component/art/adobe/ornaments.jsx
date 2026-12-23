// OoT26 Autosplitter. Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only
// Illustrator: draws the watch, the vines and the lettering (ornaments.ai) and saves them as PNG. @OUT@ = working folder
Ornaments, emblem and lettering of the autosplitter, drawn from scratch
(function () {
var OUT = "@OUT@";
// only what this script left open itself
for (var d = app.documents.length - 1; d >= 0; d--) { var old = app.documents[d], mine = false; try { old.layers.getByName("emblem"); mine = true; } catch (x) {} if (mine) old.close(SaveOptions.DONOTSAVECHANGES); }
app.userInteractionLevel = UserInteractionLevel.DONTDISPLAYALERTS;
var doc = app.documents.add(DocumentColorSpace.RGB, 2000, 2000);
var ink = new RGBColor(); ink.red = ink.green = ink.blue = 255;
function layer(n) { var l = doc.layers.add(); l.name = n; return l; }
// closed smooth path through points
function shape(l, pts, smooth) {
  var p = l.pathItems.add(); p.setEntirePath(pts); p.closed = true; p.stroked = false; p.filled = true; p.fillColor = ink;
  if (smooth) for (var i = 0; i < pts.length; i++) { var a = pts[(i + pts.length - 1) % pts.length], b = pts[(i + 1) % pts.length], q = pts[i], dx = (b[0] - a[0]) / 6, dy = (b[1] - a[1]) / 6;
    var t = p.pathPoints[i]; t.leftDirection = [q[0] - dx, q[1] - dy]; t.rightDirection = [q[0] + dx, q[1] + dy]; }
  return p; }
// a stem along a curve f(t) with width w(t)
function stem(l, f, w, n) {
  var a = [], b = []; for (var i = 0; i <= n; i++) { var t = i / n, q = f(t), r = f(Math.min(1, t + .001)), s = f(Math.max(0, t - .001)), dx = r[0] - s[0], dy = r[1] - s[1], k = Math.sqrt(dx * dx + dy * dy) || 1, h = w(t) / 2;
    a.push([q[0] - dy / k * h, q[1] + dx / k * h]); b.unshift([q[0] + dy / k * h, q[1] - dx / k * h]); }
  return shape(l, a.concat(b), true); }
// leaf from a point, direction in degrees, length, belly, bend
function leaf(l, x, y, dir, len, wide, bend) {
  var c = Math.cos(dir * Math.PI / 180), s = Math.sin(dir * Math.PI / 180), up = [], dn = [], n = 10;
  for (var i = 0; i <= n; i++) { var t = i / n, h = wide * Math.pow(Math.sin(Math.PI * Math.pow(t, .72)), 1.15) , m = bend * t * t, u = t * len;
    var f = function (v) { return [x + u * c - (m + v) * s, y + u * s + (m + v) * c]; }; up.push(f(h)); if (i > 0 && i < n) dn.unshift(f(-h * .82)); }
  return shape(l, up.concat(dn), true); }
// scroll: a run that ends in a spiral. from (x,y), direction, length of the run, radius, turn = +1/-1
function scroll(l, x, y, dir, run, R, turn, w0, turns) {
  var a0 = dir * Math.PI / 180, c = Math.cos(a0), s = Math.sin(a0), pts = [];
  var T = turns * 2 * Math.PI, L1 = run, f = function (t) {
    var k = L1 / (L1 + R * T * .55); 
    if (t < k) { var u = t / k * L1; var sag = -turn * Math.sin(Math.PI * t / k) * run * .10; return [x + u * c - sag * s, y + u * s + sag * c]; }
    var v = (t - k) / (1 - k), a = v * T, r = R * Math.pow(1 - v * .86, 1.25), ox = L1, oy = turn * R; // spiral about (L1, turn*R)
    var px = ox + r * Math.sin(a), py = oy - turn * r * Math.cos(a); return [x + px * c - py * s, y + px * s + py * c]; };
  stem(l, f, function (t) { return w0 * (t < .12 ? .35 + t / .12 * .65 : 1) * (1 - .55 * t); }, 64);
  var e = f(1); var d = l.pathItems.ellipse(e[1] + w0 * .62, e[0] - w0 * .62, w0 * 1.24, w0 * 1.24); d.stroked = false; d.filled = true; d.fillColor = ink; return f; }

// 1) corner: 400 x 400, the corner is at the upper left (0, 0)
var co = layer("corner");
scroll(co, 40, -40, 0, 170, 46, -1, 15, 1.35); scroll(co, 40, -40, -90, 170, 46, 1, 15, 1.35);
leaf(co, 34, -34, -45, 118, 19, 0); leaf(co, 70, -44, -22, 78, 11, 8); leaf(co, 44, -70, -68, 78, 11, -8);
leaf(co, 150, -36, 22, 62, 9, -8); leaf(co, 36, -150, -112, 62, 9, 8); leaf(co, 200, -37, 10, 128, 11, -16); leaf(co, 37, -200, -100, 128, 11, 16);

// 2) divider: 1400 x 160, middle at (700, -80)
var di = layer("divider");
for (var z = -1; z <= 1; z += 2) { (function (z) { var g = di.groupItems.add(), M = 0;
  scroll(g, 60, 0, 0, 200, 30, -1, 11, 1.3); scroll(g, 150, 4, 4, 210, 24, 1, 9, 1.3); 
  leaf(g, 262, 0, 6, 120, 9, 6); leaf(g, 370, 6, -4, 170, 7, -6); leaf(g, 110, 2, 38, 60, 9, -8); leaf(g, 190, -2, -36, 56, 8, 8); leaf(g, 320, 10, 30, 48, 7, -6);
  stem(g, function (t) { return [420 + 250 * t, 6 - 6 * t]; }, function (t) { return 5 * (1 - t) + .8; }, 8);
  var b = g.pathItems.add(); b.setEntirePath([[34, 0], [48, 9], [62, 0], [48, -9]]); b.closed = true; b.filled = true; b.stroked = false; b.fillColor = ink;
  if (z < 0) g.resize(-100, 100, true, true, true, true, 100, Transformation.DOCUMENTORIGIN); g.translate(700, -80); })(z); }

// 3) emblem: 1000 x 1000, middle of the watch at (500, -540)
var CX = 500, CY = -540;
function ring(l, r, w) { var c = l.compoundPathItems.add(); var a = c.pathItems.ellipse(CY + r, CX - r, 2 * r, 2 * r), b = c.pathItems.ellipse(CY + r - w, CX - r + w, 2 * (r - w), 2 * (r - w)); a.filled = true; a.fillColor = ink; a.stroked = false; a.polarity = PolarityValues.POSITIVE; b.polarity = PolarityValues.NEGATIVE; }
var em = layer("emblem");
ring(em, 270, 46); ring(em, 206, 9);
for (var i = 0; i < 60; i++) { if (i % 5) continue; var a = i * 6 * Math.PI / 180, big = i % 15 == 0, r0 = 196, r1 = big ? 158 : 174, h = big ? 8 : 4.5, c = Math.cos(a), s = Math.sin(a);
  shape(em, [[CX + r0 * c - h * s, CY + r0 * s + h * c], [CX + r0 * c + h * s, CY + r0 * s - h * c], [CX + r1 * c + h * .35 * s, CY + r1 * s - h * .35 * c], [CX + r1 * c - h * .35 * s, CY + r1 * s + h * .35 * c]], false); }
// crown and knobs
shape(em, [[CX - 26, CY + 262], [CX - 26, CY + 312], [CX - 52, CY + 320], [CX - 58, CY + 372], [CX - 36, CY + 388], [CX + 36, CY + 388], [CX + 58, CY + 372], [CX + 52, CY + 320], [CX + 26, CY + 312], [CX + 26, CY + 262]], false);
for (z = -1; z <= 1; z += 2) { var g = em.groupItems.add(); shape(g, [[-17, 260], [-17, 296], [-32, 302], [-32, 332], [32, 332], [32, 302], [17, 296], [17, 260]], false); g.rotate(-z * 38, true, true, true, true, Transformation.DOCUMENTORIGIN); g.translate(CX, CY); }
// leaves at both sides, like a wreath
for (z = -1; z <= 1; z += 2) { var w = em.groupItems.add(), R = 338;
  stem(w, function (t) { var a = (-84 + 108 * t) * Math.PI / 180, r = R + 10 * Math.sin(t * 3); return [r * Math.cos(a), r * Math.sin(a)]; }, function (t) { return 13 * (1 - t * .75); }, 30);
  for (var k = 0; k < 9; k++) { var t = k / 8.4, an = -72 + 94 * t, ar = an * Math.PI / 180, len = 104 - 40 * t; leaf(w, R * Math.cos(ar), R * Math.sin(ar), an + 90 - 42, len, 17 - 6 * t, 10); leaf(w, (R - 2) * Math.cos(ar), (R - 2) * Math.sin(ar), an + 90 + 34, len * .62, 11 - 4 * t, -6); }
  leaf(w, (R + 1) * Math.cos(23 * Math.PI / 180), (R + 1) * Math.sin(23 * Math.PI / 180), 106, 78, 11, 8);
  if (z < 0) w.resize(-100, 100, true, true, true, true, 100, Transformation.DOCUMENTORIGIN); w.translate(CX, CY); }

// 4) lettering, as outlines
function text(name, s, font, size, track) { var l = layer(name), t = l.textFrames.add(); t.contents = s; t.textRange.characterAttributes.textFont = app.textFonts.getByName(font); t.textRange.characterAttributes.size = size; t.textRange.characterAttributes.tracking = track; t.textRange.characterAttributes.fillColor = ink; var o = t.createOutline(); o.position = [100, -100]; return o; }
function heavier(o, w) { for (var i = 0; i < o.pageItems.length; i++) { var q = o.pageItems[i]; if (q.typename == "GroupItem") heavier(q, w); else if (q.typename == "CompoundPathItem") { q.pathItems[0].stroked = true; q.pathItems[0].strokeColor = ink; q.pathItems[0].strokeWidth = w; q.pathItems[0].strokeJoin = StrokeJoin.MITERENDJOIN; } else { q.stroked = true; q.strokeColor = ink; q.strokeWidth = w; q.strokeJoin = StrokeJoin.MITERENDJOIN; } } }
heavier(text("title", "OoT26 Autosplitter", "TrajanPro3-Regular", 170, 25), 5);
heavier(text("small", "OoT26 Autosplitter", "TrajanPro3-Regular", 170, 25), 10);
heavier(text("line", "Starts and splits your LiveSplit timer by watching the game", "TrajanPro3-Regular", 50, 45), 1.2);

function size(l) { var b = null; for (var i = 0; i < l.pageItems.length; i++) { var v = l.pageItems[i].geometricBounds; if (!b) b = [v[0], v[1], v[2], v[3]]; else b = [Math.min(b[0], v[0]), Math.max(b[1], v[1]), Math.max(b[2], v[2]), Math.min(b[3], v[3])]; } return b; }
var log = [], names = { corner: [0, 0, 400, -400], divider: [0, 0, 1400, -160], emblem: [0, 0, 1000, -1000], title: null, small: null, line: null };
for (var n in names) { var b = names[n]; if (!b) { b = size(doc.layers.getByName(n)); b = [Math.floor(b[0]) - 20, Math.ceil(b[1]) + 20, Math.ceil(b[2]) + 20, Math.floor(b[3]) - 20]; }
  for (i = 0; i < doc.layers.length; i++) doc.layers[i].visible = doc.layers[i].name == n;
  doc.artboards[0].artboardRect = b; var o = new ExportOptionsPNG24(); o.artBoardClipping = true; o.transparency = true; o.antiAliasing = true; o.horizontalScale = o.verticalScale = 200;
  doc.exportFile(new File(OUT + "/" + n + ".png"), ExportType.PNG24, o); log.push(n + " " + b.join(",")); }
for (i = 0; i < doc.layers.length; i++) doc.layers[i].visible = true;
doc.saveAs(new File(OUT + "/ornaments.ai")); doc.close(SaveOptions.DONOTSAVECHANGES);
return log.join("\n");
})();
