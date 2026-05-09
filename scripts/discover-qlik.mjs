/**
 * Qlik Dashboard Discovery Script
 *
 * Opens the SkillSelect EOI Qlik dashboard in a VISIBLE browser,
 * waits for it to fully render, then dumps all interactive elements,
 * takes screenshots at each step, and attempts to find the data
 * export flow.
 *
 * Usage:
 *   cd immi-rank/scripts
 *   npm install playwright
 *   npx playwright install chromium
 *   node discover-qlik.mjs
 *
 * Output:
 *   ./discovery/              — screenshots + element dumps
 *   ./discovery/download/     — downloaded Excel file (if found)
 */

import { chromium } from 'playwright';
import { mkdirSync, writeFileSync } from 'fs';
import { join } from 'path';

const QLIK_URL =
  'https://api.dynamic.reports.employment.gov.au/anonap/extensions/' +
  'hSKLS02_SkillSelect_EOI_Data/hSKLS02_SkillSelect_EOI_Data.html';

const OUT_DIR = join(import.meta.dirname, 'discovery');
const DOWNLOAD_DIR = join(OUT_DIR, 'download');
mkdirSync(OUT_DIR, { recursive: true });
mkdirSync(DOWNLOAD_DIR, { recursive: true });

function log(msg) {
  console.log(`[${new Date().toISOString().slice(11, 19)}] ${msg}`);
}

async function dumpElements(page, label) {
  log(`Dumping elements: ${label}`);

  const elements = await page.evaluate(() => {
    const results = [];

    // All buttons
    document.querySelectorAll('button').forEach((el, i) => {
      results.push({
        type: 'button',
        index: i,
        text: el.textContent?.trim().slice(0, 100),
        ariaLabel: el.getAttribute('aria-label'),
        title: el.getAttribute('title'),
        className: el.className?.slice(0, 200),
        id: el.id,
        dataAttrs: Object.fromEntries(
          [...el.attributes].filter(a => a.name.startsWith('data-')).map(a => [a.name, a.value])
        ),
        visible: el.offsetParent !== null,
        tag: 'button',
      });
    });

    // All anchors
    document.querySelectorAll('a').forEach((el, i) => {
      results.push({
        type: 'link',
        index: i,
        text: el.textContent?.trim().slice(0, 100),
        href: el.getAttribute('href'),
        ariaLabel: el.getAttribute('aria-label'),
        title: el.getAttribute('title'),
        className: el.className?.slice(0, 200),
        id: el.id,
        visible: el.offsetParent !== null,
        tag: 'a',
      });
    });

    // All inputs/selects
    document.querySelectorAll('input, select, textarea').forEach((el, i) => {
      results.push({
        type: 'input',
        index: i,
        inputType: el.getAttribute('type'),
        name: el.getAttribute('name'),
        placeholder: el.getAttribute('placeholder'),
        ariaLabel: el.getAttribute('aria-label'),
        className: el.className?.slice(0, 200),
        id: el.id,
        visible: el.offsetParent !== null,
        tag: el.tagName.toLowerCase(),
      });
    });

    // Elements with role attribute (Qlik uses these heavily)
    document.querySelectorAll('[role]').forEach((el, i) => {
      const role = el.getAttribute('role');
      if (['button', 'tab', 'tablist', 'menu', 'menuitem', 'listbox', 'option', 'dialog', 'toolbar', 'navigation'].includes(role)) {
        results.push({
          type: `role:${role}`,
          index: i,
          text: el.textContent?.trim().slice(0, 100),
          ariaLabel: el.getAttribute('aria-label'),
          title: el.getAttribute('title'),
          className: el.className?.slice(0, 200),
          id: el.id,
          dataAttrs: Object.fromEntries(
            [...el.attributes].filter(a => a.name.startsWith('data-')).map(a => [a.name, a.value])
          ),
          visible: el.offsetParent !== null,
          tag: el.tagName.toLowerCase(),
        });
      }
    });

    // Qlik-specific: look for qlik/qv prefixed classes
    document.querySelectorAll('[class*="qlik"], [class*="qv-"], [class*="lui-"], [class*="qs-"]').forEach((el, i) => {
      if (i < 50) { // limit
        results.push({
          type: 'qlik-element',
          index: i,
          text: el.textContent?.trim().slice(0, 80),
          className: el.className?.slice(0, 300),
          id: el.id,
          tag: el.tagName.toLowerCase(),
          childCount: el.children.length,
        });
      }
    });

    return results;
  });

  const filename = `elements-${label.replace(/\s+/g, '-').toLowerCase()}.json`;
  writeFileSync(join(OUT_DIR, filename), JSON.stringify(elements, null, 2));
  log(`  → ${elements.length} elements saved to ${filename}`);
  return elements;
}

async function dumpSheetTabs(page) {
  return page.evaluate(() => {
    const tabs = [];
    // Qlik sheet tabs are usually in a navigation bar
    document.querySelectorAll('[class*="sheet"], [class*="Sheet"], [role="tab"]').forEach(el => {
      tabs.push({
        text: el.textContent?.trim().slice(0, 100),
        className: el.className?.slice(0, 200),
        ariaLabel: el.getAttribute('aria-label'),
        ariaSelected: el.getAttribute('aria-selected'),
        id: el.id,
      });
    });
    return tabs;
  });
}

async function dumpTableHeaders(page) {
  return page.evaluate(() => {
    const headers = [];
    // Look for table headers in various forms
    document.querySelectorAll('th, [class*="header"], [class*="Header"], [role="columnheader"]').forEach(el => {
      const text = el.textContent?.trim();
      if (text && text.length < 100) {
        headers.push({
          text,
          className: el.className?.slice(0, 200),
          tag: el.tagName.toLowerCase(),
        });
      }
    });
    return headers;
  });
}

async function main() {
  log('Launching browser (headed mode)...');

  const browser = await chromium.launch({
    headless: false,
    slowMo: 500, // slow down so you can watch
  });

  const context = await browser.newContext({
    acceptDownloads: true,
    viewport: { width: 1440, height: 900 },
  });

  const page = await context.newPage();

  // ─── Step 1: Navigate to the dashboard ───
  log(`Navigating to: ${QLIK_URL}`);
  try {
    await page.goto(QLIK_URL, { waitUntil: 'networkidle', timeout: 60000 });
  } catch {
    log('networkidle timed out, continuing with domcontentloaded...');
    await page.goto(QLIK_URL, { waitUntil: 'domcontentloaded', timeout: 60000 });
  }

  // Give Qlik extra time to render its Angular/mashup content
  log('Waiting 10s for Qlik to fully render...');
  await page.waitForTimeout(10000);

  await page.screenshot({ path: join(OUT_DIR, '01-initial-load.png'), fullPage: true });
  log('Screenshot: 01-initial-load.png');

  // ─── Step 2: Dump initial state ───
  const initialElements = await dumpElements(page, 'initial');
  const initialTabs = await dumpSheetTabs(page);
  writeFileSync(join(OUT_DIR, 'sheet-tabs-initial.json'), JSON.stringify(initialTabs, null, 2));
  log(`Found ${initialTabs.length} sheet/tab elements`);

  // ─── Step 3: Look for navigation buttons ───
  log('Looking for navigation buttons...');
  const navButtons = initialElements.filter(el =>
    el.type === 'button' && el.visible && (
      el.text?.toLowerCase().includes('next') ||
      el.text?.toLowerCase().includes('back') ||
      el.text?.toLowerCase().includes('sheet') ||
      el.ariaLabel?.toLowerCase().includes('next') ||
      el.ariaLabel?.toLowerCase().includes('sheet') ||
      el.ariaLabel?.toLowerCase().includes('navigate') ||
      el.title?.toLowerCase().includes('next') ||
      el.title?.toLowerCase().includes('sheet')
    )
  );
  log(`Found ${navButtons.length} navigation-related buttons:`);
  navButtons.forEach(b => {
    log(`  [${b.index}] text="${b.text}" aria="${b.ariaLabel}" title="${b.title}" class="${b.className?.slice(0, 80)}"`);
  });

  // ─── Step 4: Try clicking through sheets ───
  // Try multiple strategies to find navigation
  const strategies = [
    // Strategy 1: aria-label contains "next"
    'button[aria-label*="next" i]',
    'button[aria-label*="Next"]',
    // Strategy 2: title contains "next"
    'button[title*="next" i]',
    'button[title*="Next"]',
    // Strategy 3: Qlik-specific navigation
    '.qv-panel-sheet button',
    '[class*="sheet-nav"] button',
    // Strategy 4: text-based
    'a:has-text("Next")',
    'button:has-text("Next")',
    // Strategy 5: Qlik toolbar buttons
    '.qui-toolbar button',
    '.qs-toolbar button',
  ];

  for (const selector of strategies) {
    try {
      const count = await page.locator(selector).count();
      if (count > 0) {
        const text = await page.locator(selector).first().textContent();
        log(`  ✓ Found ${count} elements matching: ${selector} (text: "${text?.trim()}")`);
      }
    } catch {
      // skip
    }
  }

  // ─── Step 5: Click Next and explore each sheet ───
  let sheetIndex = 0;
  const maxSheets = 6;

  while (sheetIndex < maxSheets) {
    sheetIndex++;
    log(`\n--- Trying to navigate to sheet ${sheetIndex} ---`);

    // Try to find and click a "next" button
    let clicked = false;
    for (const selector of [
      'button[aria-label*="next" i]',
      'button[title*="next" i]',
      'a:has-text("Next")',
      'button:has-text("Next")',
    ]) {
      try {
        const loc = page.locator(selector).first();
        if (await loc.isVisible({ timeout: 2000 })) {
          await loc.click();
          clicked = true;
          log(`  Clicked: ${selector}`);
          break;
        }
      } catch {
        // try next
      }
    }

    if (!clicked) {
      log('  No more navigation buttons found, stopping.');
      break;
    }

    await page.waitForTimeout(3000);
    await page.screenshot({ path: join(OUT_DIR, `02-sheet-${sheetIndex}.png`), fullPage: true });
    log(`  Screenshot: 02-sheet-${sheetIndex}.png`);

    // Dump elements on this sheet
    await dumpElements(page, `sheet-${sheetIndex}`);

    // Check for table headers
    const headers = await dumpTableHeaders(page);
    if (headers.length > 0) {
      log(`  Found ${headers.length} table headers:`);
      headers.slice(0, 20).forEach(h => log(`    "${h.text}"`));
      writeFileSync(join(OUT_DIR, `table-headers-sheet-${sheetIndex}.json`), JSON.stringify(headers, null, 2));
    }

    // Look for export/download buttons on this sheet
    const exportButtons = await page.evaluate(() => {
      const results = [];
      document.querySelectorAll('button, a, [role="button"], [role="menuitem"]').forEach(el => {
        const text = (el.textContent || '').trim().toLowerCase();
        const aria = (el.getAttribute('aria-label') || '').toLowerCase();
        const title = (el.getAttribute('title') || '').toLowerCase();
        if (
          text.includes('export') || text.includes('download') || text.includes('excel') ||
          aria.includes('export') || aria.includes('download') || aria.includes('excel') ||
          title.includes('export') || title.includes('download') || title.includes('excel')
        ) {
          results.push({
            tag: el.tagName.toLowerCase(),
            text: el.textContent?.trim().slice(0, 100),
            ariaLabel: el.getAttribute('aria-label'),
            title: el.getAttribute('title'),
            className: el.className?.slice(0, 200),
          });
        }
      });
      return results;
    });

    if (exportButtons.length > 0) {
      log(`  ★ FOUND ${exportButtons.length} export/download buttons!`);
      exportButtons.forEach(b => {
        log(`    tag=${b.tag} text="${b.text}" aria="${b.ariaLabel}" title="${b.title}"`);
      });
      writeFileSync(join(OUT_DIR, `export-buttons-sheet-${sheetIndex}.json`), JSON.stringify(exportButtons, null, 2));
    }
  }

  // ─── Step 6: Try right-click context menu on tables ───
  log('\n--- Checking for right-click export on tables ---');
  const tables = await page.locator('table, [class*="qv-st"], [class*="hypercube"]').count();
  log(`Found ${tables} table-like elements`);

  if (tables > 0) {
    try {
      await page.locator('table, [class*="qv-st"]').first().click({ button: 'right' });
      await page.waitForTimeout(1000);
      await page.screenshot({ path: join(OUT_DIR, '03-right-click-menu.png'), fullPage: true });

      const menuItems = await page.evaluate(() => {
        return [...document.querySelectorAll('[role="menuitem"], [class*="menu"] li, [class*="context"] li')]
          .map(el => ({
            text: el.textContent?.trim().slice(0, 100),
            className: el.className?.slice(0, 200),
          }));
      });
      log(`  Context menu items: ${menuItems.length}`);
      menuItems.forEach(m => log(`    "${m.text}"`));
      writeFileSync(join(OUT_DIR, 'context-menu-items.json'), JSON.stringify(menuItems, null, 2));
    } catch (e) {
      log(`  Right-click failed: ${e.message}`);
    }
  }

  // ─── Step 7: Try Qlik's built-in export via object menus ───
  log('\n--- Looking for Qlik object menus (three-dot / hamburger) ---');
  const objectMenus = await page.evaluate(() => {
    return [...document.querySelectorAll(
      '[class*="context-menu"], [class*="cell-menu"], [class*="more"], ' +
      '[class*="lui-icon--more"], [class*="lui-icon--menu"], ' +
      '[title*="More"], [aria-label*="More"], ' +
      '[class*="qv-object-menu"], [class*="qs-object-menu"]'
    )].map(el => ({
      text: el.textContent?.trim().slice(0, 100),
      className: el.className?.slice(0, 200),
      title: el.getAttribute('title'),
      ariaLabel: el.getAttribute('aria-label'),
      tag: el.tagName.toLowerCase(),
      visible: el.offsetParent !== null,
    }));
  });
  log(`Found ${objectMenus.length} potential object menu triggers`);
  objectMenus.forEach(m => log(`  tag=${m.tag} title="${m.title}" aria="${m.ariaLabel}" visible=${m.visible}`));
  writeFileSync(join(OUT_DIR, 'object-menus.json'), JSON.stringify(objectMenus, null, 2));

  // ─── Step 8: Final full DOM snapshot ───
  log('\n--- Saving final page source ---');
  const html = await page.content();
  writeFileSync(join(OUT_DIR, 'page-source.html'), html);
  log(`Saved full page source (${(html.length / 1024).toFixed(0)} KB)`);

  // ─── Summary ───
  log('\n========== DISCOVERY COMPLETE ==========');
  log(`All output saved to: ${OUT_DIR}`);
  log('Review the screenshots and JSON files to find:');
  log('  1. The correct selector for sheet navigation');
  log('  2. The correct selector for data export/download');
  log('  3. Table column headers to verify ExcelParser.cs');
  log('');
  log('Press Ctrl+C to close the browser, or interact with it manually.');

  // Keep browser open for manual inspection
  await page.waitForTimeout(300000); // 5 min
  await browser.close();
}

main().catch(err => {
  console.error('Discovery failed:', err);
  process.exit(1);
});
