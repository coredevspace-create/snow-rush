// Photographie chaque élément de Tools/UiArt/build/art.html en PNG transparent (voir make_ui_art.py).
//   node Tools/UiArt/render.js [filtre]
const path = require('path');
const fs = require('fs');
const { chromium } = require('playwright');

(async () => {
  const root = path.resolve(__dirname, '..', '..');
  const page_url = 'file://' + path.join(__dirname, 'build', 'art.html');
  const filter = process.argv[2] || '';
  const browser = await chromium.launch();
  const page = await browser.newPage({ deviceScaleFactor: 1 });
  await page.goto(page_url);
  await page.evaluate(() => document.fonts.ready);
  await page.waitForTimeout(300);
  const assets = await page.$$('.asset');
  let count = 0;
  for (const el of assets) {
    const out = await el.getAttribute('data-out');
    if (filter && !out.includes(filter)) continue;
    const file = path.join(root, out);
    fs.mkdirSync(path.dirname(file), { recursive: true });
    await el.screenshot({ path: file, omitBackground: true });
    count++;
  }
  await browser.close();
  console.log(`${count} PNG écrits`);
})();
