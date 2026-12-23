# Pictures made with Illustrator, Photoshop and After Effects

Only needed to change the look; the finished pictures are in `src/component/art` and `docs/images`. Nothing here comes from
the game. The photographs (wood, forest) are from [Poly Haven](https://polyhaven.com) (CC0).

All steps use one working folder. In the scripts, `@OUT@` stands for its path with forward slashes: replace it first.

1. Render `menu.html` with Edge (see the note in its head): `?menu` as `menu.png`, `?menu&alpha` as `menu-alpha.png`,
   `?forest` as `forest.png`, `?gems` and `?gems&alpha`. Cut the three gems out of the last two as `gem0.png` (green),
   `gem1.png` (amber) and `gem2.png` (grey), 468x780 each, at 10, 510 and 1010 from the left and 10 from the top, with the
   grey picture as transparency.
2. Illustrator: `ornaments.jsx` draws the watch, vines and lettering (`ornaments.ai`) and saves them as PNG. Font: Trajan
   Pro 3, only as a picture.
3. Photoshop: `gold.jsx` gives them their gold and saves the banner (`p-banner.png`, `banner.psd`), its layers (`l-*.png`) and
   the parts of the settings page (`p-*.png`).
4. `atlas.ps1 -Dir <working folder>` puts the parts into the menu picture. Save `m-colours.png` as `menu.jpg` and `m-cover.png` as
   grey `menu-alpha.png`.
5. After Effects: `banner.jsx` builds the moving banner and saves `banner.aep` with a waiting render job. Render it with
   `aerender`, then turn the video into `docs/images/banner.webp` (1280 pixels wide). `banner.jpg` is one picture of it.
